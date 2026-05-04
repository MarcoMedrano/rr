#!/usr/bin/env sh
# rr installer — Unix
# Usage (subshell):  curl -fsSL https://raw.githubusercontent.com/<org>/rr/main/scripts/install.sh | sh
# Usage (sourced):   source <(curl -fsSL https://raw.githubusercontent.com/<org>/rr/main/scripts/install.sh)
#
# When sourced in bash or zsh the script additionally:
#   - adds $INSTALL_DIR to $PATH in the current session
#   - writes the shell rc file (rr-bin init <shell> --write)
#   - defines the `rr` function in the current session (eval of rr-bin init output)
#
# Environment:
#   RR_INSTALL_DIR   override install location (default: $HOME/.local/bin)
#   RR_REPO          override GitHub org/repo (default: <org>/rr — replace before publishing)

# --- Source detection (POSIX-portable) ---
# MUST happen BEFORE we touch shell options. When sourced, leaking `set -e` (or
# any other shell option) into the user's shell would kill it on the next
# non-zero exit — bash completion, prompt hooks, even normal interactive
# commands routinely return non-zero, and the result is "ls<Tab> kills my
# terminal". We never want that.
(return 0 2>/dev/null) && _RR_SOURCED=1 || _RR_SOURCED=0

# --- Shell detection ---
# $ZSH_VERSION and $BASH_VERSION are set by the running shell even if shebang is #!/usr/bin/env sh
if [ -n "$ZSH_VERSION" ]; then
    _RR_SHELL=zsh
elif [ -n "$BASH_VERSION" ]; then
    _RR_SHELL=bash
else
    _RR_SHELL=""
fi

# All install steps that can fail are wrapped in this function so we can use
# `return 1` for early exits — `exit 1` from a sourced script kills the user's
# terminal, which is unacceptable. The function isolates failures.
_rr_install() {
    REPO="${RR_REPO:-<org>/rr}"
    INSTALL_DIR="${RR_INSTALL_DIR:-$HOME/.local/bin}"
    _RR_BASE_URL="${RR_BASE_URL:-https://github.com/$REPO/releases/latest/download}"

    # --- Detect OS + arch ---
    OS=$(uname -s | tr '[:upper:]' '[:lower:]')
    ARCH=$(uname -m)
    case "$ARCH" in
        x86_64|amd64) ARCH=x64 ;;
        aarch64|arm64) ARCH=arm64 ;;
        *) printf '[rr] unsupported arch: %s\n' "$ARCH" >&2; return 1 ;;
    esac
    case "$OS" in
        linux)  RID=linux-$ARCH ;;
        darwin) RID=osx-$ARCH ;;
        *) printf '[rr] unsupported OS: %s\n' "$OS" >&2; return 1 ;;
    esac

    ASSET="rr-$RID"
    URL="$_RR_BASE_URL/$ASSET"

    mkdir -p "$INSTALL_DIR" || {
        printf '[rr] could not create %s\n' "$INSTALL_DIR" >&2
        return 1
    }
    printf '[rr] downloading %s from %s\n' "$ASSET" "$URL" >&2
    if command -v curl >/dev/null 2>&1; then
        curl -fsSL "$URL" -o "$INSTALL_DIR/rr-bin" || {
            printf '[rr] download failed: %s\n' "$URL" >&2
            return 1
        }
    elif command -v wget >/dev/null 2>&1; then
        wget -qO "$INSTALL_DIR/rr-bin" "$URL" || {
            printf '[rr] download failed: %s\n' "$URL" >&2
            return 1
        }
    else
        printf '[rr] need curl or wget\n' >&2
        return 1
    fi
    chmod +x "$INSTALL_DIR/rr-bin" || {
        printf '[rr] chmod +x %s/rr-bin failed\n' "$INSTALL_DIR" >&2
        return 1
    }

    printf '[rr] installed to %s/rr-bin\n' "$INSTALL_DIR" >&2
    return 0
}

if _rr_install; then
    _RR_INSTALL_OK=1
else
    _RR_INSTALL_OK=0
fi
unset -f _rr_install 2>/dev/null || true

# --- Post-install activation ---
if [ "$_RR_INSTALL_OK" = "1" ]; then
    if [ "$_RR_SOURCED" = "1" ]; then
        # Add INSTALL_DIR to PATH in the current session (idempotent)
        case ":$PATH:" in
            *":$INSTALL_DIR:"*) ;;
            *) export PATH="$INSTALL_DIR:$PATH" ;;
        esac

        if [ -n "$_RR_SHELL" ]; then
            # Write rc file; || true so a failure doesn't bubble up.
            "$INSTALL_DIR/rr-bin" init "$_RR_SHELL" --write || true

            # Define `rr` function in the current session. Capture-then-eval (instead
            # of eval "$(... | ...)") so a single-file binary's first-run extraction
            # or any transient nonzero exit doesn't leave us with empty input.
            _rr_snippet=$("$INSTALL_DIR/rr-bin" init "$_RR_SHELL" 2>/dev/null || true)
            if [ -n "$_rr_snippet" ]; then
                eval "$_rr_snippet" || true
            fi
            unset _rr_snippet

            # Verify the function actually got defined. If not (eval silently
            # failed, output was empty, etc.), fall back to sourcing the rc file
            # directly so the user still has a working `rr` in this session.
            case "$(type rr 2>/dev/null)" in
                *function*) ;;
                *)
                    if [ "$_RR_SHELL" = "bash" ] && [ -f "$HOME/.bashrc" ]; then
                        # shellcheck disable=SC1090
                        . "$HOME/.bashrc" 2>/dev/null || true
                    elif [ "$_RR_SHELL" = "zsh" ] && [ -f "${ZDOTDIR:-$HOME}/.zshrc" ]; then
                        # shellcheck disable=SC1090
                        . "${ZDOTDIR:-$HOME}/.zshrc" 2>/dev/null || true
                    fi
                    ;;
            esac

            printf '[rr] ready — try running rr in any project directory\n' >&2
        else
            printf '[rr] installed. Open a new terminal to start using rr.\n' >&2
        fi
    else
        # Subshell path: write rc file using full path (not relying on PATH)
        if [ -n "$_RR_SHELL" ]; then
            "$INSTALL_DIR/rr-bin" init "$_RR_SHELL" --write
        fi

        printf '[rr] make sure %s is on your PATH.\n' "$INSTALL_DIR" >&2

        if [ "$_RR_SHELL" = "bash" ]; then
            printf '[rr] to activate in this session: source ~/.bashrc\n' >&2
        elif [ "$_RR_SHELL" = "zsh" ]; then
            printf '[rr] to activate in this session: source %s/.zshrc\n' "${ZDOTDIR:-$HOME}" >&2
        else
            printf '[rr] then run rr-bin once to install the shell wrapper.\n' >&2
        fi
    fi
fi

unset _RR_INSTALL_OK 2>/dev/null || true

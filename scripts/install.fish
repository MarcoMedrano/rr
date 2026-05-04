#!/usr/bin/env fish
# rr installer — fish shell
# Usage (subshell):  curl -fsSL https://raw.githubusercontent.com/<org>/rr/main/scripts/install.fish | fish
# Usage (sourced):   source (curl -fsSL https://raw.githubusercontent.com/<org>/rr/main/scripts/install.fish | psub)
#
# When sourced in fish, the script additionally:
#   - adds $INSTALL_DIR to $PATH in the current session via fish_add_path
#   - writes the shell rc file (rr-bin init fish --write)
#   - defines the `rr` function in the current session (sourcing rr-bin init output)
#
# Environment:
#   RR_INSTALL_DIR   override install location (default: $HOME/.local/bin)
#   RR_REPO          override GitHub org/repo (default: <org>/rr — replace before publishing)

# All install steps that can fail are wrapped in this function so we can use
# `return 1` for early exits — `exit 1` from a sourced script kills the user's
# terminal, which is unacceptable.
function __rr_install
    set -l REPO "<org>/rr"
    if set -q RR_REPO
        set REPO $RR_REPO
    end

    set -l INSTALL_DIR "$HOME/.local/bin"
    if set -q RR_INSTALL_DIR
        set INSTALL_DIR $RR_INSTALL_DIR
    end

    set -l OS (uname -s | string lower)
    set -l ARCH (uname -m)

    switch $ARCH
        case x86_64 amd64
            set ARCH x64
        case aarch64 arm64
            set ARCH arm64
        case '*'
            echo "[rr] unsupported arch: $ARCH" >&2
            return 1
    end

    set -l RID ""
    switch $OS
        case linux
            set RID "linux-$ARCH"
        case darwin
            set RID "osx-$ARCH"
        case '*'
            echo "[rr] unsupported OS: $OS" >&2
            return 1
    end

    set -l ASSET "rr-$RID"
    set -l BASE_URL "https://github.com/$REPO/releases/latest/download"
    if set -q RR_BASE_URL
        set BASE_URL $RR_BASE_URL
    end
    set -l URL "$BASE_URL/$ASSET"

    if not mkdir -p "$INSTALL_DIR"
        echo "[rr] could not create $INSTALL_DIR" >&2
        return 1
    end
    echo "[rr] downloading $ASSET from $URL" >&2

    if type -q curl
        if not curl -fsSL "$URL" -o "$INSTALL_DIR/rr-bin"
            echo "[rr] download failed: $URL" >&2
            return 1
        end
    else if type -q wget
        if not wget -qO "$INSTALL_DIR/rr-bin" "$URL"
            echo "[rr] download failed: $URL" >&2
            return 1
        end
    else
        echo "[rr] need curl or wget" >&2
        return 1
    end

    if not chmod +x "$INSTALL_DIR/rr-bin"
        echo "[rr] chmod +x $INSTALL_DIR/rr-bin failed" >&2
        return 1
    end

    echo "[rr] installed to $INSTALL_DIR/rr-bin" >&2

    # Export INSTALL_DIR to caller scope via global var so post-install can use it.
    set -g __rr_install_dir "$INSTALL_DIR"
    return 0
end

if __rr_install
    set -l INSTALL_DIR "$__rr_install_dir"
    set -e __rr_install_dir

    # --- Post-install activation ---
    # In fish, sourced scripts always have access to the current session
    # We can directly manipulate PATH and define functions

    # Add INSTALL_DIR to PATH in current session (idempotent)
    fish_add_path "$INSTALL_DIR"

    # Write rc file
    "$INSTALL_DIR/rr-bin" init fish --write

    # Define `rr` function in current session. Capture-then-source so an empty or
    # failed first run of a single-file binary doesn't silently leave the function
    # undefined.
    set -l _rr_snippet ("$INSTALL_DIR/rr-bin" init fish 2>/dev/null)
    if test -n "$_rr_snippet"
        echo "$_rr_snippet" | source
    end

    # Verify the function actually got defined; if not, source the rc file as a
    # fallback so the user still has a working `rr` in this session.
    if not functions -q rr
        set -l _rr_rc "$HOME/.config/fish/config.fish"
        if test -f "$_rr_rc"
            source "$_rr_rc" 2>/dev/null
        end
    end

    echo "[rr] ready — try running rr in any project directory" >&2
end

functions -e __rr_install 2>/dev/null

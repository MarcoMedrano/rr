# >>> rr (managed — do not edit) >>>
rr() {
    local out verb cmd
    local rr_bin="${RR_BIN:-rr-bin}"
    # Use `export RR_WRAPPED=1` inside the $() subshell so the binary sees it
    # in its environment. The export dies with the subshell — no leakage.
    # The earlier "RR_WRAPPED=1 out=$(...)" form was two parent-shell
    # assignments with no command word, so RR_WRAPPED never made it to rr-bin
    # and AutoInstallPrompt would fire on every call.
    out=$(export RR_WRAPPED=1; eval "$rr_bin" '"$@"') || return $?
    [[ -z "$out" ]] && return 0
    verb=${out%%$'\n'*}
    cmd=${out#*$'\n'}
    case "$verb" in
        EXEC)
            printf '\033[2m» %s\033[0m\n' "$cmd" >&2
            history -s "$cmd"
            eval "$cmd"
            ;;
        COPY)
            # rr-bin already wrote the command to the system clipboard. Just confirm.
            echo "[rr] copied: $cmd" >&2
            ;;
    esac
}
# <<< rr <<<

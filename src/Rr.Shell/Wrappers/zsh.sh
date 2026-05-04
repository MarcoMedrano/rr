# >>> rr (managed — do not edit) >>>
rr() {
    local out verb cmd
    local rr_bin="${RR_BIN:-rr-bin}"
    # Use `export RR_WRAPPED=1` inside the $() subshell so the binary sees it
    # in its environment. The export dies with the subshell — no leakage.
    out=$(export RR_WRAPPED=1; eval "$rr_bin" '"$@"') || return $?
    [[ -z "$out" ]] && return 0
    verb=${out%%$'\n'*}
    cmd=${out#*$'\n'}
    case "$verb" in
        EXEC)
            printf '\033[2m» %s\033[0m\n' "$cmd" >&2
            print -s -- "$cmd"
            eval "$cmd"
            ;;
        COPY)
            print -u2 -- "[rr] copied: $cmd"
            ;;
    esac
}
# <<< rr <<<

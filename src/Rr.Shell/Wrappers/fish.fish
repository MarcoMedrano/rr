# >>> rr (managed — do not edit) >>>
function rr
    set -lx RR_WRAPPED 1
    set -l rr_bin (string split ' ' -- (test -n "$RR_BIN"; and echo $RR_BIN; or echo 'rr-bin'))
    set -l out ($rr_bin $argv); or return $status
    test -z "$out"; and return 0
    set -l verb (string split -m1 \n -- $out)[1]
    set -l cmd  (string split -m1 \n -- $out)[2]
    switch $verb
        case EXEC
            echo (set_color brblack)"» $cmd"(set_color normal) 1>&2
            eval $cmd
        case COPY
            echo "[rr] copied: $cmd" 1>&2
    end
end
# <<< rr <<<

# >>> rr (managed — do not edit) >>>
function rr {
    $env:RR_WRAPPED = '1'
    try {
        if ($env:RR_BIN) {
            $rrTokens = $env:RR_BIN -split '\s+'
            $rrExe = $rrTokens[0]
            $rrArgs = @()
            if ($rrTokens.Length -gt 1) { $rrArgs += $rrTokens[1..($rrTokens.Length - 1)] }
            $rrArgs += $args
            $out = & $rrExe @rrArgs
        } else {
            $out = & rr-bin @args
        }
    } finally {
        Remove-Item Env:\RR_WRAPPED -ErrorAction SilentlyContinue
    }
    if ($LASTEXITCODE -ne 0 -or -not $out) { return }
    $verb, $cmd = ($out -join "`n") -split "`n", 2
    if ($verb -eq 'COPY') {
        $cmd = $cmd.TrimEnd("`r", "`n")
        Write-Host "[rr] copied: $cmd" -ForegroundColor Cyan
        return
    }
    if ($verb -ne 'EXEC') { return }
    $cmd = $cmd.TrimEnd("`r", "`n")
    Write-Host "» $cmd" -ForegroundColor Yellow
    try { [Microsoft.PowerShell.PSConsoleReadLine]::AddToHistory($cmd) } catch { }
    Invoke-Expression $cmd
}
# <<< rr <<<

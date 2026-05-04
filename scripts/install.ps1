# rr installer — Windows / PowerShell
# Usage: irm https://raw.githubusercontent.com/<org>/rr/main/scripts/install.ps1 | iex
#
# Environment:
#   RR_INSTALL_DIR   override install location (default: $env:USERPROFILE\.rr\bin)
#   RR_REPO          override GitHub org/repo (default: <org>/rr — replace before publishing)

# All install steps that can fail are wrapped in a script block so we can return
# early without `exit 1` (which kills the user's session when this is `iex`'d).
# We also avoid setting $ErrorActionPreference globally — that would leak `Stop`
# semantics into the user's session and break other commands.
$rrInstallOk = $false
$rrInstallDir = $null

& {
    $ErrorActionPreference = 'Stop'

    $Repo = if ($env:RR_REPO) { $env:RR_REPO } else { '<org>/rr' }
    $InstallDir = if ($env:RR_INSTALL_DIR) { $env:RR_INSTALL_DIR } else { Join-Path $env:USERPROFILE '.rr\bin' }

    $Arch = if ([System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture -eq 'Arm64') {
        'arm64'
    } elseif ([System.Environment]::Is64BitOperatingSystem) {
        'x64'
    } else {
        Write-Warning '[rr] 32-bit Windows not supported'
        return
    }
    $Rid = "win-$Arch"

    $Asset = "rr-$Rid.exe"
    $BaseUrl = if ($env:RR_BASE_URL) { $env:RR_BASE_URL } else { "https://github.com/$Repo/releases/latest/download" }
    $Url = "$BaseUrl/$Asset"

    try {
        New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
    } catch {
        Write-Warning "[rr] could not create $InstallDir : $_"
        return
    }
    $Target = Join-Path $InstallDir 'rr-bin.exe'

    Write-Host "[rr] downloading $Asset from $Url"
    try {
        Invoke-WebRequest -Uri $Url -OutFile $Target -UseBasicParsing
    } catch {
        Write-Warning "[rr] download failed: $Url : $_"
        return
    }

    Write-Host "[rr] installed to $Target"

    Set-Variable -Name rrInstallOk  -Value $true        -Scope 1
    Set-Variable -Name rrInstallDir -Value $InstallDir  -Scope 1
}

if ($rrInstallOk) {
    # PATH activation in current session
    if ($env:PATH -notlike "*$rrInstallDir*") {
        $env:PATH = "$rrInstallDir;$env:PATH"
    }

    # Capture snippet first, then write profile — avoids spawning binary twice and
    # prevents the --write hint and the print hint from both appearing on stderr.
    $snippet = & "$rrInstallDir\rr-bin.exe" init pwsh
    & "$rrInstallDir\rr-bin.exe" init pwsh --write

    # Define rr function in current session using the already-captured snippet.
    if ($snippet) {
        Invoke-Expression $snippet
    }

    # Verify the function actually got defined; if not, dot-source the profile as a
    # fallback so the user still has a working `rr` in this session.
    if (-not (Get-Command rr -CommandType Function -ErrorAction SilentlyContinue)) {
        if ($PROFILE -and (Test-Path $PROFILE)) {
            . $PROFILE
        }
    }

    Write-Host "[rr] ready — try running 'rr' in any project directory"
}

Remove-Variable -Name rrInstallOk, rrInstallDir -ErrorAction SilentlyContinue

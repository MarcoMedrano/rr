@echo off
rem >>> rr (managed — do not edit) >>>
setlocal enabledelayedexpansion
set RR_WRAPPED=1
if defined RR_BIN (set "RR_CMD=%RR_BIN%") else (set "RR_CMD=rr-bin")
set "_rr_verb="
set "_rr_cmd="
for /f "usebackq delims=" %%a in (`%RR_CMD% %*`) do (
    if not defined _rr_verb (
        set "_rr_verb=%%a"
    ) else if not defined _rr_cmd (
        set "_rr_cmd=%%a"
    )
)
if "%_rr_verb%"=="EXEC" (
    echo ^» !_rr_cmd! 1>&2
    call !_rr_cmd!
)
if "%_rr_verb%"=="COPY" echo [rr] copied: !_rr_cmd! 1>&2
endlocal
rem <<< rr <<<

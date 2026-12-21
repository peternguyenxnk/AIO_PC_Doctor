@echo off
setlocal EnableExtensions
rem Enable the Xbox game-save scheduled tasks (undo of DisableXboxTasks.bat).
rem Run by AIO PC Doctor without a visible console: never pause or prompt.
rem Exit code 0 means every item that exists was handled; items that do not
rem exist on this Windows version are skipped, not treated as errors.
set "FAILURES=0"

call :SetTask "\Microsoft\XblGameSave\XblGameSaveTask" enable
call :SetTask "\Microsoft\XblGameSave\XblGameSaveTaskLogon" enable
if "%FAILURES%"=="0" exit /b 0
exit /b 1

rem --- subroutines -------------------------------------------------------
:SetTask
rem %~1 = full task path, %~2 = enable or disable
schtasks /query /tn "%~1" >nul 2>&1
if errorlevel 1 exit /b 0
if /i "%~2"=="disable" schtasks /end /tn "%~1" >nul 2>&1
schtasks /change /tn "%~1" /%~2 >nul 2>&1
if errorlevel 1 set /a FAILURES+=1
exit /b 0

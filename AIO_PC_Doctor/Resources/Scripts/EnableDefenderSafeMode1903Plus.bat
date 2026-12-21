@echo off
setlocal EnableExtensions
rem Re-enable Microsoft Defender Antivirus settings (Windows 10 1903+).
rem Targeted values only: no policy key is deleted, so unrelated
rem Defender policy set by the user or an administrator survives.
rem Tamper Protection may block or revert some of these writes;
rem failures are counted and reported through the exit code.
rem A restart may be needed before services return to normal.
rem Run by AIO PC Doctor without a visible console: never pause or prompt.
rem Exit code 0 means every item that exists was handled; items that do not
rem exist on this Windows version are skipped, not treated as errors.
set "FAILURES=0"

rem Defender policy values: 0 = protection feature not disabled.
call :SetDword "HKLM\Software\Policies\Microsoft\Windows Defender" "DisableAntiSpyware" 0
call :SetDword "HKLM\Software\Policies\Microsoft\Windows Defender" "DisableAntiVirus" 0
call :SetDword "HKLM\Software\Policies\Microsoft\Windows Defender\MpEngine" "MpEnablePus" 1
call :SetDword "HKLM\Software\Policies\Microsoft\Windows Defender\Real-Time Protection" "DisableBehaviorMonitoring" 0
call :SetDword "HKLM\Software\Policies\Microsoft\Windows Defender\Real-Time Protection" "DisableIOAVProtection" 0
call :SetDword "HKLM\Software\Policies\Microsoft\Windows Defender\Real-Time Protection" "DisableOnAccessProtection" 0
call :SetDword "HKLM\Software\Policies\Microsoft\Windows Defender\Real-Time Protection" "DisableRealtimeMonitoring" 0
call :SetDword "HKLM\Software\Policies\Microsoft\Windows Defender\Real-Time Protection" "DisableRoutinelyTakingAction" 0
call :SetDword "HKLM\Software\Policies\Microsoft\Windows Defender\Real-Time Protection" "DisableScanOnRealtimeEnable" 0
call :SetDword "HKLM\Software\Policies\Microsoft\Windows Defender\Reporting" "DisableEnhancedNotifications" 0
call :SetDword "HKLM\Software\Policies\Microsoft\Windows Defender\SpyNet" "DisableBlockAtFirstSeen" 0
call :SetDword "HKLM\Software\Policies\Microsoft\Windows Defender\SpyNet" "SpynetReporting" 1
call :SetDword "HKLM\Software\Policies\Microsoft\Windows Defender\SpyNet" "SubmitSamplesConsent" 1

rem Tamper Protection on (write may be blocked while it is already on).
call :SetDword "HKLM\Software\Microsoft\Windows Defender\Features" "TamperProtection" 1

rem Defender diagnostic loggers on.
call :SetDword "HKLM\System\CurrentControlSet\Control\WMI\Autologger\DefenderApiLogger" "Start" 1
call :SetDword "HKLM\System\CurrentControlSet\Control\WMI\Autologger\DefenderAuditLogger" "Start" 1

rem Service / driver start type 2 = automatic.
call :SetDword "HKLM\System\CurrentControlSet\Services\SgrmBroker" "Start" 2
call :SetDword "HKLM\System\CurrentControlSet\Services\SecurityHealthService" "Start" 2
call :SetDword "HKLM\System\CurrentControlSet\Services\WdFilter" "Start" 2
call :SetDword "HKLM\System\CurrentControlSet\Services\WdNisDrv" "Start" 2
call :SetDword "HKLM\System\CurrentControlSet\Services\WdNisSvc" "Start" 2
call :SetDword "HKLM\System\CurrentControlSet\Services\WinDefend" "Start" 2

rem Defender maintenance tasks on.
call :SetTask "\Microsoft\Windows\ExploitGuard\ExploitGuard MDM policy Refresh" enable
call :SetTask "\Microsoft\Windows\Windows Defender\Windows Defender Cache Maintenance" enable
call :SetTask "\Microsoft\Windows\Windows Defender\Windows Defender Cleanup" enable
call :SetTask "\Microsoft\Windows\Windows Defender\Windows Defender Scheduled Scan" enable
call :SetTask "\Microsoft\Windows\Windows Defender\Windows Defender Verification" enable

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

:SetDword
rem %~1 = registry key, %~2 = value name, %~3 = 0 or 1
reg add "%~1" /v "%~2" /t REG_DWORD /d %~3 /f >nul 2>&1
if errorlevel 1 set /a FAILURES+=1
exit /b 0

@echo off
setlocal EnableExtensions
rem Enable Windows telemetry/diagnostics scheduled tasks.
rem Exact undo of DisableTelemetryTasks.bat: same task list, enabled.
rem Run by AIO PC Doctor without a visible console: never pause or prompt.
rem Exit code 0 means every item that exists was handled; items that do not
rem exist on this Windows version are skipped, not treated as errors.
set "FAILURES=0"

call :SetTask "\Microsoft\Windows\Customer Experience Improvement Program\Consolidator" enable
call :SetTask "\Microsoft\Windows\Customer Experience Improvement Program\BthSQM" enable
call :SetTask "\Microsoft\Windows\Customer Experience Improvement Program\KernelCeipTask" enable
call :SetTask "\Microsoft\Windows\Customer Experience Improvement Program\UsbCeip" enable
call :SetTask "\Microsoft\Windows\Customer Experience Improvement Program\Uploader" enable
call :SetTask "\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser" enable
call :SetTask "\Microsoft\Windows\Application Experience\ProgramDataUpdater" enable
call :SetTask "\Microsoft\Windows\Application Experience\StartupAppTask" enable
call :SetTask "\Microsoft\Windows\Application Experience\AitAgent" enable
call :SetTask "\Microsoft\Windows\Application Experience\PcaPatchDbTask" enable
call :SetTask "\Microsoft\Windows\DiskDiagnostic\Microsoft-Windows-DiskDiagnosticDataCollector" enable
call :SetTask "\Microsoft\Windows\DiskDiagnostic\Microsoft-Windows-DiskDiagnosticResolver" enable
call :SetTask "\Microsoft\Windows\Power Efficiency Diagnostics\AnalyzeSystem" enable
call :SetTask "\Microsoft\Windows\Shell\FamilySafetyMonitor" enable
call :SetTask "\Microsoft\Windows\Shell\FamilySafetyRefresh" enable
call :SetTask "\Microsoft\Windows\Shell\FamilySafetyUpload" enable
call :SetTask "\Microsoft\Windows\Autochk\Proxy" enable
call :SetTask "\Microsoft\Windows\Maintenance\WinSAT" enable
call :SetTask "\Microsoft\Windows\Windows Error Reporting\QueueReporting" enable
call :SetTask "\Microsoft\Windows\CloudExperienceHost\CreateObjectTask" enable
call :SetTask "\Microsoft\Windows\DiskFootprint\Diagnostics" enable
call :SetTask "\Microsoft\Windows\FileHistory\File History (maintenance mode)" enable
call :SetTask "\Microsoft\Windows\PI\Sqm-Tasks" enable
call :SetTask "\Microsoft\Windows\NetTrace\GatherNetworkInfo" enable
call :SetTask "\Microsoft\Windows\AppID\SmartScreenSpecific" enable
call :SetTask "\Microsoft\Windows\WindowsUpdate\Automatic App Update" enable
call :SetTask "\Microsoft\Windows\Time Synchronization\ForceSynchronizeTime" enable
call :SetTask "\Microsoft\Windows\Time Synchronization\SynchronizeTime" enable
call :SetTask "\Microsoft\Windows\HelloFace\FODCleanupTask" enable
call :SetTask "\Microsoft\Windows\Feedback\Siuf\DmClient" enable
call :SetTask "\Microsoft\Windows\Feedback\Siuf\DmClientOnScenarioDownload" enable
call :SetTask "\Microsoft\Windows\Device Information\Device" enable
call :SetTask "\Microsoft\Windows\Device Information\Device User" enable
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

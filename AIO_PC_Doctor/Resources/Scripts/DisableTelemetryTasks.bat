@echo off
setlocal EnableExtensions
rem Disable Windows telemetry/diagnostics scheduled tasks.
rem Undo: EnableTelemetryTasks.bat re-enables exactly the same list.
rem Note: the list also covers File History maintenance, SmartScreen,
rem automatic app updates and time synchronisation; disabling those has
rem visible side effects beyond telemetry.
rem Run by AIO PC Doctor without a visible console: never pause or prompt.
rem Exit code 0 means every item that exists was handled; items that do not
rem exist on this Windows version are skipped, not treated as errors.
set "FAILURES=0"

call :SetTask "\Microsoft\Windows\Customer Experience Improvement Program\Consolidator" disable
call :SetTask "\Microsoft\Windows\Customer Experience Improvement Program\BthSQM" disable
call :SetTask "\Microsoft\Windows\Customer Experience Improvement Program\KernelCeipTask" disable
call :SetTask "\Microsoft\Windows\Customer Experience Improvement Program\UsbCeip" disable
call :SetTask "\Microsoft\Windows\Customer Experience Improvement Program\Uploader" disable
call :SetTask "\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser" disable
call :SetTask "\Microsoft\Windows\Application Experience\ProgramDataUpdater" disable
call :SetTask "\Microsoft\Windows\Application Experience\StartupAppTask" disable
call :SetTask "\Microsoft\Windows\Application Experience\AitAgent" disable
call :SetTask "\Microsoft\Windows\Application Experience\PcaPatchDbTask" disable
call :SetTask "\Microsoft\Windows\DiskDiagnostic\Microsoft-Windows-DiskDiagnosticDataCollector" disable
call :SetTask "\Microsoft\Windows\DiskDiagnostic\Microsoft-Windows-DiskDiagnosticResolver" disable
call :SetTask "\Microsoft\Windows\Power Efficiency Diagnostics\AnalyzeSystem" disable
call :SetTask "\Microsoft\Windows\Shell\FamilySafetyMonitor" disable
call :SetTask "\Microsoft\Windows\Shell\FamilySafetyRefresh" disable
call :SetTask "\Microsoft\Windows\Shell\FamilySafetyUpload" disable
call :SetTask "\Microsoft\Windows\Autochk\Proxy" disable
call :SetTask "\Microsoft\Windows\Maintenance\WinSAT" disable
call :SetTask "\Microsoft\Windows\Windows Error Reporting\QueueReporting" disable
call :SetTask "\Microsoft\Windows\CloudExperienceHost\CreateObjectTask" disable
call :SetTask "\Microsoft\Windows\DiskFootprint\Diagnostics" disable
call :SetTask "\Microsoft\Windows\FileHistory\File History (maintenance mode)" disable
call :SetTask "\Microsoft\Windows\PI\Sqm-Tasks" disable
call :SetTask "\Microsoft\Windows\NetTrace\GatherNetworkInfo" disable
call :SetTask "\Microsoft\Windows\AppID\SmartScreenSpecific" disable
call :SetTask "\Microsoft\Windows\WindowsUpdate\Automatic App Update" disable
call :SetTask "\Microsoft\Windows\Time Synchronization\ForceSynchronizeTime" disable
call :SetTask "\Microsoft\Windows\Time Synchronization\SynchronizeTime" disable
call :SetTask "\Microsoft\Windows\HelloFace\FODCleanupTask" disable
call :SetTask "\Microsoft\Windows\Feedback\Siuf\DmClient" disable
call :SetTask "\Microsoft\Windows\Feedback\Siuf\DmClientOnScenarioDownload" disable
call :SetTask "\Microsoft\Windows\Device Information\Device" disable
call :SetTask "\Microsoft\Windows\Device Information\Device User" disable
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

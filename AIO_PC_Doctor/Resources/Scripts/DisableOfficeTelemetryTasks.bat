@echo off
setlocal EnableExtensions
rem Disable Office telemetry tasks and logging values.
rem Undo: EnableOfficeTelemetryTasks.bat writes the opposite state for the same tasks and values.
rem Run by AIO PC Doctor without a visible console: never pause or prompt.
rem Exit code 0 means every item that exists was handled; items that do not
rem exist on this Windows version are skipped, not treated as errors.
set "FAILURES=0"

call :SetTask "\Microsoft\Office\OfficeTelemetryAgentFallBack2016" disable
call :SetTask "\Microsoft\Office\OfficeTelemetryAgentLogOn2016" disable
call :SetTask "\Microsoft\Office\OfficeTelemetryAgentFallBack" disable
call :SetTask "\Microsoft\Office\OfficeTelemetryAgentLogOn" disable
rem Office logging / telemetry registry values (15.0 and 16.0).
call :SetDword "HKCU\SOFTWARE\Microsoft\Office\15.0\Outlook\Options\Mail" "EnableLogging" 0
call :SetDword "HKCU\SOFTWARE\Microsoft\Office\15.0\Outlook\Options\Calendar" "EnableCalendarLogging" 0
call :SetDword "HKCU\SOFTWARE\Microsoft\Office\15.0\Word\Options" "EnableLogging" 0
call :SetDword "HKCU\SOFTWARE\Policies\Microsoft\Office\15.0\OSM" "EnableLogging" 0
call :SetDword "HKCU\SOFTWARE\Policies\Microsoft\Office\15.0\OSM" "EnableUpload" 0
call :SetDword "HKCU\SOFTWARE\Microsoft\Office\15.0\Common" "QMEnable" 0
call :SetDword "HKCU\SOFTWARE\Microsoft\Office\15.0\Common\Feedback" "Enabled" 0
call :SetDword "HKCU\SOFTWARE\Microsoft\Office\16.0\Outlook\Options\Mail" "EnableLogging" 0
call :SetDword "HKCU\SOFTWARE\Microsoft\Office\16.0\Outlook\Options\Calendar" "EnableCalendarLogging" 0
call :SetDword "HKCU\SOFTWARE\Microsoft\Office\16.0\Word\Options" "EnableLogging" 0
call :SetDword "HKCU\SOFTWARE\Policies\Microsoft\Office\16.0\OSM" "EnableLogging" 0
call :SetDword "HKCU\SOFTWARE\Policies\Microsoft\Office\16.0\OSM" "EnableUpload" 0
call :SetDword "HKCU\SOFTWARE\Microsoft\Office\16.0\Common" "QMEnable" 0
call :SetDword "HKCU\SOFTWARE\Microsoft\Office\16.0\Common\Feedback" "Enabled" 0
call :SetDword "HKCU\SOFTWARE\Microsoft\Office\Common\ClientTelemetry" "DisableTelemetry" 1
call :SetDword "HKCU\SOFTWARE\Microsoft\Office\16.0\Common\ClientTelemetry" "DisableTelemetry" 1
call :SetDword "HKCU\SOFTWARE\Microsoft\Office\Common\ClientTelemetry" "VerboseLogging" 0
call :SetDword "HKCU\SOFTWARE\Microsoft\Office\16.0\Common\ClientTelemetry" "VerboseLogging" 0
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

@echo off
setlocal EnableExtensions
rem AIO PC Doctor: make the Local Group Policy Editor available on Windows
rem Home editions by asking DISM to add the Group Policy client packages
rem that already ship in the servicing store. This is not a Microsoft
rem supported configuration for Home: the editor may open while some
rem policies still do not apply. Nothing is downloaded.
rem Exit codes: 0 done or already present, 1 not elevated,
rem 2 packages not found on this Windows build, 3 DISM reported failures.

rem Already available (Pro/Enterprise/Education, or a previous run)?
if exist "%SystemRoot%\System32\gpedit.msc" exit /b 0

rem DISM package servicing needs an elevated token.
net session >nul 2>&1
if errorlevel 1 exit /b 1

set "PKGDIR=%SystemRoot%\servicing\Packages"
set "LIST=%TEMP%\AIO_PC_Doctor_GPEdit_%RANDOM%%RANDOM%.txt"
if exist "%LIST%" del /q "%LIST%" >nul 2>&1

dir /b "%PKGDIR%\Microsoft-Windows-GroupPolicy-ClientExtensions-Package~3*.mum" >>"%LIST%" 2>nul
dir /b "%PKGDIR%\Microsoft-Windows-GroupPolicy-ClientTools-Package~3*.mum" >>"%LIST%" 2>nul

set "FOUND=0"
for /f "usebackq delims=" %%P in ("%LIST%") do set "FOUND=1"
if "%FOUND%"=="0" (
    del /q "%LIST%" >nul 2>&1
    exit /b 2
)

set "FAILURES=0"
for /f "usebackq delims=" %%P in ("%LIST%") do (
    dism /online /norestart /add-package:"%PKGDIR%\%%P" >nul 2>&1
    if errorlevel 1 set /a FAILURES+=1
)
del /q "%LIST%" >nul 2>&1

if not "%FAILURES%"=="0" exit /b 3
exit /b 0

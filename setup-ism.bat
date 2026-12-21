@echo off

rem Inno Setup 7 is 64-bit; %ProgramW6432% resolves to the 64-bit Program Files even from a 32-bit shell.
set PF=%ProgramW6432%
if "%PF%"=="" set PF=%PROGRAMFILES%

set isFolder=%PF%\Inno Setup 7
set ismFolder=%isFolder%\Include\ISM

set slnFolder=%~dp0
set libFolder=%slnFolder%_Lib\InnoSetup\ISM

echo on

if exist "%ismFolder%" rmdir /s /q "%ismFolder%"

echo Copying "%libFolder%" to "%ismFolder%"...
xcopy "%libFolder%" "%ismFolder%" /s /i /h || goto ERROR

@echo off

echo.
echo All OK. ISM folder is '%ismFolder%'
exit /b 0

:ERROR
@echo off
echo.
echo.
echo There were errors!
echo.
pause
exit /b 1

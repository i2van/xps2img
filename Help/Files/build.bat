@echo off

set scriptFolder=%~dp0
set pugFolder=pug
set htmlFiles=*.html
set pugPretty=--pretty
set pugOptions=

pushd %cd%
cd "%scriptFolder%"
if exist "%htmlFiles%" del /q "%htmlFiles%" || goto ERROR

@echo on

call pug %pugOptions% %* "%pugFolder%" || goto ERROR
move "%pugFolder%\%htmlFiles%" "%scriptFolder%" || goto ERROR

popd
@exit /b 0

:ERROR
popd
@exit /b 1

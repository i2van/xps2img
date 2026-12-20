@echo off

:: First command line parameter. Valid values: Debug, Release
set buildConfig=Release

:: If empty removes corresponding checks and build steps.
set checkHelpAndSetup=1
set buildHelp=1
set buildSetup=1

set logFile=build.log

if not "%~1"=="" set buildConfig=%~1

if exist "%logFile%" del /f /q "%logFile%"

set slnFolder=%~dp0
set helpFolder=%slnFolder%Help
set setupFolder=%slnFolder%Setup
set outFolder=%slnFolder%_bin\%buildConfig%
set ismFolder=%slnFolder%_Lib\InnoSetup\ISM
set ilMerge="%slnFolder%_Build\Bin\ILMerge.exe"
set buildScripts=%slnFolder%_Build\Scripts
set editBin=%buildScripts%\EditBin.bat

set PFx86=%PROGRAMFILES(x86)%
if "%PFx86%"=="" set PFx86=%PROGRAMFILES%

set msbuild=msbuld.exe

call :setMsBuild 2019 Enterprise   15.0 || ^
call :setMsBuild 2019 Professional 15.0 || ^
call :setMsBuild 2019 Community    15.0 || ^
call :setMsBuild 2017 Enterprise   15.0 || ^
call :setMsBuild 2017 Professional 15.0 || ^
call :setMsBuild 2017 Community    15.0

set nodeJs="%ProgramFiles%\nodejs\node.exe"
if not exist %nodeJs% set nodeJs="%PFx86%\nodejs\node.exe"
set pug="%USERPROFILE%\AppData\Roaming\npm\node_modules\pug-cli"
set hhc="%PFx86%\HTML Help Workshop\hhc.exe"

set isFolder=%PFx86%\Inno Setup 6
set isCompiler="%isFolder%\iscc.exe"
set isVersion=Inno Setup 6.0.3(u) or higher
set isDownload=http://www.jrsoftware.org/isdl.php

set buildOptions=/p:Configuration="%buildConfig%" /t:Rebuild "/l:FileLogger,Microsoft.Build.Engine;logfile=%logFile%;append=true;encoding=utf-8"

if "%checkHelpAndSetup%"=="" goto SKIP_SOFTWARE_CHECK

call :isInstalled %nodeJs% "node.js" "http://nodejs.org" || goto ERROR
call :isInstalled %pug% "pug-cli" "npm install -g pug-cli" || goto ERROR
call :isInstalled %hhc% "HTML Help Workshop" "http://www.microsoft.com/download/en/details.aspx?id=21138" || goto ERROR
call :isInstalled %isCompiler% "%isVersion%" "%isDownload%" || goto ERROR

:SKIP_SOFTWARE_CHECK

if exist "%isFolder%\Include\ISM" goto SKIP_ISM_COPY

@echo on
xcopy "%ismFolder%" "%isFolder%\Include\ISM" /s /i /h || goto ERROR
@echo off

:SKIP_ISM_COPY

@echo on

%msbuild% "%slnFolder%Xps2Img.sln" %buildOptions% || goto ERROR
%msbuild% "%slnFolder%Xps2ImgUI.sln" %buildOptions% || goto ERROR

@if "%buildHelp%"=="" goto NO_HELP
call "%helpFolder%\Files\build.bat" || goto ERROR
%hhc% "%helpFolder%\xps2img.hhp" && goto ERROR
copy "%helpFolder%\xps2img.chm" "%outFolder%" /Y || goto ERROR

:NO_HELP
@echo off

if /i not "%buildConfig%"=="Release" goto SKIP_ILMERGE

@echo on

%ilmerge% "/out:%outFolder%\xps2img_merged.exe" /t:exe "%outFolder%\xps2img.exe" "%outFolder%\Gnu.Getopt.dll" "%outFolder%\PerCederberg.Grammatica.Runtime.dll" "%outFolder%\CommandLine.dll" "%outFolder%\Xps2ImgLib.dll" "%outFolder%\xps2imgShared.dll" "%outFolder%\uk\CommandLine.resources.dll" "%outFolder%\uk\xps2imgShared.resources.dll" "%outFolder%\uk\xps2img.resources.dll"  || goto ERROR
move /y "%outFolder%\xps2img_merged.exe" "%outFolder%\xps2img.exe" || goto ERROR
move /y "%outFolder%\xps2img_merged.pdb" "%outFolder%\xps2img.pdb" || goto ERROR

%ilmerge% "/out:%outFolder%\xps2imgUI_merged.exe" /t:winexe "%outFolder%\xps2imgUI.exe" "%outFolder%\Gnu.Getopt.dll" "%outFolder%\PerCederberg.Grammatica.Runtime.dll" "%outFolder%\CommandLine.dll" "%outFolder%\Xps2ImgLib.dll" "%outFolder%\xps2imgShared.dll" "%outFolder%\Microsoft.WindowsAPICodePack.dll" "%outFolder%\uk\CommandLine.resources.dll" "%outFolder%\uk\xps2imgShared.resources.dll" "%outFolder%\uk\xps2imgUI.resources.dll" || goto ERROR
move /y "%outFolder%\xps2imgUI_merged.exe" "%outFolder%\xps2imgUI.exe" || goto ERROR
move /y "%outFolder%\xps2imgUI_merged.pdb" "%outFolder%\xps2imgUI.pdb" || goto ERROR

del /q "%outFolder%\*.dll" || goto ERROR

rmdir /s /q "%outFolder%\uk"

call "%editBin%"  "%outFolder%\xps2img.exe" || goto ERROR
call "%editBin%"  "%outFolder%\xps2imgUI.exe" || goto ERROR

@echo off

:SKIP_ILMERGE

@if "%buildSetup%"=="" goto NO_SETUP

@echo on
%isCompiler% /dBinariesPath=..\_bin\%buildConfig%\ "%setupFolder%\Xps2ImgSetup.iss" || goto IS_ERROR
@timeout 2 > nul
copy "%setupFolder%\_Output\Xps2ImgSetup-*.exe" "%outFolder%" /Y || goto ERROR
@echo off

:NO_SETUP
echo.
echo All OK. Output folder is '%outFolder%'
exit /b 0

:IS_ERROR
@echo off
echo.
echo.
echo IMPORTANT: Execute setup-ism.bat first!
echo %isVersion% is required. Download at %isDownload%

:ERROR
@echo off
echo.
echo.
echo There were errors!
echo.
pause
exit /b 1

:isInstalled
if exist "%~1" exit /b 0
echo.
echo %~2 is not found. Download or install: '%~3'
exit /b 1

:setMsBuild
if exist %msbuild% exit /b 0
set msbuild="%PFx86%\Microsoft Visual Studio\%~1\%~2\MSBuild\%~3\Bin\MSBuild.exe"
exit /b 1

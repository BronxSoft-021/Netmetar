@echo off
rem Pravi Windows Setup: setup\Netmetar-Setup-<verzija>.exe
rem 1) dist-prenos: program i merac sa .NET-om u sebi (radi i gde .NET nije instaliran), unapred preveden (ReadyToRun)
rem 2) Inno Setup 7 pravi jedan Setup.exe iz njega
cd /d "%~dp0"
set DOTNET_CLI_TELEMETRY_OPTOUT=1
set ISCC="C:\Program Files\Inno Setup 7\ISCC.exe"
if not exist %ISCC% set ISCC="C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
if not exist %ISCC% (
  echo.
  echo Nedostaje Inno Setup: instaliraj ga sa https://jrsoftware.org/isdl.php
  pause
  exit /b 1
)

if exist dist-prenos rmdir /s /q dist-prenos
echo Pakujem program (dist-prenos)...
dotnet publish Netmetar.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -p:PublishReadyToRun=true -nologo -v q -o dist-prenos
if errorlevel 1 goto greska
dotnet publish Merac -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -p:PublishReadyToRun=true -nologo -v q -o dist-prenos
if errorlevel 1 goto greska
copy /y LICENSE dist-prenos\ >nul
copy /y Licence.txt dist-prenos\ >nul
copy /y README.txt dist-prenos\ >nul

echo Pravim Setup...
%ISCC% /Qp Instalacija\Netmetar.iss
if errorlevel 1 goto greska

echo.
echo Gotovo: setup\Netmetar-Setup-*.exe
exit /b 0

:greska
echo.
echo Pakovanje nije uspelo.
pause
exit /b 1

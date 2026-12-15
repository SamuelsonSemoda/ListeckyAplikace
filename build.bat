@echo off
REM Sestaveni bez prav spravce: .NET SDK se nainstaluje jen do slozky .dotnet vedle projektu.
setlocal
set "DOTNET_ROOT=%~dp0.dotnet"
set DOTNET_CLI_TELEMETRY_OPTOUT=1
set DOTNET_NOLOGO=1
cd /d "%~dp0"
if not exist "%DOTNET_ROOT%\dotnet.exe" (
  echo Stahuji .NET 8 SDK do "%DOTNET_ROOT%" ...
  powershell -NoProfile -ExecutionPolicy Bypass -Command "[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; Invoke-WebRequest https://dot.net/v1/dotnet-install.ps1 -OutFile 'dotnet-install.ps1'" || goto :err
  powershell -NoProfile -ExecutionPolicy Bypass -File "dotnet-install.ps1" -Channel 8.0 -InstallDir "%DOTNET_ROOT%" || goto :err
)
"%DOTNET_ROOT%\dotnet.exe" publish Listecky.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish || goto :err
echo.
echo Hotovo: publish\Listecky.exe
pause & exit /b 0
:err
echo Sestaveni selhalo (zkontrolujte pripojeni k internetu / proxy).
pause & exit /b 1

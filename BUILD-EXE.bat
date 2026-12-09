@echo off
setlocal
cd /d "%~dp0"
echo ==========================================
echo   GIMBO LOCKER - EXE BUILDER
echo ==========================================
where dotnet >nul 2>&1
if errorlevel 1 (
  echo .NET 8 SDK wurde nicht gefunden.
  echo Bitte .NET 8 SDK fuer Windows installieren:
  echo https://dotnet.microsoft.com/download/dotnet/8.0
  pause
  exit /b 1
)
dotnet publish GIMBO-LOCKER.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "%~dp0publish"
if errorlevel 1 (
  echo Build fehlgeschlagen.
  pause
  exit /b 1
)
echo.
echo Fertig: publish\GIMBO-LOCKER.exe
pause

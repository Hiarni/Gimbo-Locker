@echo off
setlocal
cd /d "%~dp0"
echo ==========================================
echo   GIMBO LOCKER - EXE BUILDER
echo ==========================================
where dotnet >nul 2>&1
if errorlevel 1 (
  echo .NET 10 SDK wurde nicht gefunden.
  echo Bitte .NET 10 SDK fuer Windows installieren:
  echo https://dotnet.microsoft.com/download/dotnet/10.0
  pause
  exit /b 1
)
dotnet publish GimboLocker.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "%~dp0publish"
if errorlevel 1 (
  echo Build fehlgeschlagen.
  pause
  exit /b 1
)
echo.
echo Fertig: publish\GimboLocker.exe
pause

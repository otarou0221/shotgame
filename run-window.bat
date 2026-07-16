@echo off
setlocal

set "LOCAL_DOTNET=%~dp0.dotnet-win\dotnet.exe"
if exist "%LOCAL_DOTNET%" (
  "%LOCAL_DOTNET%" run --project "%~dp0ShootingGame.Windows.csproj"
  if errorlevel 1 pause
  exit /b %errorlevel%
)

dotnet run --project "%~dp0ShootingGame.Windows.csproj"
if errorlevel 1 pause

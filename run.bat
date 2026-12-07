@echo off
setlocal
set "DOTNET_ROOT=%ProgramFiles%\dotnet"
if not exist "%DOTNET_ROOT%\dotnet.exe" (
    set "DOTNET_ROOT=%USERPROFILE%\.dotnet"
)
if not exist "%DOTNET_ROOT%\dotnet.exe" (
    echo .NET 10 SDK was not found in the standard or user-local location.
    echo Install the .NET 10 SDK or add dotnet.exe to PATH.
    pause
    exit /b 1
)
set "PATH=%DOTNET_ROOT%;%PATH%"
"%DOTNET_ROOT%\dotnet.exe" run --project "%~dp0Restaurant_Management_System.csproj"
set "exitCode=%ERRORLEVEL%"
if not "%exitCode%"=="0" pause
exit /b %exitCode%

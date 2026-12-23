@echo off
chcp 65001 >nul
setlocal EnableDelayedExpansion

echo ==============================================================
echo   Bo Tinh Sat Thuong PvE Nghich Thuy Han 2.1 (Ban Viet hoa)
echo ==============================================================
echo.

set "DOTNET_CMD="

if exist "%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe" (
    "%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe" --list-sdks 2>nul | findstr /B "8." >nul
    if !errorlevel! equ 0 set "DOTNET_CMD=%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe"
)

if not defined DOTNET_CMD (
    where dotnet >nul 2>nul
    if !errorlevel! equ 0 (
        dotnet --list-sdks 2>nul | findstr /B "8." >nul
        if !errorlevel! equ 0 set "DOTNET_CMD=dotnet"
    )
)

if not defined DOTNET_CMD (
    echo [LOI] Chua tim thay .NET 8.0 SDK tren may tinh nay.
    echo.
    echo Vui long cai dat .NET 8.0 SDK (LTS, Windows x64) tai:
    echo   https://dotnet.microsoft.com/download/dotnet/8.0
    echo.
    echo Hoac mo PowerShell va chay:
    echo   winget install Microsoft.DotNet.SDK.8
    echo.
    pause
    exit /b 1
)

echo [OK] Dang dung SDK: %DOTNET_CMD%
echo [INFO] Dang khoi chay may chu cuc bo tai http://localhost:5218 ...
echo [INFO] Trinh duyet se tu dong mo sau 3 giay. Nhan Ctrl+C de dung.
echo.

start "" /b cmd /c "timeout /t 3 /nobreak >nul && start http://localhost:5218"
"%DOTNET_CMD%" run -c Release --no-launch-profile --project "%~dp0NshmCalculator.MudClient\NshmCalculator.MudClient.csproj" --urls http://localhost:5218

endlocal

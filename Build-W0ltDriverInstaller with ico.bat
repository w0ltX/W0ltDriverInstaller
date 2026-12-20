@echo off
setlocal
chcp 65001 >nul
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
    echo [HATA] .NET SDK bulunamadi veya dotnet PATH icinde degil.
    echo .NET 8 SDK'yi yukleyip bu dosyayi tekrar calistirin.
    pause
    exit /b 1
)

if not exist "%~dp0W0ltDriverInstaller.ico" (
    echo [HATA] W0ltDriverInstaller.ico bu klasorde bulunamadi.
    pause
    exit /b 1
)

echo W0ltDriverInstaller.exe bu BAT dosyasinin bulundugu klasore derleniyor...
dotnet publish "W0ltDriverInstaller.csproj" ^
    -c Release ^
    -r win-x64 ^
    --self-contained true ^
    -p:PublishSingleFile=true ^
    -p:IncludeNativeLibrariesForSelfExtract=true ^
    -p:EnableCompressionInSingleFile=true ^
    -p:ApplicationIcon="%~dp0W0ltDriverInstaller.ico" ^
    -p:PublishDir="%~dp0"

if errorlevel 1 (
    echo.
    echo [HATA] Derleme basarisiz oldu.
    pause
    exit /b 1
)

set "OUTPUT=%~dp0W0ltDriverInstaller.exe"
if not exist "%OUTPUT%" (
    echo [HATA] Beklenen EXE bulunamadi:
    echo %OUTPUT%
    pause
    exit /b 1
)

echo.
echo [BASARILI] W0ltDriverInstaller.exe olusturuldu:
echo %OUTPUT%
pause
exit /b 0

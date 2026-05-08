@echo off
title SetProcPriorityAffinity Publish

setlocal enabledelayedexpansion

echo ========================================
echo   SetProcPriorityAffinity Build Script
echo ========================================
echo.

set "PROJECT_DIR=%~dp0.."
set "OUTPUT_DIR=%PROJECT_DIR%\publish"

:: ============================================
:: 1. Clean previous output
:: ============================================
echo [1/4] Cleaning previous output ...
if exist "%OUTPUT_DIR%" (
    rmdir /s /q "%OUTPUT_DIR%" 2>nul
)
mkdir "%OUTPUT_DIR%" 2>nul

:: ============================================
:: 2. Publish single-file (ReadyToRun, no trimming)
:: ============================================
echo [2/4] Publishing (ReadyToRun + SingleFile) ...

dotnet publish "%PROJECT_DIR%\SetProcPriorityAffinity.csproj" ^
    -c Release ^
    -r win-x64 ^
    --self-contained true ^
    -o "%OUTPUT_DIR%" ^
    -p:PublishSingleFile=true ^
    -p:PublishReadyToRun=true ^
    -p:EnableCompressionInSingleFile=true ^
    -p:IncludeNativeLibrariesForSelfExtract=true ^
    -p:DebugType=embedded

if %errorlevel% neq 0 (
    echo [ERROR] Publish failed with code: %errorlevel%
    pause
    exit /b 1
)

:: ============================================
:: 3. Copy scripts and config
:: ============================================
echo [3/4] Copying scripts and config ...

copy "%PROJECT_DIR%\Scripts\install.bat"       "%OUTPUT_DIR%" >nul
copy "%PROJECT_DIR%\Scripts\uninstall.bat"     "%OUTPUT_DIR%" >nul
copy "%PROJECT_DIR%\cleancpu.config.json"      "%OUTPUT_DIR%" >nul
copy "%PROJECT_DIR%\appsettings.json"          "%OUTPUT_DIR%" >nul

:: ============================================
:: 4. Summary
:: ============================================
echo [4/4] Done!
echo.
echo Output: %OUTPUT_DIR%
echo.

if exist "%OUTPUT_DIR%\SetProcPriorityAffinity.exe" (
    for %%f in ("%OUTPUT_DIR%\SetProcPriorityAffinity.exe") do set "FILESIZE=%%~zf"
    set /a "SIZE_MB=!FILESIZE! / 1048576"
    echo   SetProcPriorityAffinity.exe           (!SIZE_MB! MB)
)
echo   install.bat
echo   uninstall.bat
echo   cleancpu.config.json
echo   appsettings.json
echo.
echo To install: cd %OUTPUT_DIR% ^&^& install.bat
echo.
pause

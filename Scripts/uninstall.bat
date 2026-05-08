@echo off
title SetProcPriorityAffinity Service Uninstall

echo ========================================
echo   SetProcPriorityAffinity Service Uninstall
echo ========================================
echo.

:: Check admin rights
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo [ERROR] Please run as Administrator.
    echo        Right-click uninstall.bat ^> Run as administrator.
    pause
    exit /b 1
)

sc query SetProcPriorityAffinity >nul 2>&1
if %errorlevel% neq 0 (
    echo Service "SetProcPriorityAffinity" is not installed.
    echo.
    pause
    exit /b 0
)

echo [1/2] Stopping service ...
net stop SetProcPriorityAffinity >nul 2>&1
if %errorlevel% equ 0 (
    echo   Service stopped.
) else (
    echo   Service already stopped or failed to stop.
)

echo [2/2] Deleting service ...
sc delete SetProcPriorityAffinity >nul 2>&1
if %errorlevel% equ 0 (
    echo   Service "SetProcPriorityAffinity" deleted.
) else (
    echo   Failed to delete service.
)

echo.
echo ========================================
echo   Done
echo ========================================
echo.
pause

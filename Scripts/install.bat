@echo off
title SetProcPriorityAffinity Service Install

echo ========================================
echo   SetProcPriorityAffinity Service Install
echo ========================================
echo.

:: Check admin rights
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo [ERROR] Please run as Administrator.
    echo        Right-click install.bat ^> Run as administrator.
    pause
    exit /b 1
)

set "SCRIPT_DIR=%~dp0"

if not exist "%SCRIPT_DIR%SetProcPriorityAffinity.exe" (
    echo [ERROR] SetProcPriorityAffinity.exe not found.
    echo        Place this script in the same directory as SetProcPriorityAffinity.exe.
    pause
    exit /b 1
)

echo [1/2] Installing service ...

sc create SetProcPriorityAffinity binPath="%SCRIPT_DIR%SetProcPriorityAffinity.exe" start=auto displayname="SetProcPriorityAffinity" >nul 2>&1
if %errorlevel% equ 0 (
    echo   Service "SetProcPriorityAffinity" created.
) else (
    echo   Service "SetProcPriorityAffinity" already exists or creation failed.
)

sc description SetProcPriorityAffinity "Automatically sets CPU priority and affinity for configured processes." >nul 2>&1

echo [2/2] Starting service ...
net start SetProcPriorityAffinity >nul 2>&1
if %errorlevel% equ 0 (
    echo   Service started.
) else (
    echo   Failed to start. Try: net start SetProcPriorityAffinity
)

echo.
echo ========================================
echo   Done
echo ========================================
echo.
echo Commands:
echo   Start  : net start SetProcPriorityAffinity
echo   Stop   : net stop SetProcPriorityAffinity
echo   Status : sc query SetProcPriorityAffinity
echo   Remove : uninstall.bat
echo.
pause

@echo off
chcp 65001 >nul
cd /d "%~dp0"
if not exist "AntigravityAura.exe" (
    powershell -ExecutionPolicy Bypass -File "%~dp0build.ps1"
)
start "" "%~dp0AntigravityAura.exe" --uninstall

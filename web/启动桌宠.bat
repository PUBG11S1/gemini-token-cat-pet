@echo off
chcp 65001 >nul
echo 正在启动 Gemini 星夜猫粮桌宠 (http://127.0.0.1:8765)...
start "" http://127.0.0.1:8765/
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0serve.ps1" -Port 8765

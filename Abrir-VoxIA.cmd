@echo off
cd /d "%~dp0"
python -B tools\motores.py
if errorlevel 1 pause

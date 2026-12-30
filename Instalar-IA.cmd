@echo off
cd /d "%~dp0"
echo VoxIA - instalacao local de Ollama, llama.cpp e Qwen3. Reserve 10 GiB.
python -B tools\motores.py --instalar
if errorlevel 1 goto failed
echo Testes concluidos. Use Abrir-VoxIA.cmd para iniciar.
pause
exit /b 0
:failed
echo Verifique a mensagem acima.
pause
exit /b 1

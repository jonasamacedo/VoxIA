@echo off
setlocal
cd /d "%~dp0" || exit /b 1
if not exist out mkdir out
set "CSC=%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "SPEECH="
for /r "%windir%\Microsoft.NET\assembly\GAC_MSIL\System.Speech" %%F in (System.Speech.dll) do if exist "%%F" set "SPEECH=%%F"
if not defined SPEECH exit /b 2
"%CSC%" "/reference:%SPEECH%" @VoxIA.rsp
if not "%errorlevel%"=="0" exit /b 1
if /I "%~1"=="qa" goto qa
if /I "%~1"=="benchmark" goto bench
exit /b 0
:qa
pushd out || exit /b 1
if exist teste.log move /Y teste.log teste-anterior.log >nul
start "" /wait /b VoxIA.exe --teste
if not "%errorlevel%"=="0" exit /b 1
if not exist teste.log exit /b 1
type teste.log
popd
"%CSC%" /nologo /target:exe /platform:x64 /codepage:65001 /out:out\Loopback.exe /reference:System.Web.Extensions.dll /reference:System.Net.Http.dll tests\Loopback.cs Providers.cs LocalEngine.cs
if not "%errorlevel%"=="0" exit /b 1
out\Loopback.exe
exit /b %errorlevel%
:bench
"%CSC%" /nologo /target:exe /codepage:65001 /out:out\Benchmark.exe "/reference:%SPEECH%" /reference:System.Web.Extensions.dll /reference:System.Net.Http.dll tools\Benchmark.cs Providers.cs LocalEngine.cs
if not "%errorlevel%"=="0" exit /b 1
out\Benchmark.exe
exit /b %errorlevel%

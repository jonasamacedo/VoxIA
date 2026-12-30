$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force out | Out-Null
$speech=Get-ChildItem "$env:windir\Microsoft.NET\assembly\GAC_MSIL\System.Speech" -Recurse -Filter System.Speech.dll | Select-Object -First 1
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /codepage:65001 /out:out\VoxIA.exe /reference:$($speech.FullName) /reference:System.Web.Extensions.dll /reference:System.Net.Http.dll /reference:System.Security.dll VoxIA.cs Central.cs Recursos.cs Comandos.cs Biblioteca.cs Providers.cs CLIProviders.cs LocalEngine.cs Selection.cs Dosvox.cs Speech.cs
if ($LASTEXITCODE){throw 'Compilação'}

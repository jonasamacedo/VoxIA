$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force out | Out-Null
$speech=Get-ChildItem "$env:windir\Microsoft.NET\assembly\GAC_MSIL\System.Speech" -Recurse -Filter System.Speech.dll | Select-Object -First 1
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /reference:$($speech.FullName) "@VoxIA.rsp"
if ($LASTEXITCODE){throw 'Compilação'}

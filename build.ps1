$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$fw = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319"
$wpf = Join-Path $fw "WPF"
$out = Join-Path $root "bin\AntigravityAppshots.exe"
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
& (Join-Path $fw "csc.exe") /nologo /target:winexe /platform:x64 /optimize+ /utf8output "/out:$out" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll "/reference:$wpf\UIAutomationClient.dll" "/reference:$wpf\UIAutomationTypes.dll" "/reference:$wpf\WindowsBase.dll" (Join-Path $root "src\Appshots.cs")
if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $LASTEXITCODE" }
Write-Host "Built $out"


$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs=@("WindowsBase","PresentationCore","PresentationFramework","UIAutomationClient","UIAutomationTypes") | ForEach-Object {"/r:$fx\WPF\$_.dll"}
$refs+="/r:System.Web.Extensions.dll","/r:System.Security.dll","/r:System.Xaml.dll","/r:Microsoft.CSharp.dll"
& "$fx\csc.exe" /nologo /codepage:65001 /optimize+ /target:winexe /out:..\StudyLens5.exe /win32manifest:app.manifest /win32icon:StudyLens.ico $refs *.cs
if ($LASTEXITCODE -ne 0) { throw "Error al compilar" }

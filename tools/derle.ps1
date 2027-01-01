# Pervaz'ı derler: cikti\Pervaz\ (uygulama)
param([switch]$Kurulum)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'cikti\Pervaz'
$csc = Get-ChildItem "${env:ProgramFiles(x86)}\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe","$env:ProgramFiles\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $csc) { throw 'Visual Studio Build Tools (Roslyn csc) bulunamadı.' }
$fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
New-Item -ItemType Directory -Force $out | Out-Null
$refs = 'mscorlib','System','System.Core','System.Drawing','System.Windows.Forms','System.Web.Extensions','System.IO.Compression','System.IO.Compression.FileSystem','System.Runtime','System.Threading.Tasks','System.Runtime.InteropServices.WindowsRuntime','Microsoft.CSharp','System.Data','System.Xaml','WPF\PresentationFramework','WPF\PresentationCore','WPF\WindowsBase','WPF\UIAutomationTypes' | ForEach-Object { "/r:$fx\$_.dll" }
$refs += 'Windows.Media','Windows.Foundation','Windows.Storage','Windows.Devices' | ForEach-Object { "/r:$env:windir\System32\WinMetadata\$_.winmd" }
$icon = Join-Path $root 'assets\pervaz.ico'
$opts = @('/nologo','/noconfig','/nostdlib','/target:winexe','/platform:x64','/optimize+','/unsafe+','/langversion:latest','/nowarn:1701,1702',"/out:$out\Pervaz.exe","/win32manifest:$root\src\host\app.manifest","/r:$root\lib\Microsoft.Web.WebView2.Core.dll") + $refs
if (Test-Path $icon) { $opts += "/win32icon:$icon" }
& $csc.FullName @opts (Get-ChildItem "$root\src\host\*.cs").FullName
if ($LASTEXITCODE) { throw 'Derleme hatası' }
Copy-Item "$root\lib\Microsoft.Web.WebView2.Core.dll","$root\lib\WebView2Loader.dll" $out -Force
Copy-Item "$root\lib\WebView2-LICENSE.txt" $out -Force
robocopy "$root\web" "$out\web" /MIR /XF dene*.html /NFL /NDL /NJH /NJS /NP | Out-Null
$global:LASTEXITCODE = 0
"Uygulama hazir: $out"
if ($Kurulum) { & "$PSScriptRoot\kurulum-derle.ps1" }

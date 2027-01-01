# Tek dosyalık kurulum programını üretir: cikti\Pervaz-Kurulum.exe
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent; $app = Join-Path $root 'cikti\Pervaz'; $ara = Join-Path $root 'cikti\ara'; $out = Join-Path $root 'cikti\Pervaz-Kurulum.exe'
if (-not (Test-Path "$app\Pervaz.exe")) { throw 'Önce tools\derle.ps1 çalıştır.' }
$csc = Get-ChildItem "${env:ProgramFiles(x86)}\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe","$env:ProgramFiles\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
$fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
New-Item -ItemType Directory -Force $ara | Out-Null
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$zip = "$ara\yuk.zip"; if (Test-Path $zip) { Remove-Item $zip }
[IO.Compression.ZipFile]::CreateFromDirectory($app, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)
$refs = 'mscorlib','System','System.Core','System.Drawing','System.Windows.Forms','System.IO.Compression','System.IO.Compression.FileSystem','System.Xaml','WPF\PresentationFramework','WPF\PresentationCore','WPF\WindowsBase' | ForEach-Object { "/r:$fx\$_.dll" }
& $csc.FullName /nologo /noconfig /nostdlib /target:winexe /platform:x64 /optimize+ /langversion:latest '/nowarn:1701,1702' "/out:$out" "/win32icon:$root\assets\pervaz.ico" "/win32manifest:$root\src\host\app.manifest" "/res:$zip,yuk.zip" "/res:$root\assets\pervaz.ico,pervaz.ico" "/res:$root\web\thumbs\yilbasi.jpg,kapak.jpg" @refs "$root\src\installer\Kurulum.cs"
if ($LASTEXITCODE) { throw 'Kurulum derlenemedi' }
"Kurulum hazir: $out ($([math]::Round((Get-Item $out).Length / 1MB, 1)) MB)"

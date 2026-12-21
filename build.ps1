param([string]$OutFile=(Join-Path $PSScriptRoot 'DUGA.build.exe'))
$ErrorActionPreference='Stop'
$root=Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
$csc=Join-Path $root 'csc.exe'
$wpf=Join-Path $root 'WPF'
$refs='WindowsBase','PresentationCore','PresentationFramework','System.Xaml','System.Windows.Forms','System.Drawing','System.Xml.Linq','UIAutomationTypes'|ForEach-Object{
 $f=Join-Path $wpf "$_.dll";if(!(Test-Path -LiteralPath $f)){$f=Join-Path $root "$_.dll"};"/r:$f"
}
$icon=Join-Path $PSScriptRoot 'DUGA-Orb.ico'
$cs=Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' -File|ForEach-Object FullName
& $csc /nologo /target:winexe /optimize+ /platform:anycpu "/win32icon:$icon" "/out:$OutFile" $refs $cs
if($LASTEXITCODE -ne 0){throw "DUGA build failed: $LASTEXITCODE"}
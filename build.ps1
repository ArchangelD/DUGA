param([string]$OutFile)
$ErrorActionPreference='Stop'
$repository=$PSScriptRoot
$source=$repository
if(-not $OutFile){$OutFile=Join-Path $repository 'dist\DUGA.exe'}
$OutFile=[IO.Path]::GetFullPath($OutFile)
$directory=Split-Path -Parent $OutFile
if(!(Test-Path -LiteralPath $directory -PathType Container)){New-Item -ItemType Directory -Path $directory -Force|Out-Null}
$framework=Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
$csc=Join-Path $framework 'csc.exe'
$wpf=Join-Path $framework 'WPF'
if(!(Test-Path -LiteralPath $csc)){throw 'The 64-bit .NET Framework C# compiler is required. Install or enable .NET Framework 4.8.'}
$refs='WindowsBase','PresentationCore','PresentationFramework','System.Xaml','System.Windows.Forms','System.Drawing','System.Xml.Linq','UIAutomationTypes'|ForEach-Object{
 $f=Join-Path $wpf "$_.dll";if(!(Test-Path -LiteralPath $f)){$f=Join-Path $framework "$_.dll"};if(!(Test-Path -LiteralPath $f)){throw "Missing reference: $_"};"/r:$f"
}
$icon=Join-Path $source 'DUGA-Orb.ico'
$cs=Get-ChildItem -LiteralPath $source -Filter '*.cs' -File|Sort-Object Name|ForEach-Object FullName
if(!$cs){throw 'No application source files found.'}
& $csc /nologo /target:winexe /optimize+ /platform:anycpu "/win32icon:$icon" "/out:$OutFile" $refs $cs
if($LASTEXITCODE -ne 0){throw "DUGA build failed: $LASTEXITCODE"}
Get-Item -LiteralPath $OutFile|Select-Object FullName,Length,@{Name='Version';Expression={$_.VersionInfo.FileVersion}}

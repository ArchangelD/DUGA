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
$assets=Join-Path $source 'Assets'
$phosphor=@("/resource:$(Join-Path $assets 'Phosphor.pack.gz'),DUGA.Phosphor.pack","/resource:$(Join-Path $assets 'Phosphor-LICENSE.txt'),DUGA.Phosphor.License.txt","/resource:$(Join-Path $assets 'Phosphor-ru.tsv'),DUGA.Phosphor.ru")
foreach($name in 'Phosphor.pack.gz','Phosphor-LICENSE.txt','Phosphor-ru.tsv'){if(!(Test-Path -LiteralPath (Join-Path $assets $name))){throw "Missing Phosphor asset: $name"}}
& $csc /nologo /target:winexe /optimize+ /platform:anycpu "/win32icon:$icon" "/resource:$icon,DUGA.Brand.ico" $phosphor "/out:$OutFile" $refs $cs
if($LASTEXITCODE -ne 0){throw "DUGA build failed: $LASTEXITCODE"}
Get-Item -LiteralPath $OutFile|Select-Object FullName,Length,@{Name='Version';Expression={$_.VersionInfo.FileVersion}}

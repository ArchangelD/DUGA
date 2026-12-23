param(
 [Parameter(Mandatory=$true)][string]$AppExe,
 [string]$Version = '2.81',
 [string]$MakeNSIS = 'makensis.exe',
 [string]$CoreExe
)
$ErrorActionPreference='Stop'
if($Version -notmatch '^\d+\.\d+$'){throw 'Expected major.minor version.'}
$app=(Resolve-Path -LiteralPath $AppExe).Path
$icon=Join-Path $PSScriptRoot 'DUGA-Orb.ico'
$out=Join-Path (Split-Path $app -Parent) "DUGA-Setup-$Version.exe"
$temp=Join-Path $env:TEMP ('DUGA-build-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp | Out-Null
try{
 if($CoreExe){$core=(Resolve-Path -LiteralPath $CoreExe).Path}
 else{
  $core=Join-Path $temp "DUGA-Setup-Core-$Version.exe"
  Push-Location $PSScriptRoot
  try{
   & $MakeNSIS /WX "/DVERSION=$Version" "/DVERSION_FULL=$Version.0.0" "/DAPP_EXE=$app" "/DAPP_ICON=$icon" "/DOUTPUT_EXE=$core" DUGA-Setup.nsi
   if($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $core)){throw 'Core installer build failed.'}
  }finally{Pop-Location}
 }
 $coreHash=(Get-FileHash -LiteralPath $core).Hash.ToLowerInvariant()
 $appHash=(Get-FileHash -LiteralPath $app).Hash.ToLowerInvariant()
 $config=Join-Path $temp 'SetupBuild.cs'
 $code=@"
using System.Reflection;
using System.Runtime.Versioning;
[assembly: AssemblyTitle("DUGA Setup")]
[assembly: AssemblyDescription("DUGA Windows Installer")]
[assembly: AssemblyProduct("DUGA")]
[assembly: AssemblyVersion("$Version.0.0")]
[assembly: AssemblyFileVersion("$Version.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8")]
namespace DugaSetup {
 static class SetupBuild {
  internal const string Version="$Version";
  internal const string CoreHash="$coreHash";
  internal const string AppHash="$appHash";
 }
}
"@
 [IO.File]::WriteAllText($config,$code,[Text.UTF8Encoding]::new($true))
 $root=Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
 $csc=Join-Path $root 'csc.exe'
 $wpf=Join-Path $root 'WPF'
 $refs='WindowsBase','PresentationCore','PresentationFramework','System.Xaml','UIAutomationTypes'|ForEach-Object{
  $f=Join-Path $wpf "$_.dll";if(!(Test-Path -LiteralPath $f)){$f=Join-Path $root "$_.dll"};"/r:$f"
 }
 & $csc /nologo /target:winexe /optimize+ /platform:anycpu "/win32icon:$icon" "/resource:$icon,DUGA.Brand.ico" "/win32manifest:$PSScriptRoot\installer\Setup.manifest" "/resource:$PSScriptRoot\installer\SetupWindow.xaml,DUGA.SetupWindow.xaml" "/resource:$core,DUGA.Core.exe" "/out:$out" $refs "$PSScriptRoot\installer\DarkSetup.cs" (Join-Path $PSScriptRoot "DugaBrand.cs") $config
 if($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $out)){throw 'Dark setup build failed.'}
 Get-FileHash -LiteralPath $out -Algorithm SHA256
}finally{
 # Build scratch only; remove known files individually to avoid touching other data.
 if(Test-Path -LiteralPath "$temp\SetupBuild.cs"){Remove-Item -LiteralPath "$temp\SetupBuild.cs" -Force}
 if(Test-Path -LiteralPath "$temp\DUGA-Setup-Core-$Version.exe"){Remove-Item -LiteralPath "$temp\DUGA-Setup-Core-$Version.exe" -Force}
 if(Test-Path -LiteralPath $temp){Remove-Item -LiteralPath $temp}
}

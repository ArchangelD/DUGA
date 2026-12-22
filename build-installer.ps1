param(
  [Parameter(Mandatory=$true)][string]$AppExe,
  [string]$Version = '2.47',
  [string]$MakeNSIS = 'makensis.exe'
)
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+$') { throw 'Expected major.minor version.' }
$app = (Resolve-Path -LiteralPath $AppExe).Path
$icon = Join-Path $PSScriptRoot 'DUGA-Orb.ico'
$out = Join-Path (Split-Path $app -Parent) "DUGA-Setup-$Version.exe"
Push-Location $PSScriptRoot
try {
  & $MakeNSIS /WX "/DVERSION=$Version" "/DVERSION_FULL=$Version.0.0" "/DAPP_EXE=$app" "/DAPP_ICON=$icon" "/DOUTPUT_EXE=$out" DUGA-Setup.nsi
  if ($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $out)) { throw 'Installer build failed.' }
  Get-FileHash -Algorithm SHA256 -LiteralPath $out
} finally { Pop-Location }

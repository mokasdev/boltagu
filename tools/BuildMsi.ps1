param([Parameter(Mandatory)][string]$Exe)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = (Resolve-Path -LiteralPath $Exe).Path
if ([IO.Path]::GetFileName($exe) -cne 'Boltagu.exe') { throw 'Expected Boltagu.exe' }
$version = [Reflection.AssemblyName]::GetAssemblyName($exe).Version.ToString(3)
$out = Join-Path $root 'dist'
# 증분 빌드는 버전만 바뀌면 새 MSI를 만들지 않는다.
dotnet build (Join-Path $root 'installer') -c Release -nologo -v q --no-incremental "-p:Version=$version" "-p:Payload=$(Split-Path -Parent $exe)" -o $out
if ($LASTEXITCODE) { throw 'MSI build failed' }
Get-ChildItem -LiteralPath $out -Recurse -Filter "Boltagu-Windows-$version.msi" | Select-Object -First 1

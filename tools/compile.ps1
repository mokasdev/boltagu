param(
    [Parameter(Mandatory = $true)][string]$File,
    [string]$Profile = 'ps_5_0'
)

$ErrorActionPreference = 'Stop'
$source = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'ShaderCompiler.cs'))
Add-Type -TypeDefinition "#define SCRIPT`n$source"

$path = (Resolve-Path -LiteralPath $File).ProviderPath
$clock = [Diagnostics.Stopwatch]::StartNew()
$result = [Boltagu.Build.ShaderCompiler]::Compile($path, $Profile)
$clock.Stop()

foreach ($message in $result.Messages) { Write-Output $message.ToString() }
$seconds = $clock.Elapsed.TotalSeconds.ToString('0.00', [Globalization.CultureInfo]::InvariantCulture)
if ($null -eq $result.Bytes) {
    Write-Output "FAILED after $seconds s"
    exit 1
}
Write-Output "OK: $($result.Instructions) instructions, $($result.Bytes.Length) bytes, $seconds s"
exit 0

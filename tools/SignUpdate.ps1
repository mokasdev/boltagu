param([Parameter(Mandatory)][string]$Exe)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = (Resolve-Path -LiteralPath $Exe).Path
$msi = & "$PSScriptRoot\BuildMsi.ps1" -Exe $exe | Select-Object -Last 1
$version = [Reflection.AssemblyName]::GetAssemblyName($exe).Version.ToString(3)
$sha = (Get-FileHash -LiteralPath $msi.FullName).Hash.ToLowerInvariant()
$text = "Boltagu`n$version`n$($msi.Length)`n$sha`n"
$key = [Security.Cryptography.CngKey]::Open('Boltagu.Release.v1')
$rsa = [Security.Cryptography.RSACng]::new($key)
try {
    $sig = $rsa.SignData([Text.Encoding]::UTF8.GetBytes($text), [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
    $assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($exe))
    $verify = $assembly.GetType('Boltagu.Updates.UpdateFeed').GetField('PublicKey', 'NonPublic,Static').GetRawConstantValue()
    if ($rsa.ToXmlString($false) -cne $verify) { throw 'Update signing key does not match the embedded public key' }
} finally { $rsa.Dispose(); $key.Dispose() }
$json = [ordered]@{version=$version;size=$msi.Length;sha256=$sha;signature=[Convert]::ToBase64String($sig)} | ConvertTo-Json -Compress
$output = Join-Path $root 'site\updates'
[void][IO.Directory]::CreateDirectory($output)
[IO.File]::WriteAllText((Join-Path $output 'stable.json'), $json, [Text.UTF8Encoding]::new($false))

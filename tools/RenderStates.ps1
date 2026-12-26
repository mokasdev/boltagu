param([Parameter(Mandatory)][string]$Exe, [Parameter(Mandatory)][string]$States, [Parameter(Mandatory)][string]$Frames, [double]$Scale = 1)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase,PresentationFramework
[void][Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $Exe).Path)
[void][IO.Directory]::CreateDirectory($Frames)
$i = 0
foreach ($s in (Get-Content -LiteralPath $States -Raw | ConvertFrom-Json)) {
    $v = [Boltagu.PetView]::new()
    foreach ($p in $s.PSObject.Properties) {
        if ($p.Name -eq 'Stroke') { $v.Stroke = [Windows.Vector]::new($p.Value[0], $p.Value[1]) }
        elseif ($p.Name -ne 'x') { $v.($p.Name) = $p.Value }
    }
    $bitmap = [Boltagu.Art.HamsterArt]::Render($v, $Scale)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.File]::Create((Join-Path $Frames ('{0:D4}.png' -f $i)))
    try { $encoder.Save($stream) } finally { $stream.Dispose() }
    $i++
}

param([Parameter(Mandatory)][string]$Exe,[Parameter(Mandatory)][string]$Output,[Parameter(Mandatory)][string]$Preview)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase,PresentationFramework
[void][Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $Exe).Path)
function IconPng([int]$size) {
    $image=[Boltagu.Art.HamsterArt]::CornerIcon('Golden',$size,'Natural')
    $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($image))
    $stream=[IO.MemoryStream]::new()
    try { $encoder.Save($stream); return ,$stream.ToArray() } finally { $stream.Dispose() }
}
$sizes=16,20,24,32,40,48,64,96,128,256
$entries=@{}
foreach ($size in $sizes) { $entries[$size]=IconPng $size }
$stream=[IO.MemoryStream]::new()
$writer=[IO.BinaryWriter]::new($stream)
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$sizes.Length)
    $offset=6+16*$sizes.Length
    foreach ($size in $sizes) {
        $writer.Write([byte]($size%256))
        $writer.Write([byte]($size%256))
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([int]$entries[$size].Length)
        $writer.Write([int]$offset)
        $offset+=$entries[$size].Length
    }
    foreach ($size in $sizes) { $writer.Write([byte[]]$entries[$size]) }
    [IO.File]::WriteAllBytes($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output),$stream.ToArray())
    [IO.File]::WriteAllBytes($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Preview),(IconPng 512))
} finally { $writer.Dispose() }

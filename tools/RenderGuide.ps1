param([Parameter(Mandatory)][string]$Exe,[Parameter(Mandatory)][string]$Frames)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase,PresentationFramework
[void][Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $Exe).Path)
[void][IO.Directory]::CreateDirectory($Frames)
foreach ($m in [Enum]::GetValues([Boltagu.Mood])) {
    $v = [Boltagu.PetView]::new()
    $v.Mood=$v.Before=$m
    $v.Facing=.18
    $v.Loudness=.84
    $v.Cheeks=.25
    $v.Speed=.88
    $v.Touch=1
    $v.Touched='CheekR'
    $v.Stroke=[Windows.Vector]::new(.7,.1)
    $v.Pull=[Windows.Vector]::new(13,3)
    if ($m -in @('Wheel','HopOn','HopOff','Tumble')) {$v.WheelShown=1;$v.Facing=1}
    if ($m -in @('Count','SpitOut','Full')) {$v.Cheeks=1}
    if ($m -eq 'HighFive') {$v.Touched='HandL'}
    if ($m -eq 'EarFlick') {$v.Touched='EarL'}
    if ($m -eq 'Nuzzle') {$v.Touched='Head'}
    if ($m -eq 'Tickle') {$v.Touched='Belly'}
    $length = [Boltagu.MoodTimes]::Of($m)
    if (!$length) {$length=1.8}
    foreach ($i in 0..17) {
        $v.MoodTime=$length*$i/18
        $v.Clock=4+$v.MoodTime
        $v.WheelAngle=$v.MoodTime*6
        $b=[Boltagu.Art.HamsterArt]::Render($v,1.35)
        $enc=[Windows.Media.Imaging.PngBitmapEncoder]::new()
        $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($b))
        $stream=[IO.File]::Create((Join-Path $Frames "$m-$i.png"))
        try {$enc.Save($stream)} finally {$stream.Dispose()}
    }
}

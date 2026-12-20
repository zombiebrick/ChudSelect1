# Vector masters for the 4 foil-printed ability badges and Daniel crest.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
$dest="$PSScriptRoot/../Assets/ChudSelect/Resources"
function New-Badge($name,$art) {
    $v=[Windows.Media.DrawingVisual]::new()
    $ctx=$v.RenderOpen()
    $ctx.PushTransform([Windows.Media.ScaleTransform]::new(2,2))
    function Add-Ink($color,$path) {
        $brush=[Windows.Media.SolidColorBrush]::new([Windows.Media.ColorConverter]::ConvertFromString($color))
        $ctx.DrawGeometry($brush,$null,[Windows.Media.Geometry]::Parse($path))
    }
    $red='#B12529'; $gold='#E5B56A'; $white='#FFF0CE'; $black='#221B19'
    Add-Ink $gold 'M4 14 L14 4 H86 L96 14 V86 L86 96 H14 L4 86Z'
    Add-Ink $black 'M7 15 L15 7 H85 L93 15 V85 L85 93 H15 L7 85Z'
    Add-Ink $red 'M10 16 L16 10 H84 L90 16 V42 L50 19 L10 42Z'
    Add-Ink $gold 'M10 47 L50 22 L90 47 L50 28Z M18 87 H40 L47 90 H18Z M82 87 H60 L53 90 H82Z'
    & $art
    $ctx.Pop()
    $ctx.Close()
    $img=[Windows.Media.Imaging.RenderTargetBitmap]::new(200,200,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $img.Render($v)
    $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($img))
    $file=[IO.File]::Create("$dest/$name.png")
    try {$encoder.Save($file)} finally {$file.Dispose()}
}
New-Badge RatCrest {
    Add-Ink $white 'M33 47 C3 14 54 11 48 39 Q55 38 62 43 C62 20 95 30 76 52 L87 69 L65 72 L48 86 L18 82 Q36 71 33 47Z'
    Add-Ink $black 'M33 42 C17 23 46 20 43 39Z M56 54 L67 57 Q62 66 56 54Z M77 65 L86 65 L87 69 L79 69Z M26 79 L49 65 L40 76 L55 70 L43 83Z'
    Add-Ink $gold 'M66 68 L94 76 L65 71Z M65 72 L86 84 L63 74Z'
}
New-Badge RatChomp {
    Add-Ink $red 'M19 47 Q50 22 81 47 Q79 78 50 84 Q20 75 19 47Z'
    Add-Ink $black 'M21 51 Q50 40 79 51 L71 69 Q50 80 29 69Z'
    Add-Ink $white 'M31 43 L48 40 V61 L34 60Z M51 40 L69 43 L65 60 L51 61Z M36 79 L39 66 H48 V81Z M52 81 V66 H61 L64 79Z'
    Add-Ink $gold 'M15 65 L26 58 L18 72Z M85 65 L74 58 L82 72Z M34 57 L48 59 V62 L34 61Z M51 59 L65 57 V61 L51 62Z'
}
New-Badge RatDive {
    Add-Ink $gold 'M13 68 Q50 49 87 68 Q50 91 13 68Z'
    Add-Ink $black 'M20 68 Q50 58 80 68 Q50 80 20 68Z'
    Add-Ink $white 'M44 69 C41 50 24 56 26 39 C29 21 57 27 72 38 C58 33 33 31 34 41 C34 48 59 47 60 68Z M17 54 L23 48 L32 60Z M71 57 L84 47 L83 56Z'
    Add-Ink $red 'M36 73 L50 78 L64 73 L50 86Z'
}
New-Badge RatLight {
    Add-Ink $white 'M18 70 L59 51 L64 62 L23 81Z M62 47 C82 40 53 34 72 17 C65 34 95 39 62 47Z'
    Add-Ink $gold 'M18 70 L31 64 L36 75 L23 81Z M64 48 L70 45 L75 56 L69 59Z'
    Add-Ink $red 'M60 50 L65 47 L70 59 L65 61Z M78 53 L87 50 L82 58Z M74 62 L82 66 L72 68Z'
}
New-Badge RatRush {
    Add-Ink $red 'M28 78 Q8 64 30 38 L31 54 L51 18 L61 43 L78 36 Q92 70 65 80Z'
    Add-Ink $white 'M56 22 L29 59 L46 57 L39 86 L74 43 L55 46Z'
    Add-Ink $gold 'M34 26 L27 20 L39 22Z M70 28 L81 18 L76 30Z M12 60 L23 70 L13 68Z'
}

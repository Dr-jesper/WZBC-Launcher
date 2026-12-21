<#
.SYNOPSIS
    Regenerates the launcher's rounded-square application icon from the club logo.

.DESCRIPTION
    Renders the club enchanting-table artwork onto a #5F1885 rounded square
    (corner radius 22.5% of the edge, anti-aliased, fully transparent corners)
    at 16/24/32/48/64/128/256 px and packs every size as a 32-bit RGBA PNG
    frame into one .ico file. Each size is rendered directly from the source
    artwork rather than downscaled from the 256 px frame, so small sizes stay
    as sharp as the source allows. The output is deterministic for a given
    source image.

.PARAMETER MacIconPng
    Optional path for a 1024 px PNG master used by the macOS bundle icon and the
    Avalonia window icon. Follows the macOS icon grid: an 824 px rounded tile
    centred on a transparent 1024 px canvas, same corner ratio and artwork scale.

.EXAMPLE
    ./scripts/conduit/New-ClubIcon.ps1

.EXAMPLE
    ./scripts/conduit/New-ClubIcon.ps1 -MacIconPng src/SHOU.Launcher.Desktop/Assets/Conduit/app-icon.png
#>
[CmdletBinding()]
param(
    [string]$Source = (Join-Path $PSScriptRoot '../../Plain Craft Launcher 2/Images/Wzbc/club-logo.png'),
    [string]$Output = (Join-Path $PSScriptRoot '../../Plain Craft Launcher 2/Images/Wzbc/club.ico'),
    [int[]]$Sizes = @(16, 24, 32, 48, 64, 128, 256),
    [double]$CornerRatio = 0.225,
    [double]$ArtworkScale = 0.88,
    [string]$MacIconPng = ''
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, WindowsBase

$Source = (Resolve-Path -LiteralPath $Source).Path
$Output = [IO.Path]::GetFullPath($Output)

$logo = [Windows.Media.Imaging.BitmapImage]::new()
$logo.BeginInit()
$logo.CacheOption = [Windows.Media.Imaging.BitmapCacheOption]::OnLoad
$logo.UriSource = [Uri]::new($Source)
$logo.EndInit()
$logo.Freeze()

# Use the artwork's own backdrop colour for the tile so the scaled artwork
# has no visible seam; it is the club purple (#5F1885 within rounding).
$probe = [byte[]]::new(4)
[Windows.Media.Imaging.FormatConvertedBitmap]::new($logo, [Windows.Media.PixelFormats]::Bgra32, $null, 0).CopyPixels(
    [Windows.Int32Rect]::new(2, 2, 1, 1), $probe, 4, 0)
$tile = [Windows.Media.Color]::FromRgb($probe[2], $probe[1], $probe[0])
$tileBrush = [Windows.Media.SolidColorBrush]::new($tile)
$tileBrush.Freeze()

function New-ClubTilePng([int]$Canvas, [double]$Tile) {
    $visual = [Windows.Media.DrawingVisual]::new()
    [Windows.Media.RenderOptions]::SetBitmapScalingMode($visual, [Windows.Media.BitmapScalingMode]::HighQuality)
    [Windows.Media.RenderOptions]::SetEdgeMode($visual, [Windows.Media.EdgeMode]::Unspecified)
    $dc = $visual.RenderOpen()
    $radius = $Tile * $CornerRatio
    $inset = ($Canvas - $Tile) / 2
    $bounds = [Windows.Rect]::new($inset, $inset, $Tile, $Tile)
    $shape = [Windows.Media.RectangleGeometry]::new($bounds, $radius, $radius)
    $dc.PushClip($shape)
    $dc.DrawRoundedRectangle($tileBrush, $null, $bounds, $radius, $radius)
    $art = $Tile * $ArtworkScale
    $offset = ($Canvas - $art) / 2
    $dc.DrawImage($logo, [Windows.Rect]::new($offset, $offset, $art, $art))
    $dc.Pop()
    $dc.Close()

    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($Canvas, $Canvas, 96, 96, [Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.MemoryStream]::new()
    $encoder.Save($stream)
    return ,$stream.ToArray()
}

$frames = foreach ($size in $Sizes) {
    [pscustomobject]@{ Size = $size; Png = (New-ClubTilePng $size $size) }
}

if ($MacIconPng) {
    $macPath = [IO.Path]::GetFullPath($MacIconPng)
    [IO.File]::WriteAllBytes($macPath, (New-ClubTilePng 1024 824))
    Write-Host ("Wrote {0} (1024 px macOS icon master; sha256 {1})" -f $macPath, (Get-FileHash -LiteralPath $macPath -Algorithm SHA256).Hash.ToLowerInvariant())
}

# ICONDIR + ICONDIRENTRY[] followed by the PNG payloads (Vista+ format).
$out = [IO.MemoryStream]::new()
$writer = [IO.BinaryWriter]::new($out)
$writer.Write([uint16]0)
$writer.Write([uint16]1)
$writer.Write([uint16]$frames.Count)
$dataOffset = 6 + 16 * $frames.Count
foreach ($frame in $frames) {
    $edge = if ($frame.Size -ge 256) { 0 } else { $frame.Size }
    $writer.Write([byte]$edge)
    $writer.Write([byte]$edge)
    $writer.Write([byte]0)      # palette colours
    $writer.Write([byte]0)      # reserved
    $writer.Write([uint16]1)    # colour planes
    $writer.Write([uint16]32)   # bits per pixel
    $writer.Write([uint32]$frame.Png.Length)
    $writer.Write([uint32]$dataOffset)
    $dataOffset += $frame.Png.Length
}
foreach ($frame in $frames) { $writer.Write($frame.Png) }
$writer.Flush()
[IO.File]::WriteAllBytes($Output, $out.ToArray())

$hash = (Get-FileHash -LiteralPath $Output -Algorithm SHA256).Hash.ToLowerInvariant()
Write-Host ("Wrote {0} ({1} frames: {2}; {3} bytes; sha256 {4})" -f $Output, $frames.Count, ($Sizes -join '/'), $out.Length, $hash)

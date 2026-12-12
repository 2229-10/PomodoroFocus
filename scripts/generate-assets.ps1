# 生成应用图标 app.ico 与三个提示音 wav
Add-Type -AssemblyName System.Drawing
$assets = Join-Path $PSScriptRoot "..\src\PomodoroFocus\Assets"
$sounds = Join-Path $assets "Sounds"
New-Item -ItemType Directory -Force -Path $sounds | Out-Null
$assets = (Resolve-Path $assets).Path
$sounds = (Resolve-Path $sounds).Path

function New-TomatoPng([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    $unit = $size / 32.0
    $bodyRect = New-Object System.Drawing.RectangleF -ArgumentList (2*$unit), (7*$unit), (28*$unit), (23*$unit)
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush -ArgumentList $bodyRect,
        ([System.Drawing.Color]::FromArgb(255, 239, 83, 80)),
        ([System.Drawing.Color]::FromArgb(255, 198, 40, 40)), 90
    $g.FillEllipse($brush, $bodyRect)
    $brush.Dispose()

    $hb = New-Object System.Drawing.SolidBrush -ArgumentList ([System.Drawing.Color]::FromArgb(70, 255, 255, 255))
    $g.FillEllipse($hb, (6*$unit), (10*$unit), (8*$unit), (5*$unit))
    $hb.Dispose()

    $gb = New-Object System.Drawing.SolidBrush -ArgumentList ([System.Drawing.Color]::FromArgb(255, 67, 160, 71))
    $g.FillEllipse($gb, (7*$unit), (3*$unit), (9*$unit), (5*$unit))
    $g.FillEllipse($gb, (16*$unit), (3*$unit), (9*$unit), (5*$unit))
    $gb.Dispose()

    $stem = New-Object System.Drawing.SolidBrush -ArgumentList ([System.Drawing.Color]::FromArgb(255, 46, 125, 50))
    $g.FillRectangle($stem, (15*$unit), (2*$unit), (2*$unit), (5*$unit))
    $stem.Dispose()

    $penW = [Math]::Max(1, [int]($unit * 1.6))
    $pen = New-Object System.Drawing.Pen -ArgumentList ([System.Drawing.Color]::White), $penW
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $cx = 16*$unit; $cy = 19*$unit
    $g.DrawLine($pen, $cx, $cy, $cx, $cy - 6*$unit)
    $g.DrawLine($pen, $cx, $cy, $cx + 4.5*$unit, $cy + 2.5*$unit)
    $pen.Dispose()
    $g.Dispose()

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Output -NoEnumerate $ms.ToArray()
}

# 构造含 32 与 256 两个 PNG 条目的 ICO（Vista+ 支持 PNG 压缩条目）
$png32 = New-TomatoPng 32
$png256 = New-TomatoPng 256
$icoPath = Join-Path $assets "app.ico"
$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]2)
$offset = 6 + 16*2
foreach ($entry in @(@{ Size = 32; Data = $png32 }, @{ Size = 256; Data = $png256 })) {
    $s = $entry.Size
    $bw.Write([byte]($(if ($s -ge 256) { 0 } else { $s })))
    $bw.Write([byte]($(if ($s -ge 256) { 0 } else { $s })))
    $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]$entry.Data.Length)
    $bw.Write([uint32]$offset)
    $offset += $entry.Data.Length
}
$bw.Write($png32); $bw.Write($png256)
$bw.Close(); $fs.Close()
Write-Host "ICO written: $icoPath ($((Get-Item $icoPath).Length) bytes)"

# —— WAV 提示音：44.1kHz 16bit 单声道 PCM ——
$sampleRate = 44100
function New-Wav([string]$path, [double[]]$freqs, [double]$noteLen, [double]$gap, [switch]$squareish) {
    $samplesPerNote = [int]($sampleRate * $noteLen)
    $gapSamples = [int]($sampleRate * $gap)
    $total = ($samplesPerNote + $gapSamples) * $freqs.Length - $gapSamples
    $buf = New-Object short[] $total
    $pos = 0
    foreach ($f in $freqs) {
        for ($i = 0; $i -lt $samplesPerNote; $i++) {
            $t = $i / $sampleRate
            if ($squareish) {
                $phase = ($f * $t) % 1.0
                $wave = $(if ($phase -lt 0.5) { 0.8 } else { -0.8 })
                $wave += 0.25 * [Math]::Sin(2*[Math]::PI*$f*2*$t)
            } else {
                $wave = [Math]::Sin(2*[Math]::PI*$f*$t)
                $wave += 0.35 * [Math]::Sin(2*[Math]::PI*$f*2*$t)
                $wave += 0.15 * [Math]::Sin(2*[Math]::PI*$f*3*$t)
            }
            $env = [Math]::Min(1.0, $i / 200.0) * [Math]::Exp(-3.0 * ($i / $samplesPerNote))
            $buf[$pos + $i] = [short]([Math]::Max(-1, [Math]::Min(1, $wave * $env)) * 32767 * 0.7)
        }
        $pos += $samplesPerNote + $gapSamples
    }
    $byteLen = $buf.Length * 2
    $fs = [System.IO.File]::Create($path)
    $bw = New-Object System.IO.BinaryWriter $fs
    $bw.Write([char[]]@('R','I','F','F')); $bw.Write([uint32](36 + $byteLen))
    $bw.Write([char[]]@('W','A','V','E')); $bw.Write([char[]]@('f','m','t',' '))
    $bw.Write([uint32]16); $bw.Write([uint16]1); $bw.Write([uint16]1)
    $bw.Write([uint32]$sampleRate); $bw.Write([uint32]($sampleRate*2))
    $bw.Write([uint16]2); $bw.Write([uint16]16)
    $bw.Write([char[]]@('d','a','t','a')); $bw.Write([uint32]$byteLen)
    foreach ($s in $buf) { $bw.Write($s) }
    $bw.Close(); $fs.Close()
    Write-Host "WAV written: $path"
}

New-Wav (Join-Path $sounds "chime.wav")   @(659.25, 783.99, 1046.50) 0.28 0.06
New-Wav (Join-Path $sounds "bell.wav")    @(783.99, 783.99) 0.22 0.10
New-Wav (Join-Path $sounds "digital.wav") @(880.0, 1174.66) 0.16 0.07 -squareish
Write-Host "All assets generated."

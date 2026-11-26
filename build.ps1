$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpf = Join-Path $fw "WPF"
$csc = Join-Path $fw "csc.exe"

if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc"
}

$sr = (Get-ChildItem "C:\Windows\Microsoft.NET\assembly\GAC_MSIL\System.Runtime" -Recurse -Filter "*.dll" | Select-Object -First 1).FullName
$sriw = (Get-ChildItem "C:\Windows\Microsoft.NET\assembly\GAC_MSIL\System.Runtime.InteropServices.WindowsRuntime" -Recurse -Filter "*.dll" | Select-Object -First 1).FullName

Add-Type -AssemblyName System.Drawing
$assetsDir = Join-Path $root "assets"
if (-not (Test-Path $assetsDir)) { New-Item -ItemType Directory -Path $assetsDir | Out-Null }
$icoPath = Join-Path $assetsDir "BudBuddy.ico"

$bmp = New-Object System.Drawing.Bitmap 64, 64
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::Transparent)

$gp = New-Object System.Drawing.Drawing2D.GraphicsPath
$r = 14
$gp.AddArc(2, 2, $r*2, $r*2, 180, 90)
$gp.AddArc(62 - $r*2, 2, $r*2, $r*2, 270, 90)
$gp.AddArc(62 - $r*2, 62 - $r*2, $r*2, $r*2, 0, 90)
$gp.AddArc(2, 62 - $r*2, $r*2, $r*2, 90, 90)
$gp.CloseFigure()
$bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    (New-Object System.Drawing.Point 0, 0),
    (New-Object System.Drawing.Point 64, 64),
    ([System.Drawing.Color]::FromArgb(255, 28, 34, 46)),
    ([System.Drawing.Color]::FromArgb(255, 14, 17, 24))
)
$g.FillPath($bgBrush, $gp)
$borderPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(90, 255, 255, 255)), 1.5
$g.DrawPath($borderPen, $gp)

$whiteBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 248, 250, 255))
$stemPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 232, 238, 248)), 5.0
$stemPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$stemPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round

$g.FillEllipse($whiteBrush, 14, 16, 14, 13)
$g.DrawLine($stemPen, 23, 25, 23, 46)
$g.FillEllipse($whiteBrush, 36, 16, 14, 13)
$g.DrawLine($stemPen, 41, 25, 41, 46)

$greenBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 48, 209, 88))
$g.FillEllipse($greenBrush, 29, 48, 6, 6)

$g.Dispose()
$pngMs = New-Object System.IO.MemoryStream
$bmp.Save($pngMs, [System.Drawing.Imaging.ImageFormat]::Png)
$pngBytes = $pngMs.ToArray()
$pngMs.Dispose()
$bmp.Dispose()

$icoFs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($icoFs)
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]1)
$bw.Write([byte]64)
$bw.Write([byte]64)
$bw.Write([byte]0)
$bw.Write([byte]0)
$bw.Write([uint16]1)
$bw.Write([uint16]32)
$bw.Write([uint32]$pngBytes.Length)
$bw.Write([uint32]22)
$bw.Write($pngBytes)
$bw.Close()
$icoFs.Close()

$commonRefs = @(
    "/r:$sr",
    "/r:$sriw",
    "/r:$fw\System.dll",
    "/r:$fw\System.Core.dll",
    "/r:$fw\System.Drawing.dll",
    "/r:$fw\System.Windows.Forms.dll",
    "/r:$fw\System.Runtime.Serialization.dll",
    "/r:$fw\System.Xml.dll",
    "/r:$fw\System.Xaml.dll",
    "/r:$wpf\WindowsBase.dll",
    "/r:$wpf\PresentationCore.dll",
    "/r:$wpf\PresentationFramework.dll",
    "/r:C:\Windows\System32\WinMetadata\Windows.Devices.winmd",
    "/r:C:\Windows\System32\WinMetadata\Windows.Foundation.winmd",
    "/r:C:\Windows\System32\WinMetadata\Windows.Media.winmd",
    "/r:C:\Windows\System32\WinMetadata\Windows.Storage.winmd"
)

$appSources = @(
    (Join-Path $root "src\Models\AirPodsModels.cs"),
    (Join-Path $root "src\Services\BleAirPodsWatcher.cs"),
    (Join-Path $root "src\Services\AudioController.cs"),
    (Join-Path $root "src\Services\MediaController.cs"),
    (Join-Path $root "src\Services\StartupManager.cs"),
    (Join-Path $root "src\UI\AirPodsArtwork.cs"),
    (Join-Path $root "src\UI\ControlWindow.cs"),
    (Join-Path $root "src\Program.cs")
)

$outExe = Join-Path $root "BudBuddy.exe"
Write-Host "Building $outExe ..."
& $csc /nologo /target:winexe /platform:x64 /optimize+ "/win32icon:$icoPath" "/out:$outExe" @commonRefs @appSources
if ($LASTEXITCODE -ne 0) { throw "Compilation of BudBuddy.exe failed!" }

$testExe = Join-Path $root "tests\BudBuddyTests.exe"
$testSources = @(
    (Join-Path $root "src\Models\AirPodsModels.cs"),
    (Join-Path $root "src\Services\BleAirPodsWatcher.cs"),
    (Join-Path $root "src\Services\AudioController.cs"),
    (Join-Path $root "src\Services\MediaController.cs"),
    (Join-Path $root "tests\BudBuddyTests.cs")
)
Write-Host "Building & running $testExe ..."
& $csc /nologo /target:exe /platform:x64 "/out:$testExe" @commonRefs @testSources
if ($LASTEXITCODE -ne 0) { throw "Compilation of BudBuddyTests.exe failed!" }

& $testExe
if ($LASTEXITCODE -ne 0) { throw "Tests failed!" }

Write-Host "Build and tests succeeded!" -ForegroundColor Green

Add-Type -AssemblyName System.Drawing

$folder = "C:\Images"
$x = 100
$y = 50
$width = 300
$height = 200

Get-ChildItem $folder -Filter "*.png" | ForEach-Object {
    $src = [System.Drawing.Bitmap]::FromFile($_.FullName)

    try {
        $rect = New-Object System.Drawing.Rectangle($x, $y, $width, $height)
        $dst = $src.Clone($rect, $src.PixelFormat)

        try {
            $output = Join-Path $folder ("cut_" + $_.Name)
            $dst.Save($output, [System.Drawing.Imaging.ImageFormat]::Png)
        }
        finally {
            $dst.Dispose()
        }
    }
    finally {
        $src.Dispose()
    }
}
param(
    [string]$Exe = "src\UnattendGeneratorRu.App\bin\Debug\net10.0-windows\UnattendGeneratorRu.exe",
    [string]$OutDir = "C:\Users\strizhov\AppData\Local\Temp\opencode\ugru-pages"
)

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class PageShot {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
}
"@

if (-not (Test-Path $OutDir)) { New-Item -ItemType Directory -Path $OutDir -Force | Out-Null }

$process = Start-Process -FilePath $Exe -PassThru
Start-Sleep -Seconds 4
$process.Refresh()
[PageShot]::ShowWindow($process.MainWindowHandle, 9) | Out-Null

$root = [System.Windows.Automation.AutomationElement]::FromHandle($process.MainWindowHandle)
$listCondition = New-Object System.Windows.Automation.PropertyCondition(
    [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
    [System.Windows.Automation.ControlType]::List)
$list = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $listCondition)
if ($null -eq $list) {
    Write-Host "List not found"
    Stop-Process -Id $process.Id -Force
    exit 1
}

$items = $list.FindAll([System.Windows.Automation.TreeScope]::Children,
    [System.Windows.Automation.Condition]::TrueCondition)

for ($i = 0; $i -lt $items.Count; $i++) {
    $pattern = $items[$i].GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern)
    $pattern.Select()
    Start-Sleep -Milliseconds 700

    $rect = New-Object PageShot+RECT
    [PageShot]::GetWindowRect($process.MainWindowHandle, [ref]$rect) | Out-Null
    $width = $rect.Right - $rect.Left
    $height = $rect.Bottom - $rect.Top
    $bitmap = New-Object System.Drawing.Bitmap($width, $height)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $hdc = $graphics.GetHdc()
    [PageShot]::PrintWindow($process.MainWindowHandle, $hdc, 2) | Out-Null
    $graphics.ReleaseHdc($hdc)
    $graphics.Dispose()
    $path = Join-Path $OutDir ("page{0:D2}.png" -f $i)
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
    Write-Host "$i $($items[$i].Current.Name) -> $path"
}

Stop-Process -Id $process.Id -Force

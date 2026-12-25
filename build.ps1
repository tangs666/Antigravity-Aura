$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$Src = Join-Path $Root "src"
$OutExe = Join-Path $Root "AntigravityAura.exe"

$Csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$Fx = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$Wpf = Join-Path $Fx "WPF"

if (-not (Test-Path $Csc)) {
    throw "未找到 Windows .NET 编译器: $Csc"
}

$Sources = @(
    (Join-Path $Src "Win32Interop.cs"),
    (Join-Path $Src "Config.cs"),
    (Join-Path $Src "ShortcutHelper.cs"),
    (Join-Path $Src "UninstallHelper.cs"),
    (Join-Path $Src "PiggyPetWindow.cs"),
    (Join-Path $Src "VisualThemes.cs"),
    (Join-Path $Src "OverlayWindow.cs"),
    (Join-Path $Src "ControlPanel.cs"),
    (Join-Path $Src "Program.cs")
)

$Args = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/utf8output",
    "/out:$OutExe",
    "/r:$Wpf\PresentationFramework.dll",
    "/r:$Wpf\PresentationCore.dll",
    "/r:$Wpf\WindowsBase.dll",
    "/r:$Fx\System.Xaml.dll",
    "/r:$Fx\System.Windows.Forms.dll",
    "/r:$Fx\System.Drawing.dll",
    "/r:$Fx\System.Runtime.Serialization.dll"
) + $Sources

Write-Host "正在编译 AntigravityAura.exe ..."
& $Csc @Args
if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码: $LASTEXITCODE"
}

Write-Host "编译成功: $OutExe"

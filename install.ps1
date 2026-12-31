# Dựng từ mã nguồn rồi cài Cococream Dock cho người dùng hiện tại (không cần quyền admin).
#   powershell -ExecutionPolicy Bypass -File install.ps1             cài hoặc cập nhật
#   powershell -ExecutionPolicy Bypass -File install.ps1 -Uninstall  gỡ
param([switch]$Uninstall)
$ErrorActionPreference = 'Stop'

$dest = Join-Path $env:LOCALAPPDATA 'Programs\CococreamDock'
$exe = Join-Path $dest 'CococreamDock.exe'
$lnk = Join-Path ([Environment]::GetFolderPath('Programs')) 'Cococream Dock.lnk'

# Tắt bản đang chạy rồi trả taskbar về như cũ (app lưu trạng thái taskbar trong cấu hình).
$running = Get-Process CococreamDock -ErrorAction SilentlyContinue
if ($running) {
    $running | Stop-Process -Force
    $running | Wait-Process -Timeout 10 -ErrorAction SilentlyContinue
    if (Test-Path $exe) { Start-Process $exe -ArgumentList '--restore-taskbar' -Wait }
}

if ($Uninstall) {
    Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name CococreamDock -ErrorAction SilentlyContinue
    Remove-Item $lnk -ErrorAction SilentlyContinue
    Remove-Item $dest -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host 'Đã gỡ Cococream Dock. Cấu hình vẫn nằm ở %APPDATA%\CococreamDock, xoá tay nếu muốn.'
    return
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue) -or -not (dotnet --list-sdks | Select-String '^10\.')) {
    Write-Host 'Cần .NET 10 SDK. Cài bằng lệnh sau rồi mở lại PowerShell:' -ForegroundColor Yellow
    Write-Host '  winget install Microsoft.DotNet.SDK.10'
    exit 1
}

$rid = if ($env:PROCESSOR_ARCHITECTURE -eq 'ARM64') { 'win-arm64' } else { 'win-x64' }
Write-Host "Đang dựng Cococream Dock ($rid)..."
dotnet publish (Join-Path $PSScriptRoot 'src\CococreamDock') -c Release -r $rid --self-contained false -o $dest --nologo
if ($LASTEXITCODE -ne 0) { throw 'Dựng thất bại, xem lỗi phía trên.' }

$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($lnk)
$shortcut.TargetPath = $exe
$shortcut.WorkingDirectory = $dest
$shortcut.Save()

Start-Process $exe
Write-Host "Đã cài vào $dest và thêm vào Start menu." -ForegroundColor Green

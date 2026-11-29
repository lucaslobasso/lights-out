<#
.SYNOPSIS
  Removes the Lights Out native-messaging host registration and files. Safe to run repeatedly.
#>
$ErrorActionPreference = 'Stop'
$HostName = 'dev.lobasso.lights_out'
$Dest = Join-Path $env:LOCALAPPDATA 'LightsOut'

Get-Process -Name 'LightsOut.Host' -ErrorAction SilentlyContinue | ForEach-Object {
    Write-Host "Stopping running host (pid $($_.Id))"
    $_ | Stop-Process -Force -ErrorAction SilentlyContinue
    $null = $_.WaitForExit(3000)
}

$keys = @(
    "HKCU:\Software\Mozilla\NativeMessagingHosts\$HostName",
    "HKCU:\Software\Google\Chrome\NativeMessagingHosts\$HostName",
    "HKCU:\Software\Microsoft\Edge\NativeMessagingHosts\$HostName",
    "HKCU:\Software\BraveSoftware\Brave-Browser\NativeMessagingHosts\$HostName"
)
foreach ($k in $keys) {
    if (Test-Path -LiteralPath $k) {
        Remove-Item -LiteralPath $k -Recurse -Force
        Write-Host "Removed $k"
    }
}

if (Test-Path -LiteralPath $Dest) {
    try { Remove-Item -LiteralPath $Dest -Recurse -Force; Write-Host "Removed $Dest" }
    catch { Write-Warning "Could not remove $Dest (in use?). Close the browser(s) and re-run. $($_.Exception.Message)" }
}
Write-Host 'Lights Out host uninstalled.' -ForegroundColor Green

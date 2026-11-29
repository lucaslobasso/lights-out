<#
.SYNOPSIS
  Installs the Lights Out native-messaging host for the current user (no admin needed).
.PARAMETER Exe
  Optional prebuilt LightsOut.Host.exe (e.g. from a GitHub release). If omitted, the host is built
  from source with `dotnet publish`.
#>
param([string]$Exe)

$ErrorActionPreference = 'Stop'
$HostName = 'dev.lobasso.lights_out'
$FirefoxId = 'lights-out@lobasso.dev'
$ChromeOrigin = 'chrome-extension://oimbenacmblmkphnkoobmmjnloeafhpg/'
$Dest = Join-Path $env:LOCALAPPDATA 'LightsOut'
$DestExe = Join-Path $Dest 'LightsOut.Host.exe'
$tmp = $null

try {
    if ($Exe) {
        if (-not (Test-Path -LiteralPath $Exe)) { throw "Exe not found: $Exe" }
        $src = (Resolve-Path -LiteralPath $Exe).Path
    }
    else {
        $proj = Join-Path $PSScriptRoot 'host\LightsOut.Host.csproj'
        if (-not (Test-Path -LiteralPath $proj)) { throw "Project not found: $proj (pass -Exe to use a prebuilt host)" }
        if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'dotnet SDK not found; install it or pass -Exe' }
        $tmp = Join-Path ([IO.Path]::GetTempPath()) ('lightsout-' + [guid]::NewGuid().ToString('N'))
        Write-Host "Building host (dotnet publish) ..."
        & dotnet publish $proj -c Release -r win-x64 -o $tmp --nologo -v quiet
        if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($LASTEXITCODE)" }
        $src = Join-Path $tmp 'LightsOut.Host.exe'
    }

    # A running host (browser has the port open) locks the file; stop it first.
    Get-Process -Name 'LightsOut.Host' -ErrorAction SilentlyContinue | ForEach-Object {
        Write-Host "Stopping running host (pid $($_.Id))"
        $_ | Stop-Process -Force -ErrorAction SilentlyContinue
        $null = $_.WaitForExit(3000)
    }

    New-Item -ItemType Directory -Force -Path $Dest | Out-Null
    try { Copy-Item -LiteralPath $src -Destination $DestExe -Force }
    catch { throw "Could not overwrite $DestExe (still in use?). Close the browser(s) and re-run. $($_.Exception.Message)" }

    function New-Manifest($extra) {
        $m = [ordered]@{ name = $HostName; description = 'Lights Out helper'; path = $DestExe; type = 'stdio' }
        foreach ($k in $extra.Keys) { $m[$k] = $extra[$k] }
        $m
    }
    $ff = New-Manifest ([ordered]@{ allowed_extensions = @($FirefoxId) })
    $cr = New-Manifest ([ordered]@{ allowed_origins = @($ChromeOrigin) })
    $ffPath = Join-Path $Dest "$HostName.firefox.json"
    $crPath = Join-Path $Dest "$HostName.chrome.json"
    $utf8 = New-Object System.Text.UTF8Encoding($false)
    [IO.File]::WriteAllText($ffPath, ($ff | ConvertTo-Json -Depth 4), $utf8)
    [IO.File]::WriteAllText($crPath, ($cr | ConvertTo-Json -Depth 4), $utf8)

    $keys = @(
        @("HKCU:\Software\Mozilla\NativeMessagingHosts\$HostName", $ffPath, 'Firefox / Zen / LibreWolf / Floorp'),
        @("HKCU:\Software\Google\Chrome\NativeMessagingHosts\$HostName", $crPath, 'Chrome'),
        @("HKCU:\Software\Microsoft\Edge\NativeMessagingHosts\$HostName", $crPath, 'Edge'),
        @("HKCU:\Software\BraveSoftware\Brave-Browser\NativeMessagingHosts\$HostName", $crPath, 'Brave')
    )
    foreach ($k in $keys) {
        New-Item -Path $k[0] -Force | Out-Null
        Set-ItemProperty -Path $k[0] -Name '(default)' -Value $k[1]
    }

    Write-Host ''
    Write-Host 'Lights Out host installed.' -ForegroundColor Green
    Write-Host "  Host exe : $DestExe ($([math]::Round((Get-Item $DestExe).Length / 1KB)) KB)"
    Write-Host "  Manifests: $ffPath"
    Write-Host "             $crPath"
    Write-Host '  Registered for:'
    foreach ($k in $keys) { Write-Host ("    {0,-36} {1}" -f $k[2], $k[0]) }
    Write-Host 'Restart the browser so it picks up the new host.'
}
finally {
    if ($tmp -and (Test-Path -LiteralPath $tmp)) { Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue }
}

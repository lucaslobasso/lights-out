<#
.SYNOPSIS
  Test harness for the Lights Out native-messaging host.
.EXAMPLE
  .\harness.ps1 -Exe ..\publish\LightsOut.Host.exe -Commands status,on,status,off -DelayMs 1500
  Sends each command framed (4-byte LE length + UTF-8 JSON), prints the reply, then closes stdin and
  reports how long the host takes to exit. Use -NoOff to skip the final safety "off" (to test EOF cleanup).
  Raw JSON entries (starting with '{') are sent as-is, e.g. -Commands '{"cmd":"bogus"}','not json'.
#>
param(
    [Parameter(Mandatory)][string]$Exe,
    [string[]]$Commands = @('status', 'on', 'status', 'off'),
    [int]$DelayMs = 1000,
    [switch]$NoOff
)

$psi = [System.Diagnostics.ProcessStartInfo]::new((Resolve-Path $Exe).Path)
$psi.RedirectStandardInput = $true
$psi.RedirectStandardOutput = $true
$psi.UseShellExecute = $false
$p = [System.Diagnostics.Process]::Start($psi)
$in = $p.StandardInput.BaseStream
$out = $p.StandardOutput.BaseStream

function Read-Exact([System.IO.Stream]$s, [int]$n) {
    $buf = New-Object byte[] $n
    $got = 0
    while ($got -lt $n) {
        $r = $s.Read($buf, $got, $n - $got)
        if ($r -le 0) { return $null }
        $got += $r
    }
    , $buf
}

function Send([string]$json) {
    $body = [System.Text.Encoding]::UTF8.GetBytes($json)
    $in.Write([BitConverter]::GetBytes([uint32]$body.Length), 0, 4)
    $in.Write($body, 0, $body.Length)
    $in.Flush()
    $hdr = Read-Exact $out 4
    if ($null -eq $hdr) { return '<eof>' }
    $len = [BitConverter]::ToUInt32($hdr, 0)
    [System.Text.Encoding]::UTF8.GetString((Read-Exact $out $len))
}

try {
    foreach ($c in $Commands) {
        $json = if ($c.TrimStart().StartsWith('{') -or $c -notmatch '^[a-z]+$') { $c } else { '{"cmd":"' + $c + '"}' }
        $reply = Send $json
        "{0,-18} -> {1}" -f $json, $reply
        Start-Sleep -Milliseconds $DelayMs
    }
    if (-not $NoOff -and $Commands[-1] -ne 'off') {
        "{0,-18} -> {1}" -f '(safety off)', (Send '{"cmd":"off"}')
    }
}
finally {
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $in.Close()
    if ($p.WaitForExit(5000)) {
        "stdin closed; host exited in {0} ms, exit code {1}" -f $sw.ElapsedMilliseconds, $p.ExitCode
    }
    else {
        'host did NOT exit within 5 s after stdin closed; killing'
        $p.Kill()
    }
}

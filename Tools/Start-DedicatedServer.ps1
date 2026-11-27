[CmdletBinding()]
param(
    [ValidateRange(1, 65535)]
    [int] $Port = 7777,

    [string] $BindAddress = '127.0.0.1',

    [ValidateRange(0, 2147483647)]
    [int] $TestWeaponId = 0,

    [switch] $TraceAttacks
)

$server = Join-Path $PSScriptRoot '..\Builds\DedicatedServer\MulRPGDemoServer.exe'
if (-not (Test-Path -LiteralPath $server -PathType Leaf)) {
    throw 'Build the Windows headless server from the Unity Tools menu first.'
}

$server = (Resolve-Path -LiteralPath $server).Path
$directory = Split-Path -Parent $server
$address = $null
if (-not [System.Net.IPAddress]::TryParse($BindAddress, [ref] $address) -or
    $address.AddressFamily -ne [System.Net.Sockets.AddressFamily]::InterNetwork) {
    throw 'BindAddress must be an IPv4 address.'
}

$log = Join-Path $directory ("Server-{0}-{1}.log" -f $Port, (Get-Date -Format 'yyyyMMdd-HHmmssfff'))
$logArgument = '"' + $log + '"'
$arguments = @('-batchmode', '-nographics', '-server', '-bind', $address.ToString(),
    '-port', $Port.ToString(), '-logFile', $logArgument)
if ($TestWeaponId -gt 0) {
    $arguments += @('-test-weapon-id', $TestWeaponId.ToString())
}
if ($TraceAttacks) {
    $arguments += '-trace-attacks'
}

$process = Start-Process -FilePath $server -WorkingDirectory $directory -ArgumentList $arguments -WindowStyle Hidden -PassThru -ErrorAction Stop
$deadline = [datetime]::UtcNow.AddSeconds(15)
do {
    $process.Refresh()
    if ($process.HasExited) {
        throw "Server exited with code $($process.ExitCode). Log: $log"
    }
    if ((Test-Path -LiteralPath $log) -and
        (Select-String -LiteralPath $log -SimpleMatch '[DedicatedServer] Listening on' -Quiet)) {
        [pscustomobject] @{
            PID = $process.Id
            Address = $address.ToString()
            Port = $Port
            Log = $log
        }
        return
    }
    Start-Sleep -Milliseconds 200
} while ([datetime]::UtcNow -lt $deadline)

throw "Server PID $($process.Id) did not report readiness in 15 seconds. Log: $log"

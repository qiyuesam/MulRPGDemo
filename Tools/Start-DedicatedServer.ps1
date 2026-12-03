[CmdletBinding()]
param(
    [ValidateRange(1, 65535)]
    [int] $Port = 7777,

    [string] $BindAddress = '127.0.0.1',

    [ValidateRange(0, 2147483647)]
    [int] $TestWeaponId = 0,

    [switch] $TraceAttacks
)

$address = $null
if (-not [System.Net.IPAddress]::TryParse($BindAddress, [ref] $address) -or
    $address.AddressFamily -ne [System.Net.Sockets.AddressFamily]::InterNetwork) {
    throw 'BindAddress must be an IPv4 address.'
}

if ($TestWeaponId -ne 0 -and $TestWeaponId -ne 14) {
    throw 'The Java room currently equips the greatsword (14).'
}
if ($TraceAttacks) {
    Write-Host 'Enter "trace on" after the Java server starts.'
}

$launcher = Join-Path $PSScriptRoot '..\Start-JavaServer.bat'
& $launcher $address.ToString() $Port
exit $LASTEXITCODE

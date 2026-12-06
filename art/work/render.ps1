param(
    [Parameter(Mandatory = $true)][string]$Html,
    [Parameter(Mandatory = $true)][string]$Png,
    [Parameter(Mandatory = $true)][int]$Width,
    [Parameter(Mandatory = $true)][int]$Height
)

$ErrorActionPreference = 'Stop'
$edge = 'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
$profileDir = Join-Path $PSScriptRoot 'edge-profile'
$url = 'file:///' + ((Resolve-Path $Html).Path -replace '\\', '/')
if (Test-Path $Png) { Remove-Item $Png -Force }

function Stop-OwnEdge {
    # Only the headless instances that use this folder's isolated profile; never any other Edge.
    Get-CimInstance Win32_Process -Filter "Name='msedge.exe'" |
        Where-Object { $_.CommandLine -like "*$profileDir*" } |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force -Confirm:$false -ErrorAction SilentlyContinue }
}

# The page is a local file; these keep the fresh profile from phoning home (updates, sync, metrics, pings, safe-browsing),
# and the dead proxy makes any request that slips through fail instead of leaving the machine.
$offlineFlags = @(
    '--disable-background-networking', '--disable-component-update', '--disable-sync',
    '--disable-default-apps', '--disable-extensions', '--disable-domain-reliability',
    '--disable-client-side-phishing-detection', '--disable-breakpad', '--metrics-recording-only',
    '--no-first-run', '--no-default-browser-check', '--no-pings',
    '--disable-features=OptimizationHints,MediaRouter,Translate,AutofillServerCommunication,CertificateTransparencyComponentUpdater',
    '--proxy-server=127.0.0.1:9', '--proxy-bypass-list=<-loopback>')

$p = Start-Process -FilePath $edge -PassThru -ArgumentList (@(
    '--headless=new', '--disable-gpu', '--hide-scrollbars',
    '--force-device-scale-factor=1', '--default-background-color=00000000',
    "--user-data-dir=$profileDir") + $offlineFlags + @(
    "--window-size=$Width,$Height", "--screenshot=$Png",
    $url))
if (-not $p.WaitForExit(60000)) {
    if (-not (Test-Path $Png)) {
        Stop-OwnEdge
        throw "Edge did not exit within 60 s and wrote no screenshot for $Html"
    }
    Write-Warning "Edge main process lingered after writing the screenshot; stopping the isolated-profile instance."
    Stop-OwnEdge
}
if (-not (Test-Path $Png)) { throw "Edge produced no screenshot for $Html" }
magick identify -format "%f %wx%h %[channels]`n" $Png

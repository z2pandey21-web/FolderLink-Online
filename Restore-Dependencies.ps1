param([switch]$SkipTunnel)
$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$cache = Join-Path $PSScriptRoot 'work/dependencies'
New-Item -ItemType Directory -Path $cache -Force | Out-Null

function Get-VerifiedFile([string]$Url, [string]$Destination, [string]$Sha256) {
    if (Test-Path -LiteralPath $Destination) {
        if ((Get-FileHash -LiteralPath $Destination -Algorithm SHA256).Hash -eq $Sha256) { return }
    }
    $partial = $Destination + '.partial'
    Invoke-WebRequest -UseBasicParsing -Uri $Url -OutFile $partial
    if ((Get-FileHash -LiteralPath $partial -Algorithm SHA256).Hash -ne $Sha256) {
        throw ('Integrity verification failed: ' + $Url)
    }
    Move-Item -LiteralPath $partial -Destination $Destination -Force
}

$package = Join-Path $cache 'qrcoder-1.4.3.zip'
Get-VerifiedFile 'https://api.nuget.org/v3-flatcontainer/qrcoder/1.4.3/qrcoder.1.4.3.nupkg' $package '8ade16246255ae99986fc60b9532de52b4db196f00166dab5ec916ecdbc2b4c2'
$expanded = Join-Path $cache 'qrcoder-1.4.3'
Expand-Archive -LiteralPath $package -DestinationPath $expanded -Force
Copy-Item -LiteralPath (Join-Path $expanded 'lib/net40/QRCoder.dll') -Destination (Join-Path $PSScriptRoot 'source/QRCoder.dll') -Force

if (-not $SkipTunnel) {
    Get-VerifiedFile 'https://github.com/cloudflare/cloudflared/releases/download/2026.12.0/cloudflared-windows-amd64.exe' (Join-Path $PSScriptRoot 'tools/cloudflared.exe') 'd0e5ea55d46d0d28e5b55029f5a960b08751594634eb75e43652aeeb0082bcba'
}
Write-Host 'Pinned dependencies restored and verified.'

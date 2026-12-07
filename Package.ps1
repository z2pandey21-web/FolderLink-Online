param([switch]$SkipRestore)
$ErrorActionPreference = 'Stop'
if (-not $SkipRestore) { & (Join-Path $PSScriptRoot 'Restore-Dependencies.ps1') }
& (Join-Path $PSScriptRoot 'source/Build.ps1')
if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'tools/cloudflared.exe'))) {
    throw 'Restore the tunnel helper before packaging the online app.'
}
$dist = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$archive = Join-Path $dist 'FolderLink-Online-Windows.zip'
$stage = Join-Path $PSScriptRoot ('work/package-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage -Force | Out-Null
foreach ($item in @('FolderLink-Online.exe', 'README.md', 'ABOUT.md', 'LICENSE', 'THIRD-PARTY-NOTICES.md', 'SECURITY.md', 'Restore-Dependencies.ps1', 'Package.ps1', 'Publish-Release.ps1', 'release.json')) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $item) -Destination $stage
}
foreach ($directory in @('source','tools','docs','tests')) {
    $destination = Join-Path $stage $directory
    New-Item -ItemType Directory -Path $destination -Force | Out-Null
    Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot $directory) -File | Copy-Item -Destination $destination
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'docs/releases') -Destination (Join-Path $stage 'docs') -Recurse
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $archive -Force
$hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
($hash + '  FolderLink-Online-Windows.zip') | Set-Content -LiteralPath ($archive + '.sha256') -Encoding ascii
Write-Host ('Packaged ' + $archive)

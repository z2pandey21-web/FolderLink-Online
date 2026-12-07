# Offline regression check: a JSON-array response containing a same-tag draft
# must select the published release and append only missing assets.
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$original = @{}
foreach ($name in @('GITHUB_TOKEN','GITHUB_REPOSITORY','GITHUB_SHA')) { $original[$name] = [Environment]::GetEnvironmentVariable($name) }
$env:GITHUB_TOKEN = 'offline-test-token'
$env:GITHUB_REPOSITORY = 'test/fixture'
$env:GITHUB_SHA = '0000000000000000000000000000000000000000'
$global:FolderLinkReleaseTestState = [pscustomobject]@{ Uploads = 0 }
function Invoke-RestMethod {
    param($Uri, $Headers, $Method = 'Get', $ContentType, $Body, $InFile)
    if ($Method -eq 'Get') {
        Write-Output -NoEnumerate @(
            [pscustomobject]@{ id=2; tag_name='v0.1.0'; draft=$true; immutable=$false; assets=@(); upload_url='https://uploads.example.invalid/draft{?name}' },
            [pscustomobject]@{ id=1; tag_name='v0.1.0'; draft=$false; immutable=$false; assets=@(); upload_url='https://uploads.example.invalid/published{?name}'; html_url='https://example.invalid/release' }
        )
        return
    }
    if ($Method -eq 'Post' -and $InFile -and $Uri.StartsWith('https://uploads.example.invalid/published?name=')) {
        $global:FolderLinkReleaseTestState.Uploads++
        return [pscustomobject]@{ state='uploaded' }
    }
    throw ('Unexpected API mutation during offline test: ' + $Method + ' ' + $Uri)
}
try {
    & (Join-Path $repoRoot 'Publish-Release.ps1')
    if ($global:FolderLinkReleaseTestState.Uploads -ne 2) { throw 'Expected exactly two missing asset uploads.' }
    Write-Host 'PASS Release publisher selects the existing public release without replacing notes or tag.'
} finally {
    foreach ($name in $original.Keys) { [Environment]::SetEnvironmentVariable($name, $original[$name]) }
    Remove-Item Function:Invoke-RestMethod
    Remove-Variable FolderLinkReleaseTestState -Scope Global
}

# Run from the trusted main-branch release workflow after build and tests pass.
$ErrorActionPreference = 'Stop'
if (-not $env:GITHUB_TOKEN -or -not $env:GITHUB_REPOSITORY -or -not $env:GITHUB_SHA) {
    throw 'GitHub Actions repository, commit, and release credentials are required.'
}
$release = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'release.json') -Raw | ConvertFrom-Json
if ($release.tag -notmatch '^v[0-9]+\.[0-9]+\.[0-9]+(?:[-.][A-Za-z0-9.-]+)?$') { throw 'Invalid release tag.' }
$notesPath = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot $release.notes))
$rootPrefix = [IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\') + '\'
if (-not $notesPath.StartsWith($rootPrefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Release notes must be inside the repository.' }
$notes = [IO.File]::ReadAllText($notesPath)
$assets = @('FolderLink-Online-Windows.zip','FolderLink-Online-Windows.zip.sha256') | ForEach-Object { Join-Path $PSScriptRoot ('dist/' + $_) }
foreach ($asset in $assets) { if (-not (Test-Path -LiteralPath $asset -PathType Leaf)) { throw ('Missing release asset: ' + $asset) } }
$headers = @{
    Authorization = 'Bearer ' + $env:GITHUB_TOKEN
    Accept = 'application/vnd.github+json'
    'X-GitHub-Api-Version' = '2026-03-10'
}
$api = 'https://api.github.com/repos/' + $env:GITHUB_REPOSITORY
$existing = Invoke-RestMethod -Uri ($api + '/releases') -Headers $headers
if ($existing | Where-Object tag_name -eq $release.tag) { throw 'This release tag already exists. Published assets will not be overwritten.' }
$body = @{
    tag_name = $release.tag
    target_commitish = $env:GITHUB_SHA
    name = $release.title
    body = $notes
    draft = $true
    prerelease = $false
} | ConvertTo-Json -Depth 4
$created = Invoke-RestMethod -Method Post -Uri ($api + '/releases') -Headers $headers -ContentType 'application/json' -Body $body
$uploadBase = $created.upload_url.Split('{')[0]
foreach ($asset in $assets) {
    $name = [IO.Path]::GetFileName($asset)
    $uploadUrl = $uploadBase + '?name=' + [Uri]::EscapeDataString($name)
    $type = if ($name.EndsWith('.zip')) { 'application/zip' } else { 'text/plain' }
    $uploaded = Invoke-RestMethod -Method Post -Uri $uploadUrl -Headers $headers -ContentType $type -InFile $asset
    if ($uploaded.state -ne 'uploaded') { throw ('Upload did not complete: ' + $name) }
}
$published = Invoke-RestMethod -Method Patch -Uri ($api + '/releases/' + $created.id) -Headers $headers -ContentType 'application/json' -Body '{"draft":false,"make_latest":"true"}'
Write-Host ('Published ' + $published.html_url)

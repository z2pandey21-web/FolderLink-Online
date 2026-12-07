$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$appDir = Split-Path $PSScriptRoot -Parent
if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'QRCoder.dll'))) { throw 'Run Restore-Dependencies.ps1 from the repository root first.' }
$argsList = @('/nologo', '/target:winexe', ('/out:' + (Join-Path $appDir 'FolderLink-Online.exe')), '/reference:System.Windows.Forms.dll', '/reference:System.Drawing.dll', '/reference:System.Web.dll', ('/reference:' + (Join-Path $PSScriptRoot 'QRCoder.dll')), ('/resource:' + (Join-Path $PSScriptRoot 'QRCoder.dll') + ',QRCoder.dll'), ('/resource:' + (Join-Path $PSScriptRoot 'Browser.css') + ',Browser.css'), (Join-Path $PSScriptRoot 'FolderLink.cs'))
$argsList += (Join-Path $PSScriptRoot 'MainForm.cs')
$argsList += (Join-Path $PSScriptRoot 'OnlineTunnel.cs')
& $compiler @argsList
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
Write-Host ('Built ' + (Join-Path $appDir 'FolderLink-Online.exe'))

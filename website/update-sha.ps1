# Computes the SHA-256 of the release build and publishes it for the website.
#  - writes website/downloads/DSHub.exe.sha256 ("<hash>  DSHub.exe"), served by nginx and read by app.js
#  - updates the static fallback hash embedded in website/index.html
# Usage (from repo root):  powershell -ExecutionPolicy Bypass -File website/update-sha.ps1 [-Exe publish/DSHub.exe]
param([string]$Exe = (Join-Path $PSScriptRoot '..\publish\DSHub.exe'))

$ErrorActionPreference = 'Stop'
$exePath = (Resolve-Path $Exe).Path
$hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $exePath).Hash.ToLowerInvariant()

$dl = Join-Path $PSScriptRoot 'downloads'
New-Item -ItemType Directory -Force -Path $dl | Out-Null
[IO.File]::WriteAllText((Join-Path $dl 'DSHub.exe.sha256'), "$hash  DSHub.exe`n", (New-Object Text.UTF8Encoding $false))

$index = Join-Path $PSScriptRoot 'index.html'
$html = [IO.File]::ReadAllText($index)
$html = [Regex]::Replace($html, '(data-sha-fallback=")[0-9a-fA-F]{64}(")', "`${1}$hash`${2}")
$html = [Regex]::Replace($html, '(id="sha-code"[^>]*>)[0-9a-fA-F]{64}(<)', "`${1}$hash`${2}")
$html = [Regex]::Replace($html, '(id="copy-sha-btn"[^>]*data-copy=")[0-9a-fA-F]{64}(")', "`${1}$hash`${2}")
[IO.File]::WriteAllText($index, $html, (New-Object Text.UTF8Encoding $false))

Write-Host "SHA-256 $hash  ->  downloads/DSHub.exe.sha256 + index.html"

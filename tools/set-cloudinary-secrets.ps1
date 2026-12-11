# Sets where the API keeps athlete photos (User Secrets id nta-crms-dev, sections Cloudinary: and Photos:).
# Only the API reads these; a club PC never does. The API secret you paste is hidden, never printed, and
# never passed on a command line. Run it with set-cloudinary-secrets.cmd (double-click).
#
#   1  Cloudinary  - paste the API secret (or the whole CLOUDINARY_URL); it is tested before it is saved
#   2  Test files  - photos are saved as files on this PC; nothing leaves the computer
#   3  Off         - no photo can be saved
#
# The test asks Cloudinary "are these keys valid?" (its ping), so nothing is uploaded.

$ErrorActionPreference = 'Stop'

$secretsDir  = Join-Path $env:APPDATA 'Microsoft\UserSecrets\nta-crms-dev'
$secretsFile = Join-Path $secretsDir 'secrets.json'

function Read-Secrets {
    if (-not (Test-Path $secretsFile)) { return [pscustomobject]@{} }
    $raw = [IO.File]::ReadAllText($secretsFile)
    if ([string]::IsNullOrWhiteSpace($raw)) { return [pscustomobject]@{} }
    return ($raw | ConvertFrom-Json)
}
function Save-Secrets($obj) {
    if (-not (Test-Path $secretsDir)) { New-Item -ItemType Directory -Path $secretsDir | Out-Null }
    [IO.File]::WriteAllText($secretsFile, ($obj | ConvertTo-Json -Depth 5), (New-Object Text.UTF8Encoding $false))
}
function Get-Plain([Security.SecureString]$s) {
    $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($s)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr) }
}
function Set-Key($obj, [string]$key, [string]$value) { $obj | Add-Member -NotePropertyName $key -NotePropertyValue $value -Force }
function Remove-Key($obj, [string]$key) { if ($obj.PSObject.Properties[$key]) { $obj.PSObject.Properties.Remove($key) } }
function Get-Value($obj, [string]$key) { if ($obj.PSObject.Properties[$key]) { return [string]$obj.$key } return '' }

# Cloudinary's Admin API ping: answers {"status":"ok"} for a valid cloud name + key + secret. Uploads nothing.
function Test-Cloudinary([string]$cloud, [string]$key, [string]$secret) {
    $pair = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("${key}:${secret}"))
    try {
        $answer = Invoke-RestMethod -Uri "https://api.cloudinary.com/v1_1/$cloud/ping" -Headers @{ Authorization = "Basic $pair" } -TimeoutSec 20
        return ($answer.status -eq 'ok')
    } catch {
        $code = $null
        if ($_.Exception.Response) { $code = [int]$_.Exception.Response.StatusCode }
        if ($code -eq 401) { Write-Host 'Cloudinary refused the key or secret (401).' -ForegroundColor Yellow }
        elseif ($code) { Write-Host "Cloudinary answered $code." -ForegroundColor Yellow }
        else { Write-Host 'Cloudinary could not be reached (check the internet connection).' -ForegroundColor Yellow }
        return $false
    }
}

function Invoke-Main {
    Write-Host ''
    Write-Host 'NTA CRMS - athlete photos' -ForegroundColor Cyan
    $secrets = Read-Secrets
    $mode = Get-Value $secrets 'Photos:Mode'
    if ($mode -eq '') { $mode = 'Cloudinary' }
    $cloud = Get-Value $secrets 'Cloudinary:CloudName'
    $key = Get-Value $secrets 'Cloudinary:ApiKey'
    $hasSecret = (Get-Value $secrets 'Cloudinary:ApiSecret') -ne ''
    $shownKey = if ($key.Length -ge 4) { '...' + $key.Substring($key.Length - 4) } else { '(not set)' }
    Write-Host "Now: $mode  |  cloud name: $(if ($cloud) { $cloud } else { '(not set)' })  |  API key: $shownKey  |  API secret: $(if ($hasSecret) { 'saved' } else { 'not saved' })"
    Write-Host ''
    Write-Host '  1  Cloudinary: paste the API secret (or the whole CLOUDINARY_URL); it is tested first'
    Write-Host '  2  Test files: photos are saved as files on this PC, nothing is uploaded'
    Write-Host '  3  Off: no photo can be saved'
    $choice = (Read-Host 'Choose 1, 2 or 3 (anything else stops)').Trim()
    if (@('1', '2', '3') -notcontains $choice) { Write-Host 'Stopped. Nothing was changed.'; return }
    if (Test-Path $secretsFile) { Copy-Item $secretsFile "$secretsFile.bak" -Force }

    if ($choice -eq '2') {
        $folder = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'NTA CRMS test photos'
        [void](New-Item -ItemType Directory -Force $folder)
        Set-Key $secrets 'Photos:Mode' 'File'
        Set-Key $secrets 'Photos:FileFolder' $folder
        Save-Secrets $secrets
        Write-Host "Saved: photos go to $folder. Restart the API (run-nta.cmd does it)." -ForegroundColor Green
        return
    }
    if ($choice -eq '3') {
        Set-Key $secrets 'Photos:Mode' 'Disabled'
        Save-Secrets $secrets
        Write-Host 'Saved: photo storage is off. Restart the API (run-nta.cmd does it).' -ForegroundColor Green
        return
    }

    Write-Host ''
    Write-Host 'In Cloudinary: Settings (gear) > API Keys, or the Dashboard''s "API environment variable".'
    $pasted = (Get-Plain (Read-Host 'Paste the API secret or the whole CLOUDINARY_URL (hidden)' -AsSecureString)).Trim()
    if ($pasted -eq '') { Write-Host 'Nothing pasted. Nothing was changed.'; return }
    $secret = $pasted
    if ($pasted -match '^cloudinary://([^:@]+):([^@]+)@(.+)$') {
        $key = $Matches[1]; $secret = $Matches[2]; $cloud = $Matches[3].Trim('/')
    }
    if ($secret -match '^<.*>$') { Write-Host 'That is the placeholder text, not the secret. Nothing was changed.' -ForegroundColor Yellow; return }
    if ($cloud -eq '') { $cloud = (Read-Host 'Cloud name').Trim() }
    if ($key -eq '') { $key = (Read-Host 'API key (the number)').Trim() }
    if ($cloud -eq '' -or $key -eq '') { Write-Host 'Cloud name and API key are needed. Nothing was changed.'; return }

    Write-Host 'Testing with Cloudinary...'
    if (-not (Test-Cloudinary $cloud $key $secret)) { Write-Host 'Not saved: fix the value and run this again.' -ForegroundColor Yellow; return }
    Set-Key $secrets 'Cloudinary:CloudName' $cloud
    Set-Key $secrets 'Cloudinary:ApiKey' $key
    Set-Key $secrets 'Cloudinary:ApiSecret' $secret
    Remove-Key $secrets 'Photos:Mode'
    Remove-Key $secrets 'Photos:FileFolder'
    Save-Secrets $secrets
    Write-Host 'Cloudinary accepted the keys, and they are saved. Restart the API (run-nta.cmd does it).' -ForegroundColor Green
}

Invoke-Main

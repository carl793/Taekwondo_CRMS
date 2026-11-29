# Sets how the API sends email (User Secrets id nta-crms-dev, section Email:). Only the API reads
# these; a club PC never does. The password you paste is hidden, never printed, and never passed
# on a command line. Run it with set-email-secrets.cmd (double-click). It sends nothing itself.
#
#   1  Test files  - every "sent" email becomes a file on this PC; nothing leaves the computer
#   2  Gmail       - real sending, but EVERY email goes to one test inbox you name
#   3  Off         - nothing can be sent
#
# Sending to real recipients is deliberately not offered here: it needs Email:AllowRealRecipients
# = true, set by hand, on the day the club agrees to it.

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
function Test-Address([string]$text) {
    if ($text -notmatch '^[^@\s]+@[^@\s]+\.[^@\s]+$') { return $false }
    try { return ((New-Object Net.Mail.MailAddress $text).Address -eq $text) } catch { return $false }
}
# Google App Passwords are 16 letters, shown in groups of four.
function Get-AppPassword([string]$text) {
    $t = ($text -replace '\s', '')
    if ($t -match '^[A-Za-z]{16}$') { return $t }
    return $null
}

function Invoke-Main {
    Write-Host ''
    Write-Host 'NTA CRMS - email sending' -ForegroundColor Cyan
    $secrets = Read-Secrets
    $mode = if ($secrets.PSObject.Properties['Email:Mode']) { $secrets.'Email:Mode' } else { 'Disabled (not set)' }
    Write-Host "Now: $mode"
    Write-Host ''
    Write-Host '  1  Test files: each email is saved as a file on this PC, nothing is sent'
    Write-Host '  2  Gmail: every email really goes out, but only to ONE test inbox'
    Write-Host '  3  Off: nothing can be sent'
    $choice = (Read-Host 'Choose 1, 2 or 3 (anything else stops)').Trim()
    if (@('1', '2', '3') -notcontains $choice) { Write-Host 'Stopped. Nothing was changed.'; return }
    if (Test-Path $secretsFile) { Copy-Item $secretsFile "$secretsFile.bak" -Force }

    if ($choice -eq '1') {
        $folder = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'NTA CRMS test mail'
        [void](New-Item -ItemType Directory -Force $folder)
        Set-Key $secrets 'Email:Mode' 'File'
        Set-Key $secrets 'Email:FileFolder' $folder
        Set-Key $secrets 'Email:AllowRealRecipients' 'false'
        Save-Secrets $secrets
        Write-Host "Saved. Emails will be written to: $folder" -ForegroundColor Green
    }
    elseif ($choice -eq '3') {
        Set-Key $secrets 'Email:Mode' 'Disabled'
        Set-Key $secrets 'Email:AllowRealRecipients' 'false'
        Save-Secrets $secrets
        Write-Host 'Saved. Sending is off.' -ForegroundColor Green
    }
    else {
        Write-Host ''
        Write-Host 'You need a Gmail account with 2-Step Verification and an App Password'
        Write-Host '(Google Account -> Security -> App passwords). Not your normal Gmail password.'
        do {
            $user = (Read-Host 'Gmail address that sends').Trim()
            if ($user.Length -eq 0) { Write-Host 'Stopped. Nothing was changed.'; return }
            if (-not (Test-Address $user)) { Write-Host '   That is not an email address.' -ForegroundColor Red; $user = $null }
        } while (-not $user)
        do {
            $plain = Get-Plain (Read-Host 'App Password, 16 letters (hidden)' -AsSecureString)
            if ($plain.Trim().Length -eq 0) { Write-Host 'Stopped. Nothing was changed.'; return }
            $pass = Get-AppPassword $plain
            if (-not $pass) { Write-Host '   An App Password is 16 letters (spaces are fine). Copy it again.' -ForegroundColor Red }
        } while (-not $pass)
        do {
            $inbox = (Read-Host 'TEST INBOX that receives every email').Trim()
            if ($inbox.Length -eq 0) { Write-Host 'Stopped. Nothing was changed.'; return }
            if (-not (Test-Address $inbox)) { Write-Host '   That is not an email address.' -ForegroundColor Red; $inbox = $null }
        } while (-not $inbox)
        Set-Key $secrets 'Email:Mode' 'Smtp'
        Set-Key $secrets 'Email:RedirectAllTo' $inbox
        Set-Key $secrets 'Email:AllowRealRecipients' 'false'
        Set-Key $secrets 'Email:Smtp:Host' 'smtp.gmail.com'
        Set-Key $secrets 'Email:Smtp:Port' '587'
        Set-Key $secrets 'Email:Smtp:User' $user
        Set-Key $secrets 'Email:Smtp:Password' $pass
        Save-Secrets $secrets
        Write-Host 'Saved. Every email goes to the test inbox only.' -ForegroundColor Green
    }
    Write-Host 'Restart the API window (run-nta.cmd) so it reads the new setting.'
}

# Dot-sourcing this file (". .\set-email-secrets.ps1") loads the functions without running anything.
if ($MyInvocation.InvocationName -ne '.') { Invoke-Main }

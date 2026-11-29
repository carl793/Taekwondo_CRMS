# Saves the four MonsterASP connection strings into User Secrets (id nta-crms-dev):
#   ConnectionStrings:MasterCloud, CloudTenantA, CloudTenantB, CloudTenantC
# What you paste is hidden, never printed, and never passed on a command line. Each string is
# tested against MonsterASP before it is saved. Run it with set-cloud-secrets.cmd (double-click).

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Data

$secretsDir  = Join-Path $env:APPDATA 'Microsoft\UserSecrets\nta-crms-dev'
$secretsFile = Join-Path $secretsDir 'secrets.json'

$targets = @(
    @{ Key = 'ConnectionStrings:MasterCloud';  Label = 'master   (Cloud - MasterDB)' },
    @{ Key = 'ConnectionStrings:CloudTenantA'; Label = 'tenanta  (Cloud - Tenant A)' },
    @{ Key = 'ConnectionStrings:CloudTenantB'; Label = 'tenantb  (Cloud - Tenant B)' },
    @{ Key = 'ConnectionStrings:CloudTenantC'; Label = 'tenantc  (Cloud - Tenant C)' }
)

function Read-Secrets {
    if (-not (Test-Path $secretsFile)) { return [pscustomobject]@{} }
    $raw = [IO.File]::ReadAllText($secretsFile)
    if ([string]::IsNullOrWhiteSpace($raw)) { return [pscustomobject]@{} }
    return ($raw | ConvertFrom-Json)
}

function Save-Secrets($obj) {
    if (-not (Test-Path $secretsDir)) { New-Item -ItemType Directory -Path $secretsDir | Out-Null }
    $json = $obj | ConvertTo-Json -Depth 5
    [IO.File]::WriteAllText($secretsFile, $json, (New-Object Text.UTF8Encoding $false))
}

function Get-Plain([Security.SecureString]$s) {
    $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($s)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr) }
}

# Database name (dbNNNNN) of a saved connection string, or $null.
function Get-DatabaseOf([string]$cs) {
    try { return (New-Object System.Data.SqlClient.SqlConnectionStringBuilder($cs)).InitialCatalog }
    catch { return $null }
}

# Checks a pasted string. Returns @{ Builder = ...; Error = $null } or @{ Builder = $null; Error = '...' }.
function Test-CloudString([string]$text, [hashtable]$otherDatabases) {
    try { $b = New-Object System.Data.SqlClient.SqlConnectionStringBuilder($text) }
    catch { return @{ Builder = $null; Error = 'That is not a connection string. Copy the whole line that starts with "Server=".' } }

    if ([string]::IsNullOrWhiteSpace($b.DataSource) -or [string]::IsNullOrWhiteSpace($b.InitialCatalog) -or [string]::IsNullOrWhiteSpace($b.UserID)) {
        return @{ Builder = $null; Error = 'Server, Database or User Id is missing. Copy the whole Remote access string.' }
    }
    if ($b.DataSource -notmatch '\.public\.databaseasp\.net') {
        return @{ Builder = $null; Error = 'That is the LOCAL access string. Copy the REMOTE access one (its server contains ".public.").' }
    }
    if ([string]::IsNullOrEmpty($b.Password) -or $b.Password -match '^\*+$' -or $b.Password -eq 'your-password') {
        return @{ Builder = $null; Error = 'The password is hidden in what you copied. Click "Show with password" first, then copy again.' }
    }
    if ($otherDatabases.ContainsKey($b.InitialCatalog)) {
        return @{ Builder = $null; Error = ('{0} is already saved for {1}. Each entry needs its own database.' -f $b.InitialCatalog, $otherDatabases[$b.InitialCatalog]) }
    }
    # .psbase: PowerShell would otherwise treat these assignments as connection-string keywords.
    $b.psbase.Encrypt = $true
    $b.psbase.TrustServerCertificate = $true
    $b.psbase.ConnectTimeout = 30
    return @{ Builder = $b; Error = $null }
}

function Invoke-Main {
    Write-Host ''
    Write-Host 'NTA CRMS - save the four MonsterASP connection strings' -ForegroundColor Cyan
    Write-Host 'For each database: MonsterASP -> Databases -> Manage -> Users -> "Connection string"'
    Write-Host '-> "Show with password" -> copy the REMOTE access string -> paste it here (right-click or Ctrl+V).'
    Write-Host 'What you paste is hidden. Press Enter on an empty line to skip a database.'

    if (Test-Path $secretsFile) { Copy-Item $secretsFile "$secretsFile.bak" -Force }
    $secrets = Read-Secrets

    foreach ($t in $targets) {
        # Databases already used by the OTHER three entries (so one database is never saved twice).
        $others = @{}
        foreach ($o in $targets) {
            if ($o.Key -eq $t.Key) { continue }
            $p = $secrets.PSObject.Properties[$o.Key]
            if ($p) { $db = Get-DatabaseOf $p.Value; if ($db) { $others[$db] = $o.Label.Trim() } }
        }

        Write-Host ''
        Write-Host ('== ' + $t.Label) -ForegroundColor Yellow
        if ($secrets.PSObject.Properties[$t.Key]) { Write-Host '   Already saved. Paste a new string to replace it, or press Enter to keep it.' }

        while ($true) {
            $secure = Read-Host '   Paste the Remote access connection string' -AsSecureString
            $text = (Get-Plain $secure).Trim()
            if ($text.Length -eq 0) { Write-Host '   Skipped.'; break }

            $check = Test-CloudString $text $others
            if ($check.Error) { Write-Host ('   ' + $check.Error) -ForegroundColor Red; continue }
            $b = $check.Builder

            Write-Host ('   Testing {0} on {1} ...' -f $b.InitialCatalog, $b.DataSource)
            $conn = New-Object System.Data.SqlClient.SqlConnection($b.ConnectionString)
            try {
                $conn.Open()
                $cmd = $conn.CreateCommand()
                $cmd.CommandText = 'SELECT DB_NAME()'
                Write-Host ('   Connected OK (database {0}).' -f $cmd.ExecuteScalar()) -ForegroundColor Green
            }
            catch {
                Write-Host ('   Could not connect: ' + $_.Exception.GetBaseException().Message) -ForegroundColor Red
                Write-Host '   Check that Remote access is Enabled for this database (Manage -> Users -> Remote access).'
                Write-Host '   Careful: MonsterASP blocks your IP for 24 hours after several failed logins.'
                continue
            }
            finally { $conn.Dispose() }

            $secrets | Add-Member -NotePropertyName $t.Key -NotePropertyValue $b.ConnectionString -Force
            Save-Secrets $secrets
            Write-Host '   Saved.' -ForegroundColor Green
            break
        }
    }

    Write-Host ''
    Write-Host 'Cloud connection strings (names only):' -ForegroundColor Cyan
    foreach ($t in $targets) {
        $state = 'MISSING'
        if ($secrets.PSObject.Properties[$t.Key]) { $state = 'saved' }
        Write-Host ('   {0,-32} {1}' -f $t.Key, $state)
    }
}

# Dot-sourcing this file (". .\set-cloud-secrets.ps1") loads the functions without running anything.
if ($MyInvocation.InvocationName -ne '.') { Invoke-Main }

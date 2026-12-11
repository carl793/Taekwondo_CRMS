<#
.SYNOPSIS
  Empties the DAY-TO-DAY tables of the configured demo workstations (LOCAL database and CLOUD
  database), so the CRMS app fills them again with fresh demo data the next time it opens
  (Seed:DemoData = true). Agreed with Angga on 2026-11-24: every record in the three demo tenants
  is disposable.

  Emptied: athletes, leads, trials, attendance, charges, payments, refunds, feedback, emails,
  tests, tournaments, belt records, at-risk flags, inventory and the branch audit log.
  Kept: staff accounts, branches, catalogs (plans, promos, fees, belts, categories, reasons,
  at-risk rules), email templates and triggers, the licence, and the club audit log.

  Dry run by default (reads only). -Apply writes, after you type RESET:
    - backups first, in tools\backups\<timestamp>-demo-reset\ : one JSON file per table, plus a
      normal SQL Server backup (.bak) of each local database in that instance's backup folder;
    - the CLOUD database is emptied first, then the local one, each in one transaction;
      if anything fails, that database is left exactly as it was. Running it again is safe.
  Only this branch's own rows are removed (BranchId); rows of any other branch are reported.
  Connection strings come from User Secrets (nta-crms-dev) and are never printed.

.PARAMETER Only
  Limit it to some workstations, by letter: -Only A   or   -Only A,B
.PARAMETER TestConnection
  For testing the tool itself: one throwaway local database instead of the configured ones.
#>
param([switch]$Apply, [string[]]$Only, [string]$TestConnection, [switch]$Yes)

$ErrorActionPreference = 'Stop'

# Children before parents. Checked against the database's own foreign keys before anything is deleted.
$wipe = @(
    'Refunds', 'EmailLogs', 'CampaignTargets', 'Campaigns', 'RetentionActions', 'RetentionFlags', 'TournamentRosters', 'TournamentEvents',
    'PromotionTestParticipants', 'BeltPromotionRecords', 'PromotionTestEvents',
    'EquipmentMovements', 'EquipmentItems', 'AttendanceRecords', 'Payments', 'Charges',
    'FeedbackComplaints', 'TrialSessions', 'Leads', 'Athletes', 'AuditLogs')
$keep = @(
    'Users', 'Branches', 'MembershipPlans', 'Promos', 'ChargeFees', 'BeltRanks', 'AgeCategories',
    'WeightCategories', 'RiskRuleConfigs', 'EmailTemplateConfigs', 'TenantAuditLogs',
    'InquiryReasonTypes', 'BranchLicenses', '__EFMigrationsHistory')

function Open-Db([string]$cs) {
    $b = New-Object System.Data.SqlClient.SqlConnectionStringBuilder $cs
    $b.psbase.ConnectTimeout = 240
    $conn = New-Object System.Data.SqlClient.SqlConnection $b.psbase.ConnectionString
    $conn.Open()
    return $conn
}
function Get-Rows($conn, [string]$sql, $tx = $null) {
    $cmd = $conn.CreateCommand(); $cmd.CommandText = $sql; $cmd.CommandTimeout = 300
    if ($tx) { $cmd.Transaction = $tx }
    $da = New-Object System.Data.SqlClient.SqlDataAdapter $cmd
    $t = New-Object System.Data.DataTable; [void]$da.Fill($t)
    return ,$t
}
function Invoke-Sql($conn, [string]$sql, $tx = $null) {
    $cmd = $conn.CreateCommand(); $cmd.CommandText = $sql; $cmd.CommandTimeout = 600
    if ($tx) { $cmd.Transaction = $tx }
    return $cmd.ExecuteNonQuery()
}
function Get-Tables($conn) {
    return @((Get-Rows $conn "SELECT name FROM sys.tables WHERE is_ms_shipped = 0").Rows | ForEach-Object { [string]$_.name })
}

# What is in one database, and whether it is safe to empty: every table known, every wiped table
# carries BranchId, and no kept table points at a wiped one.
function Read-Plan($conn, [string]$what, [guid]$branch) {
    $tables = Get-Tables $conn
    $unknown = @($tables | Where-Object { $wipe -notcontains $_ -and $keep -notcontains $_ })
    if ($unknown.Count) { throw "$what : unknown table(s) $($unknown -join ', ') - this tool is out of date, nothing changed." }
    $present = @($wipe | Where-Object { $tables -contains $_ })
    foreach ($fk in (Get-Rows $conn "SELECT OBJECT_NAME(parent_object_id) child, OBJECT_NAME(referenced_object_id) parent FROM sys.foreign_keys WHERE parent_object_id <> referenced_object_id").Rows) {
        $c = [string]$fk.child; $p = [string]$fk.parent
        if ($present -notcontains $p) { continue }
        if ($present -notcontains $c) { throw "$what : $c (kept) points at $p (emptied) - stopped, nothing changed." }
        if ([array]::IndexOf($present, $c) -gt [array]::IndexOf($present, $p)) { throw "$what : $c must be emptied before $p - stopped, nothing changed." }
    }
    $plan = @()
    foreach ($t in $present) {
        $r = (Get-Rows $conn "SELECT COUNT(*) n, ISNULL(SUM(CASE WHEN BranchId = '$branch' THEN 1 ELSE 0 END), 0) mine FROM [$t]").Rows[0]
        $plan += [pscustomobject]@{ Table = $t; Mine = [int]$r.mine; Others = [int]$r.n - [int]$r.mine }
    }
    return ,$plan
}
function Write-Plan([string]$label, $plan) {
    $total = ($plan | Measure-Object Mine -Sum).Sum
    Write-Output "  $label : $total row(s) to remove"
    $line = @($plan | Where-Object { $_.Mine -gt 0 } | ForEach-Object { "$($_.Table) $($_.Mine)" }) -join ', '
    if ($line) { Write-Output "      $line" }
    $others = ($plan | Measure-Object Others -Sum).Sum
    if ($others -gt 0) { Write-Output "      NOTE: $others row(s) belong to another branch and are left alone" }
}
function Backup-Json($conn, $plan, [guid]$branch, [string]$dir) {
    [void](New-Item -ItemType Directory -Force $dir)
    foreach ($p in ($plan | Where-Object { $_.Mine -gt 0 })) {
        $t = Get-Rows $conn "SELECT * FROM [$($p.Table)] WHERE BranchId = '$branch'"
        $cols = @($t.Columns | ForEach-Object { $_.ColumnName })
        $rows = New-Object System.Collections.Generic.List[object]
        foreach ($r in $t.Rows) {
            $o = [ordered]@{}
            foreach ($c in $cols) {
                $v = $r[$c]
                if ($v -is [DBNull]) { $v = $null } elseif ($v -is [datetime]) { $v = $v.ToString('o') } elseif ($v -is [guid]) { $v = $v.ToString() }
                $o[$c] = $v
            }
            $rows.Add([pscustomobject]$o)
        }
        if ($rows.Count -ne $p.Mine) { throw "Backup of $($p.Table): $($rows.Count) row(s) read, $($p.Mine) expected - stopped, nothing changed." }
        ConvertTo-Json -InputObject $rows.ToArray() -Depth 3 | Out-File -Encoding utf8 (Join-Path $dir "$($p.Table).json")
    }
}
function Clear-Rows($conn, $plan, [guid]$branch, [string]$what) {
    $tx = $conn.BeginTransaction()
    try {
        $removed = 0
        foreach ($p in $plan) {
            $n = Invoke-Sql $conn "DELETE FROM [$($p.Table)] WHERE BranchId = '$branch'" $tx
            if ($n -ne $p.Mine) { throw "$what : $($p.Table) had $($p.Mine) row(s) a moment ago and $n now (is the app open?) - rolled back, nothing changed." }
            $removed += $n
        }
        $tx.Commit()
        return $removed
    } catch { try { $tx.Rollback() } catch { }; throw }
}

if ($Apply -and -not $TestConnection -and (Get-Process -Name 'NTA_CRMS' -ErrorAction SilentlyContinue)) {
    Write-Output 'The CRMS app is open. Close it first, then run this again. Nothing was changed.'
    exit 1
}

# ---- which databases
$targets = @()
if ($TestConnection) {
    $targets += [pscustomobject]@{ Name = 'TEST'; Local = $TestConnection; Cloud = $null; CloudKey = 'none' }
} else {
    $secretsPath = Join-Path $env:APPDATA 'Microsoft\UserSecrets\nta-crms-dev\secrets.json'
    $secrets = Get-Content $secretsPath -Raw | ConvertFrom-Json
    function Get-Secret([string]$name) { $p = $secrets.PSObject.Properties[$name]; if ($p) { return $p.Value } return $null }
    $master = Open-Db (Get-Secret 'ConnectionStrings:MasterLocal')
    $letters = @($Only | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim().ToUpperInvariant() } | Where-Object { $_ })
    $ws = 0
    while (Get-Secret "Workstations:${ws}:ConnectionString") {
        $name = Get-Secret "Workstations:${ws}:Name"
        $letter = if ($name -match 'Tenant\s+(\w)') { $Matches[1].ToUpperInvariant() } else { '' }
        if ($letters.Count -eq 0 -or $letters -contains $letter) {
            $targets += [pscustomobject]@{ Name = $name; Local = (Get-Secret "Workstations:${ws}:ConnectionString"); Cloud = $null; CloudKey = $null }
        }
        $ws++
    }
}
if ($targets.Count -eq 0) { Write-Output 'No matching workstation.'; exit 1 }

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$backupRoot = Join-Path $PSScriptRoot ("backups\$stamp-demo-reset")
Write-Output ("Demo reset - " + $(if ($Apply) { 'APPLY' } else { 'DRY RUN (nothing is changed; add -Apply to write)' }))

# ---- read everything first
$work = @()
foreach ($target in $targets) {
    $local = Open-Db $target.Local
    $lic = (Get-Rows $local 'SELECT TOP 1 CompanyCode, CompanyName, BranchId, BranchName, IsMainBranch, Tier FROM BranchLicenses ORDER BY ActivatedAt DESC').Rows
    if ($lic.Count -eq 0) { Write-Output "`n== $($target.Name): not activated, skipped"; $local.Close(); continue }
    $code = [string]$lic[0].CompanyCode
    $branch = [guid]$lic[0].BranchId
    Write-Output "`n== $($target.Name): $($lic[0].CompanyName), $($lic[0].BranchName), $($lic[0].Tier)"
    if (-not $lic[0].IsMainBranch) { Write-Output '  not a Main branch: demo data is only created there, skipped'; $local.Close(); continue }
    $localPlan = Read-Plan $local "$($target.Name) local" $branch
    Write-Plan 'Local' $localPlan
    # Athlete photos live in Cloudinary, not in the database: removing the athletes leaves the picture files there.
    if ([int](Get-Rows $local "SELECT COUNT(*) AS N FROM sys.columns WHERE object_id = OBJECT_ID('Athletes') AND name = 'PhotoUrl'").Rows[0].N -gt 0) {
        $photos = [int](Get-Rows $local "SELECT COUNT(*) AS N FROM Athletes WHERE PhotoUrl IS NOT NULL AND BranchId = '$branch'").Rows[0].N
        if ($photos -gt 0) { Write-Output "      photos: $photos athlete photo(s) stay in Cloudinary (folder nta-crms/$code/athletes); delete that folder there if they should go too" }
    }
    $migration = [string](Get-Rows $local 'SELECT TOP 1 MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId DESC').Rows[0].MigrationId
    Write-Output "      schema: $migration"
    $cloud = $null; $cloudPlan = @()
    if (-not $TestConnection) {
        $keys = (Get-Rows $master "SELECT d.CredentialKey FROM Companies c JOIN CompanyDatabases d ON d.CompanyId = c.CompanyId AND d.IsActive = 1 WHERE c.CompanyCode = '$($code.Replace("'", "''"))'").Rows
        if ($keys.Count -ne 1) { throw "$($target.Name): expected one active cloud database in Master, found $($keys.Count) - stopped, nothing changed." }
        $cloud = Open-Db (Get-Secret "ConnectionStrings:$($keys[0].CredentialKey)")
        if ((Get-Tables $cloud) -contains 'Athletes') {
            $cloudPlan = Read-Plan $cloud "$($target.Name) cloud" $branch
            Write-Plan 'Cloud' $cloudPlan
            $cloudMigration = [string](Get-Rows $cloud 'SELECT TOP 1 MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId DESC').Rows[0].MigrationId
            Write-Output "      schema: $cloudMigration"
        } else { Write-Output '  Cloud : no schema yet, nothing to remove' }
    }
    $work += [pscustomobject]@{ Name = $target.Name; Branch = $branch; Local = $local; LocalPlan = $localPlan; Cloud = $cloud; CloudPlan = $cloudPlan }
}

if (-not $Apply) {
    Write-Output "`nDry run finished. Nothing was changed."
    exit 0
}
if (-not $Yes) {
    Write-Output "`nThis removes the records listed above, from the local AND the cloud databases."
    Write-Output "A backup is written first to $backupRoot"
    if ((Read-Host 'Type RESET to continue (anything else stops)') -cne 'RESET') { Write-Output 'Stopped. Nothing was changed.'; exit 1 }
}

# ---- backups of everything, before the first delete
foreach ($w in $work) {
    $safe = $w.Name -replace '[^A-Za-z0-9]+', '-'
    Backup-Json $w.Local $w.LocalPlan $w.Branch (Join-Path $backupRoot "$safe-local")
    if ($w.Cloud -and $w.CloudPlan.Count) { Backup-Json $w.Cloud $w.CloudPlan $w.Branch (Join-Path $backupRoot "$safe-cloud") }
    $db = $w.Local.Database
    [void](Invoke-Sql $w.Local "BACKUP DATABASE [$db] TO DISK = N'$db-$stamp-demo-reset.bak' WITH COPY_ONLY, INIT, CHECKSUM")
    Write-Output "  backed up: $($w.Name)"
}

# ---- cloud first, then local
foreach ($w in $work) {
    if ($w.Cloud -and $w.CloudPlan.Count) {
        $n = Clear-Rows $w.Cloud $w.CloudPlan $w.Branch "$($w.Name) cloud"
        Write-Output "  $($w.Name) cloud: $n row(s) removed"
    }
    $n = Clear-Rows $w.Local $w.LocalPlan $w.Branch "$($w.Name) local"
    Write-Output "  $($w.Name) local: $n row(s) removed"
}
Write-Output "`nDone. Backups: $backupRoot"
Write-Output 'Next: open the CRMS app once per tenant. It updates its schema and creates the new demo data while the sign-in screen shows.'

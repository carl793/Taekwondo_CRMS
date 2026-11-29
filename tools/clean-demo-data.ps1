<#
.SYNOPSIS
  One-off demo-data cleanup (2026-11-22), for every configured workstation, LOCAL and CLOUD database:
    1. Charges of a type the club's plan history never included (the old demo seeder raised
       promotion-test / tournament fees on Basic), together with their payments.
    2. Seeded same-day duplicate check-ins (an athlete checks in once a day): the first check-in
       of the day is kept. Days that include check-ins staff recorded after the demo seed are left alone.
    3. "Email updates" ticked for seeded athletes that have an email address (athletes staff
       added after the demo seed are left alone).

  Dry run by default (reads only). -Apply writes:
    - every affected row is first backed up to tools\backups\<timestamp>-demo-cleanup\ (JSON);
    - the CLOUD database is cleaned first, then the local one, each in one transaction that is
      rolled back unless the exact expected row counts are affected (a re-run is safe);
    - UpdatedAt is not touched, so local and cloud stay identical without a re-sync.
  Connection strings come from User Secrets (nta-crms-dev) and are never printed.
#>
param([switch]$Apply)

$ErrorActionPreference = 'Stop'
$secretsPath = Join-Path $env:APPDATA 'Microsoft\UserSecrets\nta-crms-dev\secrets.json'
$secrets = Get-Content $secretsPath -Raw | ConvertFrom-Json
function Get-Secret([string]$name) { $p = $secrets.PSObject.Properties[$name]; if ($p) { return $p.Value } return $null }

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
function Invoke-Sql($conn, [string]$sql, $tx) {
    $cmd = $conn.CreateCommand(); $cmd.CommandText = $sql; $cmd.CommandTimeout = 300; $cmd.Transaction = $tx
    return $cmd.ExecuteNonQuery()
}
function In-List($ids) { return "'" + (($ids | ForEach-Object { $_.ToString() }) -join "','") + "'" }
function Count-Present($conn, [string]$table, [string]$key, $ids) {
    if (@($ids).Count -eq 0) { return 0 }
    return [int](Get-Rows $conn "SELECT COUNT(*) FROM $table WHERE $key IN ($(In-List $ids))").Rows[0][0]
}
function Export-Rows($conn, [string]$table, [string]$key, $ids, [string]$file) {
    if (@($ids).Count -eq 0) { return }
    $t = Get-Rows $conn "SELECT * FROM $table WHERE $key IN ($(In-List $ids))"
    $rows = foreach ($r in $t.Rows) { $o = [ordered]@{}; foreach ($c in $t.Columns) { $v = $r[$c.ColumnName]; if ($v -is [DBNull]) { $v = $null }; $o[$c.ColumnName] = $v }; [pscustomobject]$o }
    @($rows) | ConvertTo-Json -Depth 3 | Out-File -Encoding utf8 $file
}

$offset = [int][System.TimeZoneInfo]::Local.BaseUtcOffset.TotalMinutes
$mode = if ($Apply) { 'APPLY' } else { 'DRY RUN (nothing is changed; add -Apply to write)' }
Write-Output "Demo-data cleanup - $mode"
$master = Open-Db (Get-Secret 'ConnectionStrings:MasterLocal')
$backupDir = Join-Path $PSScriptRoot ('backups\' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '-demo-cleanup')

$ws = 0
while (Get-Secret "Workstations:${ws}:ConnectionString") {
    $wsName = Get-Secret "Workstations:${ws}:Name"
    $local = Open-Db (Get-Secret "Workstations:${ws}:ConnectionString")
    $lic = (Get-Rows $local 'SELECT TOP 1 CompanyCode, Tier FROM BranchLicenses ORDER BY ActivatedAt DESC').Rows
    if ($lic.Count -eq 0) { Write-Output "`n== $wsName : not activated, skipped"; $local.Close(); $ws++; continue }
    $code = [string]$lic[0].CompanyCode

    # The club's plan history (every subscription, not just the current one) decides which charge types are legitimate.
    $features = (Get-Rows $master @"
SELECT DISTINCT f.Code FROM Companies c
 JOIN CompanySubscriptions s ON s.CompanyId = c.CompanyId
 JOIN TierDefinitions t ON t.Tier = s.Tier
 JOIN TierFeatures tf ON tf.TierDefinitionId = t.TierDefinitionId AND tf.IsEnabled = 1
 JOIN Features f ON f.FeatureId = tf.FeatureId
WHERE c.CompanyCode = '$($code.Replace("'", "''"))'
"@).Rows | ForEach-Object { $_.Code }
    $tiers = ((Get-Rows $master "SELECT DISTINCT s.Tier FROM Companies c JOIN CompanySubscriptions s ON s.CompanyId = c.CompanyId WHERE c.CompanyCode = '$($code.Replace("'", "''"))'").Rows | ForEach-Object { $_.Tier }) -join ', '
    $disallowed = @()
    if ($features -notcontains 'DEV.PromotionTests') { $disallowed += 'PromotionTest' }
    if ($features -notcontains 'DEV.Tournaments') { $disallowed += 'Tournament' }
    $credKey = (Get-Rows $master "SELECT TOP 1 d.CredentialKey FROM Companies c JOIN CompanyDatabases d ON d.CompanyId = c.CompanyId AND d.IsActive = 1 WHERE c.CompanyCode = '$($code.Replace("'", "''"))'").Rows[0].CredentialKey
    $cloud = Open-Db (Get-Secret "ConnectionStrings:$credKey")
    Write-Output "`n== $wsName ($code, plan history: $tiers; cloud: $credKey)"

    # ---- 1. charges the plan history never included
    $chargeIds = @(); $paymentIds = @()
    if ($disallowed.Count -gt 0) {
        $types = "'" + ($disallowed -join "','") + "'"
        $chargeIds = @((Get-Rows $local "SELECT ChargeId FROM Charges WHERE ChargeType IN ($types)").Rows | ForEach-Object { $_.ChargeId })
        if ($chargeIds.Count -gt 0) {
            $paymentIds = @((Get-Rows $local "SELECT PaymentId FROM Payments WHERE ChargeId IN ($(In-List $chargeIds))").Rows | ForEach-Object { $_.PaymentId })
            $refs = [int](Get-Rows $local "SELECT (SELECT COUNT(*) FROM TournamentRosters WHERE FeeChargeId IN ($(In-List $chargeIds))) + (SELECT COUNT(*) FROM AuditLogs WHERE EntityId IN ($(In-List ($chargeIds + $paymentIds))))").Rows[0][0]
            if ($refs -gt 0) { throw "$wsName : $refs other row(s) refer to these charges - stopped, nothing changed." }
        }
        $cloudOnly = [int](Get-Rows $cloud ("SELECT COUNT(*) FROM Charges WHERE ChargeType IN ($types)" + $(if ($chargeIds.Count -gt 0) { " AND ChargeId NOT IN ($(In-List $chargeIds))" } else { '' }))).Rows[0][0]
        if ($cloudOnly -gt 0) { throw "$wsName : the cloud has $cloudOnly such charge(s) this PC doesn't - stopped, nothing changed." }
        $sum = (Get-Rows $local "SELECT ChargeType, COUNT(*) n, SUM(Amount) amount FROM Charges WHERE ChargeType IN ($types) GROUP BY ChargeType").Rows |
            ForEach-Object { "$($_.n) $($_.ChargeType) (PHP $('{0:N2}' -f $_.amount))" }
        Write-Output ("  1. Charges not in the plan ($($disallowed -join ', ')): " + $(if ($chargeIds.Count) { ($sum -join ', ') + " + $($paymentIds.Count) payment(s)" } else { 'none' }))
    } else {
        Write-Output '  1. Charges not in the plan: none possible (the plan includes promotion tests and tournaments)'
    }

    # ---- 2. seeded same-day duplicate check-ins (keep the first of the day)
    $hasStatus = [int](Get-Rows $local "SELECT CASE WHEN COL_LENGTH('AttendanceRecords','OverrideStatus') IS NULL THEN 0 ELSE 1 END").Rows[0][0]
    $letIn = if ($hasStatus) { "(r.Status = 'Allowed' OR r.OverrideStatus = 'Approved')" } else { "(r.Status = 'Allowed' OR r.OverrideBy IS NOT NULL)" }
    $isOverride = if ($hasStatus) { "r.OverrideStatus IS NOT NULL OR r.OverrideBy IS NOT NULL" } else { "r.OverrideBy IS NOT NULL OR r.OverrideReason IS NOT NULL" }
    $dups = Get-Rows $local @"
DECLARE @seedEnd datetime2 = DATEADD(minute, 5, (SELECT MAX(ActivatedAt) FROM BranchLicenses));
WITH l AS (
  SELECT r.AttendanceId, r.AthleteId, CAST(DATEADD(minute, $offset, r.CheckInDateTime) AS date) AS LocalDay,
         CASE WHEN $isOverride THEN 1 ELSE 0 END AS IsOverride,
         CASE WHEN r.CreatedAt > @seedEnd THEN 1 ELSE 0 END AS IsManual,
         ROW_NUMBER() OVER (PARTITION BY r.AthleteId, CAST(DATEADD(minute, $offset, r.CheckInDateTime) AS date) ORDER BY r.CheckInDateTime, r.CreatedAt, r.AttendanceId) AS K,
         COUNT(*) OVER (PARTITION BY r.AthleteId, CAST(DATEADD(minute, $offset, r.CheckInDateTime) AS date)) AS N
  FROM AttendanceRecords r WHERE r.IsDeleted = 0 AND $letIn)
SELECT l.*, a.FirstName + ' ' + a.LastName AS Athlete FROM l JOIN Athletes a ON a.AthleteId = l.AthleteId WHERE l.N > 1 ORDER BY l.LocalDay, l.AthleteId, l.K
"@
    $attendanceIds = @(); $skipped = @()
    foreach ($g in ($dups.Rows | Group-Object { "$($_.AthleteId)|$($_.LocalDay)" })) {
        $rows = @($g.Group)
        $day = ([datetime]$rows[0].LocalDay).ToString('MMM d, yyyy')
        if (@($rows | Where-Object { $_.IsManual -eq 1 }).Count -gt 0) { $skipped += "$($rows[0].Athlete) on $day ($($rows.Count) check-ins recorded by staff after the demo seed)"; continue }
        $later = @($rows | Where-Object { $_.K -gt 1 })
        if (@($later | Where-Object { $_.IsOverride -eq 1 }).Count -gt 0) { $skipped += "$($rows[0].Athlete) on $day (involves an override)"; continue }
        $attendanceIds += @($later | ForEach-Object { $_.AttendanceId })
    }
    if ($attendanceIds.Count -gt 0) {
        $refs = [int](Get-Rows $local "SELECT COUNT(*) FROM AuditLogs WHERE EntityId IN ($(In-List $attendanceIds))").Rows[0][0]
        if ($refs -gt 0) { throw "$wsName : audit entries refer to these check-ins - stopped, nothing changed." }
    }
    Write-Output "  2. Seeded same-day duplicate check-ins to remove (first of the day kept): $($attendanceIds.Count)"
    foreach ($s in $skipped) { Write-Output "     left alone: $s" }

    # ---- 3. Email updates for seeded athletes with an address
    $optInIds = @((Get-Rows $local @"
DECLARE @seedEnd datetime2 = DATEADD(minute, 5, (SELECT MAX(ActivatedAt) FROM BranchLicenses));
SELECT AthleteId FROM Athletes WHERE IsDeleted = 0 AND EmailOptIn = 0 AND NULLIF(LTRIM(RTRIM(Email)), '') IS NOT NULL AND CreatedAt <= @seedEnd
"@).Rows | ForEach-Object { $_.AthleteId })
    $noEmail = [int](Get-Rows $local "SELECT COUNT(*) FROM Athletes WHERE IsDeleted = 0 AND NULLIF(LTRIM(RTRIM(Email)), '') IS NULL").Rows[0][0]
    Write-Output "  3. Seeded athletes to opt in to email updates: $($optInIds.Count) (athletes without an email address: $noEmail - they can't receive email)"

    # ---- the cloud must hold the same rows
    $expected = @{
        local = @{ Payments = $paymentIds.Count; Charges = $chargeIds.Count; Attendance = $attendanceIds.Count; OptIn = $optInIds.Count }
        cloud = @{ Payments = (Count-Present $cloud 'Payments' 'PaymentId' $paymentIds); Charges = (Count-Present $cloud 'Charges' 'ChargeId' $chargeIds)
                   Attendance = (Count-Present $cloud 'AttendanceRecords' 'AttendanceId' $attendanceIds)
                   OptIn = $(if ($optInIds.Count) { [int](Get-Rows $cloud "SELECT COUNT(*) FROM Athletes WHERE EmailOptIn = 0 AND AthleteId IN ($(In-List $optInIds))").Rows[0][0] } else { 0 }) } }
    $c = $expected.cloud
    Write-Output "     cloud copy holds: $($c.Charges) of the charges, $($c.Payments) of the payments, $($c.Attendance) of the check-ins, $($c.OptIn) of the athletes to opt in"

    $total = $chargeIds.Count + $attendanceIds.Count + $optInIds.Count
    if ($Apply -and $total -gt 0) {
        New-Item -ItemType Directory -Force $backupDir | Out-Null
        $tag = $code.ToLowerInvariant()
        foreach ($side in 'local', 'cloud') {
            $conn = if ($side -eq 'local') { $local } else { $cloud }
            Export-Rows $conn 'Charges' 'ChargeId' $chargeIds (Join-Path $backupDir "$tag-$side-charges.json")
            Export-Rows $conn 'Payments' 'PaymentId' $paymentIds (Join-Path $backupDir "$tag-$side-payments.json")
            Export-Rows $conn 'AttendanceRecords' 'AttendanceId' $attendanceIds (Join-Path $backupDir "$tag-$side-checkins.json")
            if ($optInIds.Count) { @($optInIds | ForEach-Object { $_.ToString() }) | ConvertTo-Json | Out-File -Encoding utf8 (Join-Path $backupDir "$tag-optin-athlete-ids.json") }
        }
        # Cloud first: if the local step then failed, a re-run still finds every target locally.
        foreach ($side in 'cloud', 'local') {
            $conn = if ($side -eq 'local') { $local } else { $cloud }
            $want = $expected[$side]
            $tx = $conn.BeginTransaction()
            try {
                $done = @{ Payments = 0; Charges = 0; Attendance = 0; OptIn = 0 }
                if ($paymentIds.Count) { $done.Payments = Invoke-Sql $conn "DELETE FROM Payments WHERE PaymentId IN ($(In-List $paymentIds))" $tx }
                if ($chargeIds.Count) { $done.Charges = Invoke-Sql $conn "DELETE FROM Charges WHERE ChargeId IN ($(In-List $chargeIds))" $tx }
                if ($attendanceIds.Count) { $done.Attendance = Invoke-Sql $conn "DELETE FROM AttendanceRecords WHERE AttendanceId IN ($(In-List $attendanceIds))" $tx }
                if ($optInIds.Count) { $done.OptIn = Invoke-Sql $conn "UPDATE Athletes SET EmailOptIn = 1 WHERE EmailOptIn = 0 AND AthleteId IN ($(In-List $optInIds))" $tx }
                foreach ($k in 'Payments', 'Charges', 'Attendance', 'OptIn') {
                    if ($done[$k] -ne $want[$k]) { throw "$side ${k}: expected $($want[$k]) row(s), got $($done[$k])" }
                }
                $tx.Commit()
                Write-Output "     $side cleaned: $($done.Charges) charge(s), $($done.Payments) payment(s), $($done.Attendance) check-in(s) removed; $($done.OptIn) athlete(s) opted in"
            } catch {
                $tx.Rollback()
                throw "$wsName ($side): rolled back, nothing changed on this side. $($_.Exception.Message)"
            }
        }
    }

    # ---- verify: both copies agree
    $check = @"
SELECT (SELECT COUNT(*) FROM Charges) charges, (SELECT COUNT(*) FROM Payments) payments, (SELECT COUNT(*) FROM AttendanceRecords) checkins,
       (SELECT COUNT(*) FROM Athletes WHERE EmailOptIn = 1) optedIn,
       (SELECT COUNT(*) FROM Charges WHERE ChargeType IN ('$(($disallowed + @('-')) -join "','")')) notInPlan
"@
    $l = (Get-Rows $local $check).Rows[0]; $r = (Get-Rows $cloud $check).Rows[0]
    $same = ($l.charges -eq $r.charges) -and ($l.payments -eq $r.payments) -and ($l.checkins -eq $r.checkins) -and ($l.optedIn -eq $r.optedIn)
    Write-Output ("     now: local {0} charges / {1} payments / {2} check-ins / {3} opted in / {4} not in plan; cloud {5} / {6} / {7} / {8} / {9} -> {10}" -f `
        $l.charges, $l.payments, $l.checkins, $l.optedIn, $l.notInPlan, $r.charges, $r.payments, $r.checkins, $r.optedIn, $r.notInPlan, $(if ($same) { 'identical' } else { 'DIFFERENT' }))
    $local.Close(); $cloud.Close()
    $ws++
}
$master.Close()
if ($Apply -and (Test-Path $backupDir)) { Write-Output "`nBackups of every changed row: $backupDir" }

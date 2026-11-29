# One-time fix: the 160 MB memory cap starved SQL Server 2025 (error 701, "insufficient system
# memory in resource pool 'internal'"). This restarts the four NTA instances and sets their cap to
# 512 MB (Microsoft's minimum memory for Express). It is a ceiling, not a reservation: with the
# small NTA databases each instance stays well below it. Then it stops Tenant B and C to save
# memory; Lab 1 needs only NTA_MASTER and NTA_TENANTA.
# Needs administrator rights (restarting services); it asks for them itself.

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    try {
        Start-Process powershell.exe -Verb RunAs -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"") -ErrorAction Stop
    }
    catch {
        Write-Host 'Administrator permission was not given, so nothing was changed.' -ForegroundColor Red
        Read-Host 'Press Enter to close'
    }
    exit
}

$sqlcmd = (Get-Command sqlcmd.exe -ErrorAction SilentlyContinue).Source
if (-not $sqlcmd) { $sqlcmd = 'C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\170\Tools\Binn\SQLCMD.EXE' }

$capMb = 512
$query = "SET NOCOUNT ON; EXEC sp_configure 'show advanced options', 1; RECONFIGURE; " +
         "EXEC sp_configure 'max server memory (MB)', $capMb; RECONFIGURE; " +
         "EXEC sp_configure 'show advanced options', 0; RECONFIGURE; " +
         "SELECT CONCAT('max server memory = ', (SELECT CAST(value_in_use AS int) FROM sys.configurations WHERE name = 'max server memory (MB)'), ' MB')"

Write-Host ''
Write-Host "NTA CRMS - set the local SQL Server memory cap to $capMb MB" -ForegroundColor Cyan
$failed = 0
foreach ($i in 'NTA_MASTER', 'NTA_TENANTA', 'NTA_TENANTB', 'NTA_TENANTC') {
    $service = "MSSQL`$$i"
    Write-Host ''
    Write-Host "== $i" -ForegroundColor Yellow
    try {
        Write-Host '   Restarting the service...'
        Restart-Service -Name $service -Force -ErrorAction Stop
    }
    catch {
        Write-Host ('   Could not restart: ' + $_.Exception.Message) -ForegroundColor Red
        $failed++
        continue
    }

    # A freshly started instance needs a few seconds before it accepts logins.
    $done = $false
    $last = ''
    for ($try = 1; $try -le 12 -and -not $done; $try++) {
        $out = & $sqlcmd -S ".\$i" -E -C -l 15 -b -h -1 -W -Q $query 2>&1 | ForEach-Object { "$_" }
        if ($LASTEXITCODE -eq 0) {
            $done = $true
            Write-Host ('   ' + (($out | Where-Object { $_ -match 'max server memory =' }) -join ' ')) -ForegroundColor Green
        }
        else {
            $last = ($out -join ' ')
            Start-Sleep -Seconds 5
        }
    }
    if (-not $done) {
        Write-Host ('   FAILED: ' + $last) -ForegroundColor Red
        $failed++
    }
}

Write-Host ''
foreach ($i in 'NTA_TENANTB', 'NTA_TENANTC') {
    try {
        Stop-Service -Name "MSSQL`$$i" -Force -ErrorAction Stop
        Write-Host "$i stopped. Start it again when you set up that tenant (guide step 7.8)."
    }
    catch { Write-Host ("Could not stop ${i}: " + $_.Exception.Message) -ForegroundColor Red }
}

Write-Host ''
if ($failed -eq 0) { Write-Host 'Done. NTA_MASTER and NTA_TENANTA are running.' -ForegroundColor Green }
else { Write-Host "$failed instance(s) failed - send Claude the red lines above." -ForegroundColor Red }
Read-Host 'Press Enter to close'

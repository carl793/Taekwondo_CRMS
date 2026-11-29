using Microsoft.EntityFrameworkCore;

namespace NTA.INFRASTRUCTURE.data;

/// <summary>
/// SQL Server Express creates databases with AUTO_CLOSE ON: the database shuts down whenever
/// the last connection closes and runs recovery on the next one — seconds of delay, over and
/// over, on a desktop app. Measured on the dev PC: 28 restarts in a few hours, one taking 13 s.
/// Called at app start-up for the on-premises databases. Best effort: needs ALTER permission.
/// </summary>
public static class DatabaseTuning
{
    public static void EnsureAlwaysOpen(DbContext db)
    {
        try
        {
            var autoClose = db.Database
                .SqlQueryRaw<bool>("SELECT is_auto_close_on AS [Value] FROM sys.databases WHERE name = DB_NAME()")
                .AsEnumerable().FirstOrDefault();
            if (autoClose)
                db.Database.ExecuteSqlRaw("ALTER DATABASE CURRENT SET AUTO_CLOSE OFF WITH NO_WAIT");
        }
        catch
        {
            // Not fatal: the app still works, just slower on Express.
        }
    }
}

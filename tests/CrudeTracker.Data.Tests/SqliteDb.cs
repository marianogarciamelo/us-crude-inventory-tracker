using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CrudeTracker.Data.Tests;

/// <summary>
/// A real relational database (SQLite, in memory) so primary keys, foreign keys
/// and seed data are enforced the way Postgres enforces them. Lives as long as the
/// open connection; dispose to throw it away.
/// </summary>
public sealed class SqliteDb : IDisposable
{
    private readonly SqliteConnection _connection;

    public SqliteDb()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    /// <summary>A fresh context on the same database, like a new request would get.</summary>
    public CrudeTrackerDbContext NewContext() =>
        new(new DbContextOptionsBuilder<CrudeTrackerDbContext>()
            .UseSqlite(_connection)
            .Options);

    public void Dispose() => _connection.Dispose();
}

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace JimBook.Tests;

/// <summary>
/// Runs the app against a private in-memory SQLite database. The database lives
/// as long as <see cref="_keepAlive"/> stays open, so each factory starts empty.
/// </summary>
public sealed class JimBookFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString =
        $"Data Source=jimbook-tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";

    private readonly SqliteConnection _keepAlive;

    public JimBookFactory()
    {
        _keepAlive = new SqliteConnection(_connectionString);
        _keepAlive.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:JimBook", _connectionString);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _keepAlive.Dispose();
        }
    }
}

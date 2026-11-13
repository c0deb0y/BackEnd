using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using StudentServices.Api.Data;

namespace StudentServices.Api.IntegrationTests;

internal sealed class TestDatabase : IAsyncDisposable
{
    private readonly string _connectionString;
    private readonly NpgsqlConnection _connection;
    private NpgsqlTransaction? _transaction;

    public string DataPrefix { get; } = $"integration-{Guid.NewGuid():N}";

    public TestDatabase(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("StudentDatabase")
            ?? throw new InvalidOperationException("Configure the API's StudentDatabase connection string before running integration tests.");
        _connection = new NpgsqlConnection(_connectionString);
    }

    public async Task BeginAsync()
    {
        await _connection.OpenAsync();
        _transaction = await _connection.BeginTransactionAsync();
        await using var db = CreateContext();
        var pending = await db.Database.GetPendingMigrationsAsync();
        if (pending.Any())
        {
            throw new InvalidOperationException("The configured database has pending migrations. Apply them separately before running integration tests; tests never apply migrations.");
        }
    }

    public StudentDbContext CreateContext()
    {
        var transaction = _transaction
            ?? throw new InvalidOperationException("The test transaction has not been started.");
        var options = new DbContextOptionsBuilder<StudentDbContext>().UseNpgsql(_connection).Options;
        var db = new StudentDbContext(options);
        db.Database.UseTransaction(transaction);
        return db;
    }

    public async Task RollbackAndVerifyAsync()
    {
        if (_transaction is null) return;
        await _transaction.RollbackAsync();
        await _transaction.DisposeAsync();
        _transaction = null;

        // Check through a new connection that this test left no committed students or courses behind.
        await using var db = new StudentDbContext(new DbContextOptionsBuilder<StudentDbContext>()
            .UseNpgsql(_connectionString).Options);
        Assert.IsFalse(await db.Users.AnyAsync(user => user.Username.StartsWith(DataPrefix)),
            "Integration-test users must be rolled back.");
        Assert.IsFalse(await db.Students.AnyAsync(student => student.FirstName.StartsWith(DataPrefix)),
            "Integration-test students must be rolled back.");
        Assert.IsFalse(await db.Courses.AnyAsync(course => course.Name.StartsWith(DataPrefix)),
            "Integration-test courses must be rolled back.");
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_transaction is not null)
            {
                await _transaction.RollbackAsync();
                await _transaction.DisposeAsync();
            }
        }
        finally
        {
            await _connection.DisposeAsync();
        }
    }
}

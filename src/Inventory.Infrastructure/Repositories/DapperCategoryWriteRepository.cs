using Dapper;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Data;
using Inventory.Infrastructure.Repositories.Models;

namespace Inventory.Infrastructure.Repositories;

public sealed class DapperCategoryWriteRepository : ICategoryWriteRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    public DapperCategoryWriteRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }
    public async Task<int> AddAsync(Category category, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO Categories (Name, Description, CreatedAt)
            OUTPUT INSERTED.Id
            VALUES (@Name, @Description, @CreatedAt)
            """;
        using var connection = _connectionFactory.CreateConnection();
        var command = new CommandDefinition(sql, new { category.Name, category.Description, category.CreatedAt }, cancellationToken: cancellationToken);

        return await connection.ExecuteScalarAsync<int>(command);
    }
    public async Task UpdateAsync(Category category, CancellationToken cancellationToken)
    {
        const string sql = "UPDATE Categories SET Name = @Name, Description = @Description WHERE Id = @Id";
        using var connection = _connectionFactory.CreateConnection();
        var command = new CommandDefinition(sql, new { category.Id, category.Name, category.Description }, cancellationToken: cancellationToken);
        await connection.ExecuteAsync(command);
    }
    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        const string sql = "DELETE FROM Categories WHERE Id = @Id";
        using var connection = _connectionFactory.CreateConnection();
        var command = new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken);
        await connection.ExecuteAsync(command);
    }
    public async Task<Category?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken)
    {
        const string sql = "SELECT Id, Name, Description, CreatedAt FROM Categories WHERE Id = @Id";
        using var connection = _connectionFactory.CreateConnection();
        var command = new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<CategoryRow>(command);
        if (row is null)
            return null;

        return Category.Reconstitute(row.Id, row.Name, row.Description, row.CreatedAt);
    }
    public async Task<bool> NameExistsAsync(string name, int? excludingId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT COUNT(1)
            FROM Categories
            WHERE Name = @Name AND (@ExcludingId IS NULL OR Id <> @ExcludingId)
            """;
        using var connection = _connectionFactory.CreateConnection();
        var command = new CommandDefinition(sql, new { Name = name, ExcludingId = excludingId }, cancellationToken: cancellationToken);
        var count = await connection.ExecuteScalarAsync<int>(command);

        return count > 0;
    }
}

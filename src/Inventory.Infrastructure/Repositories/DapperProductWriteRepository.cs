using Dapper;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Data;
using Inventory.Infrastructure.Repositories.Models;

namespace Inventory.Infrastructure.Repositories;

public sealed class DapperProductWriteRepository : IProductWriteRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    public DapperProductWriteRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }
    public async Task<int> AddAsync(Product product, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO Products (Sku, Name, Price, Stock, CategoryId, CreatedAt)
            OUTPUT INSERTED.Id
            VALUES (@Sku, @Name, @Price, @Stock, @CategoryId, @CreatedAt)
            """;
        using var connection = _connectionFactory.CreateConnection();
        var command = new CommandDefinition(sql, new
        {
            product.Sku,
            product.Name,
            product.Price,
            product.Stock,
            product.CategoryId,
            product.CreatedAt
        }, cancellationToken: cancellationToken);

        return await connection.ExecuteScalarAsync<int>(command);
    }
    public async Task UpdateAsync(Product product, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE Products
            SET Name = @Name, Price = @Price, CategoryId = @CategoryId, UpdatedAt = @UpdatedAt
            WHERE Id = @Id
            """;
        using var connection = _connectionFactory.CreateConnection();
        var command = new CommandDefinition(sql, new
        {
            product.Id,
            product.Name,
            product.Price,
            product.CategoryId,
            product.UpdatedAt
        }, cancellationToken: cancellationToken);
        await connection.ExecuteAsync(command);
    }
    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        const string sql = "DELETE FROM Products WHERE Id = @Id";
        using var connection = _connectionFactory.CreateConnection();
        var command = new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken);
        await connection.ExecuteAsync(command);
    }
    public async Task<Product?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT Id, Sku, Name, Price, Stock, CategoryId, CreatedAt, UpdatedAt
            FROM Products
            WHERE Id = @Id
            """;
        using var connection = _connectionFactory.CreateConnection();
        var command = new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<ProductRow>(command);
        if (row is null)
            return null;

        return Product.Reconstitute(row.Id, row.Sku, row.Name, row.Price, row.Stock, row.CategoryId, row.CreatedAt, row.UpdatedAt);
    }
    public async Task<bool> SkuExistsAsync(string sku, int? excludingId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT COUNT(1)
            FROM Products
            WHERE Sku = @Sku AND (@ExcludingId IS NULL OR Id <> @ExcludingId)
            """;
        using var connection = _connectionFactory.CreateConnection();
        var command = new CommandDefinition(sql, new { Sku = sku, ExcludingId = excludingId }, cancellationToken: cancellationToken);
        var count = await connection.ExecuteScalarAsync<int>(command);

        return count > 0;
    }
}

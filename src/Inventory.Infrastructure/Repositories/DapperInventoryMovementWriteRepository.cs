using System.Data;
using Dapper;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Inventory.Domain.Exceptions;
using Inventory.Infrastructure.Data;

namespace Inventory.Infrastructure.Repositories;

public sealed class DapperInventoryMovementWriteRepository : IInventoryMovementWriteRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    public DapperInventoryMovementWriteRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }
    public async Task<int> RegisterAsync(Product product, int previousStock, InventoryMovement movement, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();
        var movementId = await InsertMovementAsync(connection, transaction, movement, cancellationToken);
        await UpdateProductStockAsync(connection, transaction, product, previousStock, cancellationToken);
        transaction.Commit();

        return movementId;
    }
    private static async Task<int> InsertMovementAsync(IDbConnection connection, IDbTransaction transaction, InventoryMovement movement, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO InventoryMovements (ProductId, MovementType, Quantity, Reason, CreatedAt)
            OUTPUT INSERTED.Id
            VALUES (@ProductId, @MovementType, @Quantity, @Reason, @CreatedAt)
            """;
        var command = new CommandDefinition(sql, new
        {
            movement.ProductId,
            MovementType = (byte)movement.MovementType,
            movement.Quantity,
            movement.Reason,
            movement.CreatedAt
        }, transaction, cancellationToken: cancellationToken);

        return await connection.ExecuteScalarAsync<int>(command);
    }
    private static async Task UpdateProductStockAsync(IDbConnection connection, IDbTransaction transaction, Product product, int previousStock, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE Products
            SET Stock = @Stock, UpdatedAt = @UpdatedAt
            WHERE Id = @Id AND Stock = @PreviousStock
            """;
        var command = new CommandDefinition(sql, new
        {
            product.Id,
            product.Stock,
            product.UpdatedAt,
            PreviousStock = previousStock
        }, transaction, cancellationToken: cancellationToken);
        var affectedRows = await connection.ExecuteAsync(command);
        if (affectedRows == 0)
            throw new ConcurrencyConflictException(nameof(Product), product.Id);
    }
}

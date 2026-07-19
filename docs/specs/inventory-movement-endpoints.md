# Spec: Inventory Movement Endpoint

Written before implementation. This is the most sensitive contract in the API because it is the only path allowed to change `Product.Stock`, and it has to stay correct under concurrent requests against the same product.

## Resource

An `InventoryMovement` records a single stock change (`In` or `Out`) against a product. Movements are append-only — there is no update or delete endpoint for them, matching how a real inventory ledger behaves.

## Endpoints

### `POST /api/products/{productId}/movements`
- Auth: Bearer token required.
- Request body: `{ movementType, quantity, reason? }` where `movementType` is `1` (`In`) or `2` (`Out`).
- Rules:
  - `quantity` must be `> 0`.
  - For `Out` movements, `quantity` cannot exceed the product's current `Stock`.
  - The check above and the persistence of the new stock value must happen atomically — a second request racing against the same product must not be able to push `Stock` negative.
- Success: `201 Created` with the created `InventoryMovementDto`.
- Errors:
  - `404` if `productId` does not exist.
  - `400` if `quantity <= 0` or the movement would leave `Stock` negative.
  - `409` if a concurrent write changed the product's stock between the read and the write of this request (optimistic concurrency).

### `GET /api/products/{productId}/movements?page={n}&pageSize={n}`
- Auth: Bearer token required.
- Success: `200 OK` with `PagedResult<InventoryMovementDto>`, newest first.

## Concurrency contract

The write path reads the product's current `Stock`, computes the new value in the domain entity (`Product.ApplyMovement`), then persists both the new `InventoryMovements` row and the updated `Products.Stock` value inside a **single database transaction**, guarded by `WHERE Stock = @previousStock`. If zero rows are affected by that guarded update, the whole transaction is rolled back and a `ConcurrencyConflictException` (mapped to HTTP `409`) is raised instead of silently overwriting a concurrent change. This is the behavior `RegisterInventoryMovementCommandHandlerTests` and `DapperInventoryMovementWriteRepository` were written against.

## DTO shape

```
InventoryMovementDto {
  id, productId, movementType, quantity, reason, createdAt
}
```

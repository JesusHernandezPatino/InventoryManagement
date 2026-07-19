# Spec: Product Endpoints

Written before implementation to define the contract `CreateProductCommandHandler`, `UpdateProductCommandHandler`, `DeleteProductCommandHandler` and the two product queries had to satisfy.

## Resource

A `Product` belongs to exactly one `Category` and tracks its own `Stock`. `Stock` is never set directly by the product endpoints — it is only mutated through the inventory movement endpoint (see `inventory-movement-endpoints.md`). This is the central invariant of the whole API.

## Endpoints

### `POST /api/products`
- Auth: Bearer token required.
- Request body: `{ sku, name, price, initialStock, categoryId }`.
- Rules: `sku` and `name` required, `price >= 0`, `initialStock >= 0`, `categoryId` must reference an existing category, `sku` must be unique.
- Success: `201 Created` with the created `ProductDto`, `Location` header pointing to `GET /api/products/{id}`.
- Errors: `400` on validation failure, `404` if `categoryId` does not exist, `400` if `sku` is already taken.

### `GET /api/products/{id}`
- Auth: Bearer token required.
- Success: `200 OK` with `ProductDto`.
- Errors: `404` if the product does not exist.

### `GET /api/products?categoryId={id}&page={n}&pageSize={n}`
- Auth: Bearer token required.
- `categoryId` optional filter. `page` defaults to 1, `pageSize` defaults to 20 (max 100).
- Success: `200 OK` with `PagedResult<ProductDto>`.

### `PUT /api/products/{id}`
- Auth: Bearer token required.
- Request body: `{ name, price, categoryId }`. Note: no `stock` field — stock is read-only here by design.
- Success: `200 OK` with the updated `ProductDto`.
- Errors: `404` if the product or the new `categoryId` do not exist, `400` on validation failure.

### `DELETE /api/products/{id}`
- Auth: Bearer token required.
- Success: `204 No Content`.
- Errors: `404` if the product does not exist.

## DTO shape

```
ProductDto {
  id, sku, name, price, stock, categoryId, categoryName, createdAt, updatedAt
}
```

`categoryName` is denormalized into the read model (joined at query time via EF Core) so API consumers never need a second round trip to resolve the category label.

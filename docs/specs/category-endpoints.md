# Spec: Category Endpoints

Written before implementation to define the contract for `CreateCategoryCommandHandler`, `UpdateCategoryCommandHandler` and `DeleteCategoryCommandHandler`.

## Resource

A `Category` groups products. `Name` is unique across categories.

## Endpoints

### `POST /api/categories`
- Auth: Bearer token required.
- Request body: `{ name, description? }`.
- Rules: `name` required, unique, max 100 chars. `description` optional, max 500 chars.
- Success: `201 Created` with the created `CategoryDto`.
- Errors: `400` if `name` is empty, too long, or already taken.

### `GET /api/categories/{id}`
- Auth: Bearer token required.
- Success: `200 OK` with `CategoryDto`.
- Errors: `404` if the category does not exist.

### `GET /api/categories?page={n}&pageSize={n}`
- Auth: Bearer token required.
- Success: `200 OK` with `PagedResult<CategoryDto>`.

### `PUT /api/categories/{id}`
- Auth: Bearer token required.
- Request body: `{ name, description? }`.
- Success: `200 OK` with the updated `CategoryDto`.
- Errors: `404` if the category does not exist, `400` on validation failure.

### `DELETE /api/categories/{id}`
- Auth: Bearer token required.
- Rule: a category **cannot** be deleted while any product still references it — this is checked before the delete is issued, not left to the database foreign key to reject.
- Success: `204 No Content`.
- Errors: `404` if the category does not exist, `400` if products still reference it.

## DTO shape

```
CategoryDto {
  id, name, description, createdAt
}
```

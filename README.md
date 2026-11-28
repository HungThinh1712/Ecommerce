# Jewelry commerce — Catalog service

This repository is the first service of a jewelry retail platform. It follows the layout of [MyFirstMicroservice](https://github.com/HungThinh1712/MyFirstMicroservice/tree/main/src): shared contracts live in `src/BuildingBlocks`, and each service lives under `src/Services`. The assessment's Product Service is implemented here as **Catalog**, the same boundary as that reference, but with Clean Architecture, DDD, and CQRS the way the reference Ordering service is split.

Ordering (MongoDB) and Reporting (PostgreSQL) are separate services and are not in this increment. Catalog never reads or writes their databases.

## Architecture

```
src/BuildingBlocks/EventBus.Messages     integration contracts only
src/Services/Catalog/Catalog.Domain      entities, value objects, rules
src/Services/Catalog/Catalog.Application commands, queries, validation, ports
src/Services/Catalog/Catalog.Infrastructure MySQL, Redis, RabbitMQ, outbox
src/Services/Catalog/Catalog.Api         HTTP, JWT, policies, ProblemDetails
```

Dependency direction is inward. Domain has no project references. Application depends on Domain and the integration contracts. Infrastructure implements application ports. The API composes both.

| Decision | Why |
| --- | --- |
| Catalog owns MySQL | Product, inventory, users, and the outbox commit together. Other services subscribe to events. |
| Aggregates, not a generic repository | `Product` protects variants, images, attributes, and status. Repositories only load and store aggregates. |
| CQRS in-process | Commands change aggregates. Queries use projections. There is no second database inside Catalog. |
| Custom users instead of the full Identity stack | Refresh-token families, reuse detection, and rotation need an explicit model. Passwords still use ASP.NET Core Identity's `PasswordHasher`. |
| Transactional outbox | Product changes and `OutboxMessages` share one MySQL transaction. A background worker publishes to RabbitMQ. |
| Redis is a cache, not stock | Product and category reads use cache-aside. Reservation and checkout prices are read from MySQL in the same transaction as the stock update. |

### Consistency

Inside Catalog, related writes are one MySQL transaction. Product edits use a `Version` concurrency token and require `If-Match`. A stale token returns **412**.

Inventory reservation does not use that product token. Two customers can pass the same product version and still race on the last unit. Reservation runs this update:

```sql
UPDATE Inventories
SET ReservedQuantity = ReservedQuantity + @quantity,
    Version = Version + 1
WHERE VariantId = @variantId
  AND Quantity - ReservedQuantity >= @quantity;
```

Zero rows means **409** insufficient stock. The reservation id is idempotent, so a retry does not reserve twice.

Across services there is no distributed transaction. Catalog commits, then publishes. Ordering and Reporting will be eventually consistent and must ignore duplicate deliveries by `eventId`.

### Authentication

Access tokens last 15 minutes and carry `sub`, `email`, `role`, and `permission`. Refresh tokens are 64 random bytes from `RandomNumberGenerator`. Only the SHA-256 hash is stored.

Rotation is one transaction with `SELECT ... FOR UPDATE`:

1. The presented hash is locked.
2. If it was already rotated, every active token in that family is revoked and the caller must sign in again. That revocation is committed even though the response is 401.
3. Otherwise the old row is revoked, a new token in the same family is inserted, and a new access token is issued.
4. A locked or disabled user does not receive a new pair.

Logout of every device requires a valid access token. A single device can be revoked with the refresh token alone. Raw tokens are not written to logs. Request logging records the command name, not the payload.

Roles: Admin, ProductManager, InventoryManager, Viewer, Customer. Policies are the permission claims (`Product.Read`, `Product.Create`, `Product.Update`, `Product.Delete`, `Inventory.Read`, `Inventory.Update`, `Category.Manage`). Anonymous callers can list and read **Active** products only. Staff roles can read drafts. Exact stock counts are returned only to callers with `Inventory.Read`.

### Catalog rules

- Status moves Draft → Active or Archived, Active ↔ Inactive, and either active state → Archived. Archived is terminal except for soft delete.
- Publishing requires an active variant. Prices are `decimal(18,2)` and must be greater than zero.
- SKU is unique. Slug is unique. Soft delete rewrites the slug so the name can be reused.
- A variant with reserved stock cannot be removed. A product with reserved stock cannot be deleted.
- Attributes are definitions on a category plus values on the product. Required definitions must be supplied. Optional JSON metadata is not the source of price or stock.

## Run

Development-only credentials live in `appsettings.Development.json` and `docker-compose.yml`. Replace `Jwt:SigningKey` and the seed password before any shared environment. The API refuses to start outside Development when the signing key still contains `DEV_ONLY` or when seeding is enabled.

```bash
docker compose up --build
```

- Catalog API: http://localhost:8080/swagger
- Health: http://localhost:8080/health
- RabbitMQ management: http://localhost:15672 (guest / guest)
- Seeded admin: `admin@jewelry.local` / `ChangeMe!Admin1`

Apply schema and run tests without the API:

```bash
dotnet test src/ECommerce.slnx
```

The API applies EF Core migrations on startup when `Database:ApplyMigrations` is true.

### First calls

Register or log in, then send `Authorization: Bearer {accessToken}`.

Product updates, status changes, deletes, variants, and images require the current `ETag` in `If-Match`. `GET /api/v1/products/{id}` returns that header. The body also includes `version`.

Stock for checkout:

```http
POST /api/v1/inventory/reservations
{ "reservationId": "guid", "variantId": "guid", "quantity": 1 }
```

The response price is read from MySQL in that transaction. Release and commit are `POST /api/v1/inventory/reservations/{id}/release` and `/commit`.

## Projects

`src/ECommerce.slnx` contains Catalog, the event contracts, unit tests, and architecture tests. Integration tests that need Testcontainers are the next testing step; unit tests cover status rules, money, the last-unit reservation, refresh rotation, and family revocation on reuse.

# Jewelry commerce

This repository is the first service of a jewelry retail platform. It follows the layout of [MyFirstMicroservice](https://github.com/HungThinh1712/MyFirstMicroservice/tree/main/src): shared contracts live in `src/BuildingBlocks`, and each service lives under `src/Services`. The assessment's Product Service is implemented here as **Catalog**, the same boundary as that reference, but with Clean Architecture, DDD, and CQRS the way the reference Ordering service is split.

Identity owns accounts and tokens in MySQL. Catalog owns products and stock in MySQL. Ordering owns MongoDB and calls Catalog over HTTP. Reporting owns PostgreSQL and builds its read models from events. No service reads another service's database.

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

## Identity

Identity owns users, roles, password hashes, and refresh tokens. Catalog, Ordering, and Reporting only validate the access tokens it issues. The issuer is `ecommerce-identity` and the audience is `ecommerce-clients`.

`POST /api/v1/auth/register`, `/login`, `/refresh-token`, `/revoke-token`, and `/logout` live on Identity. `GET /api/v1/auth/me` returns the signed-in account.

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

## Ordering

Ordering is the checkout service. It stores orders in MongoDB and never reads the Catalog database.

`POST /api/v1/orders` requires an Identity access token. The customer id is the token `sub` claim. Each line is reserved through Catalog. The unit price on the order is the price Catalog returns from that reservation, not a price from the local projection or the request. If a later line cannot be reserved, earlier reservations are released and the order is stored as Failed.

`POST /api/v1/orders/{id}/confirm` is limited to Admin and InventoryManager. It charges the order through Payment, which is a placeholder that always succeeds, and then commits the reserved stock. `POST /api/v1/orders/{id}/cancel` releases it and is limited to the owning customer or catalog staff. Confirm and cancel check the order status before calling Catalog, and they are safe to retry because Catalog treats a repeated reservation id as the same operation. A failed checkout can still be cancelled so a reservation that survived the first compensation can be released.

Ordering signs in to Identity with the configured service account (`Catalog:ServiceEmail`), which needs `Inventory.Update`. In Development that is the seeded admin. It also consumes `ProductCreated`, `ProductUpdated`, `ProductDeleted`, `ProductPriceChanged`, and `InventoryUpdated` into its own projection. The projection can reject a variant that is already known to be inactive, and it ignores an older aggregate version. Duplicate deliveries are ignored by event id. Failed messages go to `ordering.catalog.dlq`.

Placed, confirmed, and cancelled orders are published to the `ecommerce.ordering` exchange after the Mongo document is saved. A dispatcher retries anything still marked unpublished. MongoDB here is a single node, so the order document itself carries the unpublished event instead of a second-collection transaction.

## Reporting

Reporting is a read model. It subscribes to Catalog and Ordering events and stores them in PostgreSQL. It does not call the other services and it does not write their databases.

`GET /api/v1/reports/sales` totals confirmed orders by currency for a UTC window. `GET /api/v1/reports/inventory` lists current variant stock. `GET /api/v1/reports/orders` lists the latest orders. All three require an Identity token whose role is Admin, ProductManager, InventoryManager, or Viewer.

An older aggregate version is ignored. A newer inventory update is kept when an older product snapshot arrives later. A confirm that arrives before the placed event stays confirmed, and the placed event fills the missing lines. Duplicate deliveries are ignored by event id. Failed messages go to `reporting.catalog.dlq` and `reporting.ordering.dlq`.

## API gateway

Clients call one address. The gateway forwards the path and the `Authorization` header. Each service still checks the Identity token.

| Path | Service |
| --- | --- |
| `/api/v1/auth` | Identity |
| `/api/v1/products`, `/categories`, `/attributes`, `/inventory` | Catalog |
| `/api/v1/orders` | Ordering |
| `/api/v1/reports` | Reporting |
| `/api/v1/payments` | Payment |

Local gateway: http://localhost:8000. Example: `POST http://localhost:8000/api/v1/auth/login`.

## Run

Development-only credentials live in `appsettings.Development.json` and `docker-compose.yml`. Replace `Jwt:SigningKey` and the seed password before any shared environment. The API refuses to start outside Development when the signing key still contains `DEV_ONLY` or when seeding is enabled.

```bash
docker compose up --build
```

- API gateway: http://localhost:8000
- Catalog API: http://localhost:8080/swagger
- Ordering API: http://localhost:8081/swagger
- Reporting API: http://localhost:8082/swagger
- Identity API: http://localhost:8083/swagger
- Payment API: http://localhost:8084/swagger
- Health: http://localhost:8080/health, http://localhost:8081/health, http://localhost:8082/health, http://localhost:8083/health, and http://localhost:8084/health
- RabbitMQ management: http://localhost:15672 (guest / guest)
- Seeded admin: `admin@jewelry.local` / `ChangeMe!Admin1`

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

`src/ECommerce.slnx` contains the API gateway, Identity, Catalog, Ordering, Reporting, and the shared event contracts.

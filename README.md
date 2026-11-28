# Ecommerce (backend)

This is the backend for a jewelry shop. It is a set of ASP.NET Core services. The storefront calls one gateway, and the gateway sends each path to Identity, Catalog, Ordering, Payment, or Reporting.

Storefront repo: [Ecommerce-Frontend](https://github.com/HungThinh1712/Ecommerce-Frontend).

## How it is built

Each service owns its own data. No service opens another service’s database. A change that another service must see goes out as an HTTP call or a RabbitMQ event.

The split follows the checkout work:

- Identity creates users and issues JWT access tokens and refresh tokens.
- Catalog stores products, prices, and stock. Stock changes happen only here.
- Ordering stores the order. When a customer places an order, Ordering asks Catalog to reserve stock and uses the price from that response. The price in the request body is not used.
- Payment records a charge for an `orderId`. The same `orderId` returns the same receipt.
- Reporting builds its own read tables from events. It does not write Catalog or Ordering data.

Identity, Catalog, Ordering, and Reporting use the same layer order: **Api → Application → Domain**, and **Infrastructure** implements the ports from Application. Payment is one project (`Payment.Api`) because it has no database and no payment provider yet. The gateway is also one project. It only routes HTTP.

Commands and queries go through MediatR. FluentValidation runs on that pipeline. Catalog product writes use a `Version` column. The client sends that version in `If-Match`. A stale version returns **412**.

## Technology stack

| Layer | What the projects use |
| --- | --- |
| Runtime | .NET 10 (`net10.0`) |
| HTTP APIs | ASP.NET Core, Swashbuckle 7.2.0 (Swagger in Development) |
| Application | MediatR 12.5.0, FluentValidation 11.11.0 |
| Auth | JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.12). Identity uses `Microsoft.Extensions.Identity.Core` only for `PasswordHasher`. |
| Logging | Serilog.AspNetCore 9.0.0 |
| Gateway | YARP 2.3.0 |
| Messaging | RabbitMQ.Client 7.1.2 |
| Catalog and Identity data | MySQL 8.4, EF Core, `Microting.EntityFrameworkCore.MySql` 10.0.14 |
| Catalog cache | Redis 7, `StackExchange.Redis` 2.8.31 |
| Ordering data | MongoDB 7, `MongoDB.Driver` 3.5.0 |
| Reporting data | PostgreSQL 16, `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.0 |
| Payment data | `ConcurrentDictionary` in the Payment process |
| Run | Docker Compose |

Shared code is in `src/BuildingBlocks`:

- `EventBus.Messages` holds the integration events: `ProductCreated`, `ProductUpdated`, `ProductDeleted`, `ProductPriceChanged`, `InventoryUpdated`, `OrderPlaced`, `OrderConfirmed`, `OrderCancelled`.
- `Api.Http` writes problem+json errors with `type`, `title`, `status`, `detail`, `service`, a numeric `code`, and `correlationId`.

Service code ranges in that error body: Catalog `1_000_000`, Identity `2_000_000`, Ordering `3_000_000`, Reporting `4_000_000`, Payment `5_000_000`.

## Database design

### Identity (MySQL database `identity`)

| Table | Role |
| --- | --- |
| `Users` | Id, unique email, password hash, display name, status, lockout end, created and updated times |
| `UserRoles` | One row per user and role. Key is `(UserId, Role)` |
| `RefreshTokens` | SHA-256 token hash (unique), family id, user id, expiry, revoke fields, replaced-by hash |

Roles in code: `Admin`, `ProductManager`, `InventoryManager`, `Viewer`, `Customer`. Register always creates a `Customer`. The seed user is an `Admin` when `Seed:Enabled` is true.

### Catalog (MySQL database `catalog`)

| Table | Role |
| --- | --- |
| `Categories` | Name, unique slug, optional parent, version, soft delete (`DeletedAt`) |
| `ProductAttributeDefinitions` | Attribute name and code on a category. Unique `(CategoryId, Code)` |
| `Products` | Name, unique slug, description, `MetadataJson`, status, version, category id, soft delete |
| `ProductVariants` | SKU (unique), name, `PriceAmount`, `PriceCurrency` |
| `Inventories` | One row per variant (`VariantId` unique). `Quantity`, `ReservedQuantity`, version. Available is `Quantity - ReservedQuantity` and is not stored |
| `ProductImages` | URL (max 2048) and alt text. The API stores a URL. It does not upload a file |
| `ProductAttributeValues` | Value for one product and one definition. Unique `(ProductId, DefinitionId)` |
| `StockReservations` | Variant, status (`Active`, `Released`, `Committed`) |
| `OutboxMessages` | Event id (unique), type, JSON payload, status, retry fields. Written in the same MySQL transaction as the product change, then published to RabbitMQ |

Product status values: `Draft`, `Active`, `Inactive`, `Archived`.

Migration `SeedJewelry` inserts four categories (Rings, Necklaces, Earrings, Bracelets) and nine products with one variant, stock, and an image URL each. Redis is not the database. It caches product and category reads for 5 minutes (products) and 10 minutes (categories). Stock reservation is not cached.

### Ordering (MongoDB database `ordering`)

| Collection | Role |
| --- | --- |
| `orders` | Order document: customer id, status, currency, total, lines, and events not yet published |
| `catalogProducts` | Copy of catalog products from RabbitMQ, so Ordering can reject a known inactive variant before it calls Catalog |
| `inbox` | Event ids already handled |

Order status values: `Pending`, `Placed`, `Confirmed`, `Cancelled`, `Failed`. An order must have 1 to 20 lines, each variant once, and one currency.

### Reporting (PostgreSQL database `reporting`)

| Table | Role |
| --- | --- |
| `catalog_items` | Product id, name, status |
| `catalog_variants` | Variant id, sku, amount, currency, `IsActive`, `Quantity`, `ReservedQuantity`, inventory version |
| `sales` | One row per order id, with status, total, currency, and timestamps |
| `sale_lines` | Key `(OrderId, VariantId)`, sku, product name, unit price |
| `inbox` | Event id already applied, so the same event is not applied twice |

### Payment

No database. `PaymentStore` keeps `PaymentReceipt` values in memory, keyed by `orderId`. A new charge is stored as status `Succeeded`.

## Services and ports

`docker compose up --build` publishes these host ports:

| Process | Host port | What it is |
| --- | --- | --- |
| gateway | 8000 | YARP. Paths below |
| catalog.api | 8080 | Catalog |
| ordering.api | 8081 | Ordering |
| reporting.api | 8082 | Reporting |
| identity.api | 8083 | Identity |
| payment.api | 8084 | Payment |
| identitydb | 3307 | MySQL |
| catalogdb | 3308 | MySQL |
| redis | 6381 | Redis |
| rabbitmq | 5672 and 15672 | AMQP and management UI |
| orderdb | 27017 | MongoDB |
| reportingdb | 5433 | PostgreSQL |

Gateway routes:

| Path prefix | Service |
| --- | --- |
| `/api/v1/auth` | Identity |
| `/api/v1/products`, `/categories`, `/attributes`, `/inventory` | Catalog |
| `/api/v1/orders` | Ordering |
| `/api/v1/reports` | Reporting |
| `/api/v1/payments` | Payment |

The gateway forwards headers, including `Authorization`. It does not check the JWT. Each API checks it, except public catalog reads.

Public reads: `GET /api/v1/products`, `GET /api/v1/products/{id}`, `GET /api/v1/categories`, `GET /api/v1/categories/{id}`. Without a staff token, the product list and product detail return `Active` products only. Staff roles are `Admin`, `ProductManager`, `InventoryManager`, and `Viewer`.

Confirm order (`POST /api/v1/orders/{id}/confirm`) allows `Admin` and `InventoryManager` only. Report routes allow those four staff roles. A customer can place, read, and cancel their own order. `Admin`, `InventoryManager`, and `ProductManager` can also read an order.

Access tokens last 15 minutes and refresh tokens last 7 days unless `Jwt:AccessTokenMinutes` or `Jwt:RefreshTokenDays` is changed. Refresh tokens are stored as a hash, rotated, and tied to a family id.

```mermaid
flowchart LR
  Client["Next.js storefront"]
  GW["ApiGateway"]
  Client --> GW
  GW --> ID["Identity"]
  GW --> CAT["Catalog"]
  GW --> ORD["Ordering"]
  GW --> PAY["Payment"]
  GW --> REP["Reporting"]
  ID --- IDDB[(MySQL)]
  CAT --- CATDB[(MySQL)]
  CAT --- REDIS[(Redis)]
  ORD --- MONGO[(MongoDB)]
  REP --- PG[(PostgreSQL)]
  CAT -.-> RMQ[["RabbitMQ"]]
  ORD -.-> RMQ
  RMQ -.-> ORD
  RMQ -.-> REP
```

## Checkout

```mermaid
sequenceDiagram
  actor User
  participant GW as ApiGateway
  participant ORD as Ordering
  participant CAT as Catalog
  participant PAY as Payment
  User->>GW: POST /api/v1/orders
  GW->>ORD: place order
  ORD->>CAT: reserve stock
  CAT-->>ORD: unit price and reservation id
  ORD-->>User: status Placed
  User->>GW: POST confirm as Admin or InventoryManager
  GW->>ORD: confirm
  ORD->>PAY: charge orderId
  ORD->>CAT: commit each reservation
  ORD-->>User: status Confirmed
```

Cancel (`POST /api/v1/orders/{id}/cancel`) releases each reservation in Catalog, then marks the order `Cancelled`. It runs for `Placed`, `Pending`, and `Failed`. A `Confirmed` order is rejected. Cancel does not call Payment.

Ordering signs in to Identity with `Catalog:ServiceEmail` and `Catalog:ServicePassword` before it calls Catalog or Payment. In Compose and in `appsettings.Development.json`, that account is the seed admin.

## Run with Docker

```bash
docker compose up --build
```

Images: `mysql:8.4`, `redis:7-alpine`, `mongo:7`, `postgres:16-alpine`, `rabbitmq:3.13-management-alpine`, plus the Dockerfiles under each `*.Api` project.

Compose sets `ASPNETCORE_ENVIRONMENT` to `Development`, so each API turns on Swagger (`/swagger`) and `/health`. The gateway has `/health` and no Swagger. Migrations run on startup when `Database:ApplyMigrations` is `true`. Compose sets that for Identity, Catalog, and Reporting.

Seed admin (Identity, only while `Seed:Enabled` is true, which Compose and Development settings turn on):

- Email: `admin@jewelry.local`
- Password: `ChangeMe!Admin1`

`Jwt:SigningKey` in these files is `DEV_ONLY_catalog_signing_key_change_me_32b`. The APIs refuse to start outside Development if that value still contains `DEV_ONLY`, or if `Seed:Enabled` is true. The key must be at least 32 bytes. Replace the key and the seed password before you share the environment.

Call the APIs through `http://localhost:8000`.

## Environment variables

Compose passes configuration as environment variables. The same keys exist in each service `appsettings.json`. Empty secrets in `appsettings.json` are filled by `appsettings.Development.json` when you run on the host in Development.

Shared by the five APIs (the gateway does not use JWT settings):

| Variable | Compose / Development value |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Development` |
| `ASPNETCORE_URLS` | `http://+:8080` inside the container |
| `Jwt__Issuer` | `ecommerce-identity` |
| `Jwt__Audience` | `ecommerce-clients` (Catalog Compose does not set it; `appsettings.json` does) |
| `Jwt__SigningKey` | `DEV_ONLY_catalog_signing_key_change_me_32b` |

Identity:

| Variable | Value in Compose |
| --- | --- |
| `ConnectionStrings__IdentityDb` | `Server=identitydb;Port=3306;Database=identity;User=identity;Password=identity_dev_password;` |
| `Database__ApplyMigrations` | `true` |
| `Seed__Enabled` | `true` |
| `Seed__AdminEmail` | `admin@jewelry.local` |
| `Seed__AdminPassword` | `ChangeMe!Admin1` |

`Jwt:AccessTokenMinutes` defaults to 15 and `Jwt:RefreshTokenDays` defaults to 7. Compose does not override them.

Catalog:

| Variable | Value in Compose |
| --- | --- |
| `ConnectionStrings__CatalogDb` | `Server=catalogdb;Port=3306;Database=catalog;User=catalog;Password=catalog_dev_password;` |
| `ConnectionStrings__Redis` | `redis:6379,abortConnect=false` |
| `RabbitMq__Host` | `rabbitmq` |
| `RabbitMq__User` / `RabbitMq__Password` | `guest` / `guest` |
| `Database__ApplyMigrations` | `true` |

RabbitMQ port defaults to `5672`. Catalog exchange defaults to `ecommerce.catalog`, dead-letter exchange `ecommerce.catalog.dlx`.

Ordering:

| Variable | Value in Compose |
| --- | --- |
| `ConnectionStrings__OrderingDb` | `mongodb://orderdb:27017` |
| `Mongo__Database` | `ordering` |
| `Catalog__BaseUrl` | `http://catalog.api:8080` |
| `Catalog__IdentityBaseUrl` | `http://identity.api:8080` |
| `Catalog__ServiceEmail` | `admin@jewelry.local` |
| `Catalog__ServicePassword` | `ChangeMe!Admin1` |
| `Payment__BaseUrl` | `http://payment.api:8080` |
| `RabbitMq__Host` | `rabbitmq` |
| `RabbitMq__User` / `RabbitMq__Password` | `guest` / `guest` |

Ordering also reads `RabbitMq:CatalogExchange` (`ecommerce.catalog`), `RabbitMq:OrderingExchange` (`ecommerce.ordering`), and `RabbitMq:DeadLetterExchange` (`ecommerce.ordering.dlx`).

Reporting:

| Variable | Value in Compose |
| --- | --- |
| `ConnectionStrings__ReportingDb` | `Host=reportingdb;Port=5432;Database=reporting;Username=reporting;Password=reporting_dev_password` |
| `Database__ApplyMigrations` | `true` |
| `RabbitMq__Host` | `rabbitmq` |
| `RabbitMq__User` / `RabbitMq__Password` | `guest` / `guest` |

Reporting dead-letter exchange default is `ecommerce.reporting.dlx`.

Payment has no connection string. It only needs the JWT settings above.

Gateway destinations in Compose:

| Variable | Value |
| --- | --- |
| `ReverseProxy__Clusters__identity__Destinations__primary__Address` | `http://identity.api:8080` |
| `ReverseProxy__Clusters__catalog__Destinations__primary__Address` | `http://catalog.api:8080` |
| `ReverseProxy__Clusters__ordering__Destinations__primary__Address` | `http://ordering.api:8080` |
| `ReverseProxy__Clusters__reporting__Destinations__primary__Address` | `http://reporting.api:8080` |
| `ReverseProxy__Clusters__payment__Destinations__primary__Address` | `http://payment.api:8080` |

Database containers use `MYSQL_DATABASE`, `MYSQL_USER`, `MYSQL_PASSWORD`, `MYSQL_ROOT_PASSWORD` (`root_dev_password` on both MySQL containers), and `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`.

If you run an API on the host with `dotnet run` while Compose only runs the databases, the host ports in `appsettings.json` do not all match Compose. Identity MySQL (`localhost:3307`) and Mongo (`localhost:27017`) match. Catalog MySQL in `appsettings.json` is port `3306`, but Compose publishes `3308`. Redis in `appsettings.json` is `localhost:6379`, but Compose publishes `6381`. Reporting Postgres in `appsettings.json` is port `5432`, but Compose publishes `5433`. Inside Compose those internal ports are correct, so `docker compose up` does not need those edits.

## Postman

Import both files:

- `postman/Ecommerce.local.postman_collection.json` (collection name: Ecommerce Product Management)
- `postman/Ecommerce.local.postman_environment.json` (environment name: Ecommerce Local Gateway)

Select the environment. `baseUrl` is `http://localhost:8000`. `adminEmail` and `adminPassword` match the seed admin. Run **Login admin** first. The test script stores `accessToken` and `refreshToken`. Later requests reuse ids from create calls (`categoryId`, `productId`, `productVersion`, `variantId`, `reservationId`, `orderId`).

Requests in the collection:

| Folder | Requests |
| --- | --- |
| Identity | Login admin, Me |
| Catalog - Categories | Create category, List categories |
| Catalog - Products | Create product, Get product, Publish product Active, List products (public Active), Add image URL |
| Catalog - Inventory | Reserve stock, Release reservation |
| Ordering | Place order, Get order, Confirm order |
| Reporting | Sales report, Inventory report |

These routes exist in the APIs and are not in the collection: register, refresh-token, revoke-token, logout, category update and delete, product update and delete, variant update and delete, attribute routes, commit reservation, cancel order, `GET /api/v1/reports/orders`, and `POST` / `GET` on `/api/v1/payments`. Payment is called by Ordering during confirm, with the service account token.

## Limitations

- Payment is memory only. A restart drops every receipt. The stored status is always `Succeeded`. There is no card provider, no decline, and no refund method.
- Confirm charges Payment first, then commits each reservation one by one. If a later commit fails, the code does not refund the charge or roll back commits that already succeeded.
- Cancel does not call Payment, and a confirmed order cannot be cancelled.
- Ordering calls Catalog and Payment with the seed admin email and password. That account has every permission.
- Reporting updates when events arrive. A report can lag behind Catalog and Ordering until RabbitMQ delivers the event.
- The gateway does not reject a missing or bad token. The downstream API does.
- Product images are URLs. There is no file storage.
- RabbitMQ in Compose uses the `guest` user. MySQL, Postgres, Mongo, and JWT values in the repo are development values.
- There is no test project in this repo.
- The Postman collection covers the main shop flow only. It does not cover every controller action.

## Possible next steps

These are not implemented. They follow from the limits above.

- Save payments in a database and call a real payment provider, including a failed charge.
- If stock commit fails after a successful charge, call a refund or release the reservations that were already committed.
- Allow a confirmed order to be cancelled only when Payment can refund it.
- Give Ordering its own user, with only the calls it needs, instead of the seed admin password.
- Add tests for reserve, place, confirm, cancel, and the case where confirm fails halfway.
- Add the missing requests to the Postman collection, including `If-Match` on catalog updates.
- Point `appsettings.json` at the Compose host ports (`3308`, `6381`, `5433`) so a host-run API matches the published databases.

## Repo layout

```text
src/
  BuildingBlocks/
    Api.Http/
    EventBus.Messages/
  Services/
    ApiGateway/ApiGateway.Api/
    Identity/{Domain,Application,Infrastructure,Api}/
    Catalog/{Domain,Application,Infrastructure,Api}/
    Ordering/{Domain,Application,Infrastructure,Api}/
    Payment/Payment.Api/
    Reporting/{Domain,Application,Infrastructure,Api}/
  ECommerce.slnx
postman/
  Ecommerce.local.postman_collection.json
  Ecommerce.local.postman_environment.json
docker-compose.yml
```

## Short check

1. `POST /api/v1/auth/login` with the seed admin.
2. Send `Authorization: Bearer {accessToken}`.
3. `GET /api/v1/products` returns the seeded `Active` products.
4. `POST /api/v1/orders` with `{ "lines": [{ "variantId", "quantity" }] }`.
5. Confirm with an Admin or InventoryManager token. That calls Payment and commits stock. Reporting then receives the order event.

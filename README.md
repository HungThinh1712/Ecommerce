# Ecommerce (backend)

ASP.NET Core microservices for a jewelry shop. Each service owns its data store. The browser hits one gateway; that gateway routes to Identity, Catalog, Ordering, Payment, and Reporting.

Storefront repo: [Ecommerce-Frontend](https://github.com/HungThinh1712/Ecommerce-Frontend).

## Technology stack

| Layer | Choice |
| --- | --- |
| Runtime | .NET 10 (`net10.0`) |
| Style | Clean Architecture + DDD aggregates + CQRS (MediatR) |
| Validation | FluentValidation on MediatR pipeline |
| Auth | JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`) |
| API docs | Swashbuckle / OpenAPI |
| Logging | Serilog |
| Gateway | YARP reverse proxy |
| Messaging | RabbitMQ (`RabbitMQ.Client`) |
| Catalog / Identity DB | MySQL 8.4 via EF Core (`Microting.EntityFrameworkCore.MySql`) |
| Catalog cache | Redis (`StackExchange.Redis`) |
| Ordering DB | MongoDB (`MongoDB.Driver`) |
| Reporting DB | PostgreSQL 16 (`Npgsql.EntityFrameworkCore.PostgreSQL`) |
| Payment store | In-memory (dev stand-in, no external PSP yet) |
| Containers | Docker Compose |

Shared code lives under `src/BuildingBlocks`:

- `EventBus.Messages` - product and order integration events
- `Api.Http` - problem+json errors, correlation id, service error codes

## Services and stores

| Service | Responsibility | Persistence / infra |
| --- | --- | --- |
| **ApiGateway** | Single entry URL, path-based routing, forwards `Authorization` | YARP only |
| **Identity** | Register, login, refresh-token rotation, roles / permissions | MySQL + `PasswordHasher` from ASP.NET Identity Core |
| **Catalog** | Categories, products, variants, images, stock reservations | MySQL + Redis read cache + RabbitMQ outbox |
| **Ordering** | Place / confirm / cancel orders; reserves stock over HTTP | MongoDB + RabbitMQ consumers / publishers |
| **Payment** | Charge by `orderId` (idempotent replay) | In-memory dictionary |
| **Reporting** | Sales totals, inventory rows, recent orders | PostgreSQL fed by RabbitMQ events |

Hard rule: no service reads another service’s database. Sync work goes through HTTP or events.

## Architecture diagram

Ports are left out of the picture on purpose. Wire them up in Compose / env files when you run locally.

```mermaid
flowchart LR
  Client["Next.js storefront"]
  GW["ApiGateway\nYARP"]

  Client --> GW

  GW --> ID["Identity\nJWT issuer"]
  GW --> CAT["Catalog\nEF Core + Redis"]
  GW --> ORD["Ordering\nMongoDB"]
  GW --> PAY["Payment\nin-memory"]
  GW --> REP["Reporting\nEF Core + Npgsql"]

  ID --- IDDB[(MySQL)]
  CAT --- CATDB[(MySQL)]
  CAT --- REDIS[(Redis)]
  ORD --- MONGO[(MongoDB)]
  REP --- PG[(PostgreSQL)]

  CAT -. outbox publish .-> RMQ[["RabbitMQ"]]
  ORD -. publish / consume .-> RMQ
  RMQ -. catalog + order events .-> ORD
  RMQ -. catalog + order events .-> REP
```

## Service layers

Most domain services follow the same inward dependency flow: **Api -> Application -> Domain**, with **Infrastructure** plugging into Application ports from the outside.

```mermaid
flowchart TB
  API["*.Api\nHTTP, JWT, Swagger, Serilog"]
  APP["*.Application\nMediatR + FluentValidation"]
  DOM["*.Domain\nentities / rules"]
  INF["*.Infrastructure\nDB, cache, messaging, HTTP clients"]

  API --> APP
  APP --> DOM
  INF --> APP
  API --> INF
```

### Identity

Projects: `Identity.Domain`, `Identity.Application`, `Identity.Infrastructure`, `Identity.Api`

| Layer | What lives there |
| --- | --- |
| Domain | `User`, `RefreshToken`, roles, email value object |
| Application | register / login / refresh / revoke / logout / me via MediatR |
| Infrastructure | EF Core MySQL, row locks for token rotation, seed admin |
| Api | `AuthController`, JWT factory, current-user accessor |

Uses `Microsoft.Extensions.Identity.Core` only for `PasswordHasher`. Refresh tokens are hashed (SHA-256), rotated, and checked for family reuse.

### Catalog

Projects: `Catalog.Domain`, `Catalog.Application`, `Catalog.Infrastructure`, `Catalog.Api`

```mermaid
flowchart TB
  API["Catalog.Api"]
  APP["Catalog.Application"]
  DOM["Catalog.Domain\nProduct, Category, Inventory"]
  INF["Catalog.Infrastructure\nEF Core MySQL, Redis, outbox"]

  API --> APP
  APP --> DOM
  INF --> APP
  API --> INF
```

- **MediatR** - commands change aggregates; queries read projections
- **EF Core + MySQL** - products, variants, inventories, outbox together
- **Redis** - cache-aside for product list/detail and categories (not reservations)
- **Outbox + RabbitMQ** - product change and outbox row share one MySQL transaction
- **Concurrency** - product `Version` + `If-Match`; stale -> **412**
- **Stock** - reservation only if free qty covers the request; else **409**

### Ordering

Projects: `Ordering.Domain`, `Ordering.Application`, `Ordering.Infrastructure`, `Ordering.Api`

| Layer | What lives there |
| --- | --- |
| Domain | order aggregate, line items, order status rules |
| Application | place / confirm / cancel / get order handlers |
| Infrastructure | MongoDB.Driver documents, RabbitMQ consumers, HTTP clients to Catalog / Payment / Identity |
| Api | order controllers, JWT policies |

Checkout price comes from Catalog’s reservation response, not from the browser payload. Ordering also keeps a Mongo catalog projection from RabbitMQ events so it can reject known-inactive variants early.

### Reporting

Projects: `Reporting.Domain`, `Reporting.Application`, `Reporting.Infrastructure`, `Reporting.Api`

| Layer | What lives there |
| --- | --- |
| Domain | report models / read-side entities |
| Application | sales, inventory, and order-list queries (MediatR) |
| Infrastructure | EF Core + Npgsql (PostgreSQL), RabbitMQ consumers that upsert read models |
| Api | report endpoints behind staff JWT roles |

Reporting never writes Catalog or Ordering databases. It only builds its own PostgreSQL views from events.

### Payment

Single project: `Payment.Api` (handlers live next to the API)

- MediatR `ChargePaymentCommand` + FluentValidation
- JWT Bearer on the API
- In-memory `PaymentStore` keyed by `orderId` (first charge creates a receipt; same `orderId` replays the same result)
- No Domain / Infrastructure split yet because there is no real PSP or durable store

### ApiGateway

Single project: `ApiGateway.Api`

- **YARP** reverse proxy
- Path clusters for Identity, Catalog, Ordering, Reporting, Payment
- Forwards headers such as `Authorization`
- No business database and no MediatR commands

## Checkout sequence

```mermaid
sequenceDiagram
  actor User
  participant GW as ApiGateway
  participant ORD as Ordering
  participant CAT as Catalog
  participant PAY as Payment

  User->>GW: POST /api/v1/orders JWT
  GW->>ORD: place order
  ORD->>CAT: HTTP reserve stock
  CAT-->>ORD: unit price + reservation id
  ORD-->>User: status Placed Mongo doc

  User->>GW: POST confirm Admin or InventoryManager
  GW->>ORD: confirm
  ORD->>PAY: charge orderId
  ORD->>CAT: commit reservation
  ORD-->>User: status Confirmed
```

Ordering also keeps a Mongo projection of catalog variants from RabbitMQ (`ProductCreated`, `ProductUpdated`, `InventoryUpdated`, and related events). Confirm/cancel call Catalog over HTTP so price and stock stay authoritative there.

## JWT and roles

Identity issues access tokens (short-lived) and refresh tokens (hashed, rotated, family reuse detection). Claims include `sub`, `email`, `role`, and `permission`.

Roles used across the APIs: `Admin`, `ProductManager`, `InventoryManager`, `Viewer`, `Customer`.

Anonymous callers can list **Active** products only. Confirming an order needs `Admin` or `InventoryManager`. Reporting endpoints need a staff role with a valid Bearer token.

## Gateway path map

| Prefix | Downstream service |
| --- | --- |
| `/api/v1/auth` | Identity |
| `/api/v1/products`, `/categories`, `/attributes`, `/inventory` | Catalog |
| `/api/v1/orders` | Ordering |
| `/api/v1/reports` | Reporting |
| `/api/v1/payments` | Payment |

Errors use a shared problem+json shape (`type`, `title`, `status`, `detail`, `service`, numeric `code`, `correlationId`). Service code ranges: Catalog `1_000_000`, Identity `2_000_000`, Ordering `3_000_000`, Reporting `4_000_000`, Payment `5_000_000`.

## Run with Docker

```bash
docker compose up --build
```

Compose images in use: `mysql:8.4`, `redis:7-alpine`, `mongo:7`, `postgres:16-alpine`, `rabbitmq:3.13-management-alpine`, plus the .NET service Dockerfiles under each `*.Api` project.

After the stack is healthy, hit the gateway base URL from `docker-compose.yml` (YARP maps `/api/v1/...` to the five APIs). Each API also exposes Swagger and `/health` when you open that service directly.

Local seed admin (Identity):

- Email: `admin@jewelry.local`
- Password: `ChangeMe!Admin1`

Replace `Jwt:SigningKey` and the seed password before any shared environment. Migrations apply on startup when `Database:ApplyMigrations` is true.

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
```

## Smoke path

1. Login against `/api/v1/auth/login`.
2. Send `Authorization: Bearer {accessToken}`.
3. `GET /api/v1/products` - Active catalog rows.
4. `POST /api/v1/orders` with `{ "lines": [{ "variantId", "quantity" }] }`.
5. Confirm with an Admin (or InventoryManager) token when you want payment + stock commit.

That walks the main path: JWT -> Catalog stock -> Mongo order -> Payment -> Reporting events.

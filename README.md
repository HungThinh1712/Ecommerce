# Ecommerce (backend)

This repo is the API side of a jewelry shop. Shoppers browse products, place orders, and pay through one gateway. Behind that gateway, each job sits in its own service with its own database.

The storefront lives in a separate repo: [Ecommerce-Frontend](https://github.com/HungThinh1712/Ecommerce-Frontend).

## What you get

| Service | Job | Database |
| --- | --- | --- |
| **Identity** | Sign up, login, refresh tokens | MySQL |
| **Catalog** | Products, categories, stock | MySQL (+ Redis cache) |
| **Ordering** | Checkout and order status | MongoDB |
| **Payment** | Charge an order (simple stand-in for now) | In memory |
| **Reporting** | Sales and stock reports | PostgreSQL |
| **ApiGateway** | One public URL for the browser | — |

Services talk with HTTP when they need a direct answer (for example Ordering asks Catalog to reserve stock). They also publish events on RabbitMQ so other services can keep their own copy of the data up to date.

## Big picture

```mermaid
flowchart LR
  Browser["Browser / Next.js shop"]
  GW["API Gateway\n:8000"]

  Browser --> GW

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

  CAT -. events .-> RMQ[["RabbitMQ"]]
  ORD -. events .-> RMQ
  RMQ -. subscribe .-> ORD
  RMQ -. subscribe .-> REP
```

A few rules that keep the system tidy:

- No service opens another service’s database.
- Catalog is the source of truth for price and stock at checkout.
- Ordering stores the order document in MongoDB after Catalog accepts the reservation.
- Reporting only listens to events. It never writes Catalog or Ordering data.

## Catalog inside

Catalog follows Clean Architecture. Domain rules sit in the middle. The API and database adapters sit on the outside.

```mermaid
flowchart TB
  API["Catalog.Api\nHTTP, JWT, Swagger"]
  APP["Catalog.Application\ncommands and queries"]
  DOM["Catalog.Domain\nentities and rules"]
  INF["Catalog.Infrastructure\nMySQL, Redis, outbox, RabbitMQ"]

  API --> APP
  APP --> DOM
  INF --> APP
  API --> INF
```

Useful habits in Catalog:

- Commands change data. Queries read it (CQRS in one process).
- Product updates use a version number and `If-Match`. An old version comes back as **412**.
- Stock reservation updates reserved quantity only when enough free stock remains. If not, you get **409**.
- Product changes go into an outbox table in the same MySQL transaction, then a worker sends them to RabbitMQ.

## How a checkout moves

```mermaid
sequenceDiagram
  actor User
  participant GW as Gateway
  participant ORD as Ordering
  participant CAT as Catalog
  participant PAY as Payment

  User->>GW: POST /api/v1/orders
  GW->>ORD: place order
  ORD->>CAT: reserve stock
  CAT-->>ORD: price + reservation id
  ORD-->>User: order Placed

  User->>GW: POST /orders/{id}/confirm
  Note over User,GW: Admin or InventoryManager
  GW->>ORD: confirm
  ORD->>PAY: charge
  ORD->>CAT: commit reservation
  ORD-->>User: order Confirmed
```

## Gateway routes

Local gateway: [http://localhost:8000](http://localhost:8000)

| Path starts with | Goes to |
| --- | --- |
| `/api/v1/auth` | Identity |
| `/api/v1/products`, `/categories`, `/inventory` | Catalog |
| `/api/v1/orders` | Ordering |
| `/api/v1/reports` | Reporting |
| `/api/v1/payments` | Payment |

## Run it

You need Docker Desktop.

```bash
docker compose up --build
```

Then open:

- Gateway: http://localhost:8000
- Catalog Swagger: http://localhost:8080/swagger
- Ordering Swagger: http://localhost:8081/swagger
- Reporting Swagger: http://localhost:8082/swagger
- Identity Swagger: http://localhost:8083/swagger
- Payment Swagger: http://localhost:8084/swagger
- RabbitMQ UI: http://localhost:15672 (`guest` / `guest`)

Seeded admin for local work:

- Email: `admin@jewelry.local`
- Password: `ChangeMe!Admin1`

Host ports on this machine may differ when something else already uses 3306, 5432, or 6379. The compose file maps Catalog MySQL to **3308**, Reporting Postgres to **5433**, and Redis to **6381**.

Dev secrets live in `appsettings.Development.json` and `docker-compose.yml`. Change the JWT signing key and the seed password before you share the stack with anyone else.

## Folder layout

```text
src/
  BuildingBlocks/     shared HTTP helpers and event contracts
  Services/
    ApiGateway/
    Identity/
    Catalog/          Domain, Application, Infrastructure, Api
    Ordering/
    Payment/
    Reporting/
```

Solution file: `src/ECommerce.slnx`.

## Quick smoke test

1. `POST /api/v1/auth/login` with the seed admin.
2. Put the access token in `Authorization: Bearer …`.
3. `GET /api/v1/products` should list Active items.
4. `POST /api/v1/orders` with one or more `variantId` lines.
5. Confirm the order if your user is Admin or InventoryManager.

That is enough to see the main path from login to a confirmed order.

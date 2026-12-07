# Unified Retail Checkout — Rede Meridiano

Omnichannel sales experience in physical stores (**POS Counter**) and on the web (**Web Storefront**) for the fictional retailer **Rede Meridiano**, sharing catalog, pricing rules, discounts, per-channel availability, and stock reservation in a single domain API.

## Why This Project and These Technologies

Reusing the same business rules across different interfaces is a classic case for demonstrating **domain centralization** and **separation of concerns**:

- **C# / .NET 10 + Entity Framework Core + PostgreSQL (`src/UnifiedCheckout.Api`):** Enforces all commercial invariants in a single place (`PricingEngine` and `CheckoutService`). Prevents the counter and e-commerce from arriving at incompatible prices, discounts, or stock balances, using optimistic concurrency control (`Version`) on `StoreInventory`. Includes an `InMemory` fallback for fast local execution and automated tests.
- **React + TypeScript + React Hooks + React Query (`src/web`):** Demonstrates composing distinct flows (**Web Storefront** for the consumer and **POS Counter** for the clerk, plus an **Orders & Reconciliation** panel) consuming the same REST contract and keeping state synchronized via `@tanstack/react-query`.
- **Node.js + Express + TypeScript (`src/channel-adapter`):** Acts strictly as an **optional channel adapter** (*Anti-Corruption Layer*) to translate legacy POS terminal payloads (`terminal_id`, `sku_code`, `qty`) into the .NET API's canonical contract—without duplicating pricing or inventory rules and without acting as a mandatory layer.
- **Docker Compose & GitHub Actions:** Full orchestration with PostgreSQL 16 and a CI pipeline validating .NET build/tests, the Express adapter, and the React/TypeScript build.

## Implemented Features

- **MVP:** Complete purchases through `Web` and `Pos` channels using the exact same API, volume discount rules (`3+ units = 10% OFF`), and coupons (`MERIDIANO10`, `BEMVINDO15`, `VIP20`).
- **Multiple stores and per-channel availability:** Stores `SP-PAULISTA`, `BH-SAVASSI`, and `WEB-CD` with `WebEnabled` and `PosEnabled` flags per SKU.
- **Fictional returns:** `POST /api/checkout/orders/{id}/return` restores the balance at the origin store and calculates a proportional refund.
- **Concurrent sales reconciliation:** Version control on `StoreInventory`, conflict logging (`CONCURRENCY_CONFLICT`), and a consolidated dashboard at `GET /api/checkout/reconciliation`.

## Repository Structure

```text
unified-retail-checkout/
├── src/
│   ├── UnifiedCheckout.Api/   # .NET 10 API, Domain, EF Core (PostgreSQL / InMemory)
│   ├── channel-adapter/       # Optional Express/TS adapter for legacy POS
│   └── web/                   # React + TypeScript + React Query frontend
├── tests/
│   └── UnifiedCheckout.Tests/ # xUnit tests (pricing invariants, contention, returns)
├── docs/
│   ├── architecture.md        # Mermaid component and contention diagrams
│   ├── adr/001-centralized-domain-invariants.md
│   ├── trade-offs.md
│   └── evolution.md
├── samples/omnichannel-seed.json
├── docker-compose.yml
└── .github/workflows/ci.yml
```

## How to Run Locally

### Option 1: Docker Compose (with PostgreSQL 16)

```bash
cp .env.example .env
docker compose up --build
```

Available services:
- **Web & POS Frontend:** http://localhost:5173
- **.NET 10 API:** http://localhost:5080 (`/health`, `/api/stores`, `/api/catalog`)
- **Optional POS Adapter:** http://localhost:4000 (`/health`, `/adapter/pos-checkout`)
- **PostgreSQL:** `localhost:5432`

### Option 2: Manual Execution (without Docker, with EF Core InMemory)

1. **Start the .NET 10 API:**
   ```bash
   cd src/UnifiedCheckout.Api
   dotnet run --urls http://localhost:5080
   ```
2. **(Optional) Start the Node.js/Express adapter:**
   ```bash
   cd src/channel-adapter
   npm install
   UNIFIED_API_URL=http://localhost:5080 npm run dev
   ```
3. **Start the React frontend:**
   ```bash
   cd src/web
   npm install
   npm run dev
   ```
4. **Run the .NET test suite:**
   ```bash
   dotnet test UnifiedRetailCheckout.slnx
   ```

## Additional Documentation

- [Architecture and Diagrams](docs/architecture.md)
- [ADR 001 — Centralized Domain Invariants](docs/adr/001-centralized-domain-invariants.md)
- [Trade-offs](docs/trade-offs.md)
- [Evolution](docs/evolution.md)

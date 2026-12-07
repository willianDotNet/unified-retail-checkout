# Architecture — Rede Meridiano (`unified-retail-checkout`)

The system centralizes all commercial invariants (catalog, pricing, discount rules, per-channel availability, and stock reservation) in the **.NET 10 API (`UnifiedCheckout.Api`)**, while two distinct flows in the **React + TypeScript + React Query** frontend (`Web Storefront` and `POS Counter`) and an optional **Node.js/Express** adapter (`channel-adapter`) consume the exact same canonical contract.

## Component Overview

```mermaid
flowchart LR
    WEB["React Web Storefront<br/>(Channel: Web)"]
    POS["React POS Counter<br/>(Channel: Pos)"]
    LEGACY["Legacy POS Terminal<br/>(Proprietary payload)"]
    ADAPTER["channel-adapter<br/>(Node.js + Express + TS)<br/>Optional Adapter"]
    API["UnifiedCheckout.Api<br/>(.NET 10 + EF Core)<br/>PricingEngine + CheckoutService"]
    DB[("PostgreSQL 16<br/>(or local EF InMemory)")]

    WEB -->|POST /api/checkout/quote & orders| API
    POS -->|POST /api/checkout/quote & orders| API
    LEGACY -->|POST /adapter/pos-checkout| ADAPTER
    ADAPTER -->|Translates payload to canonical contract| API
    API -->|Optimistic concurrency control| DB
```

## Cross-Channel Stock Contention Sequence

```mermaid
sequenceDiagram
    participant W as Web Storefront
    participant P as POS Counter
    participant A as UnifiedCheckout.Api
    participant D as StoreInventory (DB)

    W->>A: POST /api/checkout/quote (3x MRD-FONE-01, SP-PAULISTA)
    A-->>W: Total with 10% wholesale discount (PricingEngine)
    P->>A: POST /api/checkout/orders (10x MRD-FONE-01, SP-PAULISTA)
    A->>D: CommitSale(10, Pos) -> Version++
    D-->>A: Updated balance: 2 units
    A-->>P: 201 Created (POS order confirmed)

    W->>A: POST /api/checkout/orders (3x MRD-FONE-01, SP-PAULISTA)
    A->>D: Check AvailableQuantity (2 < 3)
    D-->>A: InsufficientStockException
    A-->>W: 409 Conflict (Insufficient stock)
```

# Product Evolution — Rede Meridiano

## 1. MVP (Completed)
- Shared catalog and pricing between **Web Storefront** and **POS Counter**.
- Unified quantity and coupon discount rules in `PricingEngine`.
- Atomic stock reservation and deduction under the same REST contract.

## 2. Implemented Evolution
- **Multiple stores:** `SP-PAULISTA`, `BH-SAVASSI`, and `WEB-CD` with independent balances.
- **Per-channel availability:** `WebEnabled` and `PosEnabled` flags per store and SKU (e.g., counter-exclusive lamp at Paulista; Web-exclusive chair).
- **Fictional returns:** `POST /api/checkout/orders/{id}/return` endpoint that restores the balance at the origin store and records a proportional refund.
- **Concurrent sales reconciliation:** Version control (`Version`) on `StoreInventory` and `ReconciliationLog` trail with per-channel consolidation (`GET /api/checkout/reconciliation`).

## 3. Possible Next Steps
- Temporary reservation with TTL for Web carts before payment confirmation.
- Publishing stock events to messaging for real-time updates via WebSockets/SSE.

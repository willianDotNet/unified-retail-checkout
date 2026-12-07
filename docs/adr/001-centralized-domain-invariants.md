# ADR 001 — Centralizing Commercial Invariants in the .NET API

- **Status:** Accepted
- **Context:** Rede Meridiano operates sales at physical store counters (POS) and online (Web). When each channel implements its own discount, rounding, or stock-deduction logic, price divergences and selling non-existent inventory (*overselling*) occur.
- **Decision:**
  1. All pricing rules, volume discounts (`3+ units = 10%`), coupons (`MERIDIANO10`, `BEMVINDO15`, `VIP20`), per-channel availability validation, and stock reservation reside exclusively in `UnifiedCheckout.Api` (`PricingEngine` and `CheckoutService`).
  2. The React frontend does not calculate final totals or discount rules; it queries `POST /api/checkout/quote` via React Query.
  3. The `channel-adapter` service (Node.js/Express) acts strictly as an optional *Anti-Corruption Layer* for legacy terminals, without duplicating any business rules.
- **Consequences:**
  - **Positive:** Mathematical guarantee that Web and POS arrive at the exact same cent and compete for the same balance with optimistic concurrency control (`Version`).
  - **Negative:** The frontend depends on API connectivity for real-time quotes (mitigated by short caching and controlled invalidation in React Query).

export interface LegacyPosLine {
  sku_code: string;
  qty: number;
}

export interface LegacyPosPayload {
  terminal_id: string;
  operator_code: string;
  store_code: string;
  items: LegacyPosLine[];
  promo_code?: string | null;
  customer_name?: string | null;
}

export interface CanonicalCheckoutRequest {
  channel: 'Pos';
  storeId: string;
  operatorId: string;
  customerName?: string | null;
  couponCode?: string | null;
  items: Array<{ sku: string; quantity: number }>;
}

/**
 * Pure translation layer (Anti-Corruption Layer).
 * Never calculates prices, discounts, or stock; delegates all invariants to UnifiedCheckout.Api.
 */
export function translateLegacyPosPayload(payload: LegacyPosPayload): CanonicalCheckoutRequest {
  if (!payload || !payload.store_code || !payload.operator_code || !Array.isArray(payload.items)) {
    throw new Error('Invalid legacy POS payload: store_code, operator_code and items are required.');
  }

  return {
    channel: 'Pos',
    storeId: payload.store_code.trim().toUpperCase(),
    operatorId: `${payload.operator_code.trim()}@${payload.terminal_id?.trim() || 'PDV-01'}`,
    customerName: payload.customer_name ?? null,
    couponCode: payload.promo_code ?? null,
    items: payload.items.map((line) => ({
      sku: line.sku_code.trim().toUpperCase(),
      quantity: Number(line.qty)
    }))
  };
}

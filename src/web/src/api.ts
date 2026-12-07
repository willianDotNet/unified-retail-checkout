import {
  CartLineRequest,
  CatalogItemDto,
  OrderResponse,
  QuoteResponse,
  ReconciliationReportDto,
  SalesChannel,
  StoreDto
} from './types';

const API_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5080';
const ADAPTER_URL = import.meta.env.VITE_ADAPTER_URL ?? 'http://localhost:4000';

async function handleJson<T>(res: Response): Promise<T> {
  if (!res.ok) {
    const body = await res.json().catch(() => ({}));
    throw new Error(body.detail || body.title || `HTTP ${res.status}`);
  }
  return res.json() as Promise<T>;
}

export async function fetchStores(): Promise<StoreDto[]> {
  const res = await fetch(`${API_URL}/api/stores`);
  return handleJson<StoreDto[]>(res);
}

export async function fetchCatalog(storeId: string, channel?: SalesChannel): Promise<CatalogItemDto[]> {
  const qs = new URLSearchParams({ storeId });
  if (channel) qs.set('channel', channel);
  const res = await fetch(`${API_URL}/api/catalog?${qs.toString()}`);
  return handleJson<CatalogItemDto[]>(res);
}

export async function fetchQuote(payload: {
  channel: SalesChannel;
  storeId: string;
  items: CartLineRequest[];
  couponCode?: string;
}): Promise<QuoteResponse> {
  const res = await fetch(`${API_URL}/api/checkout/quote`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload)
  });
  return handleJson<QuoteResponse>(res);
}

export async function submitOrder(
  payload: {
    channel: SalesChannel;
    storeId: string;
    items: CartLineRequest[];
    couponCode?: string;
    operatorId?: string;
    customerName?: string;
  },
  viaLegacyAdapter = false
): Promise<OrderResponse> {
  if (viaLegacyAdapter && payload.channel === 'Pos') {
    const res = await fetch(`${ADAPTER_URL}/adapter/pos-checkout`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        terminal_id: 'PDV-BALCAO-01',
        operator_code: payload.operatorId || 'OP-01',
        store_code: payload.storeId,
        promo_code: payload.couponCode || null,
        customer_name: payload.customerName || null,
        items: payload.items.map((i) => ({ sku_code: i.sku, qty: i.quantity }))
      })
    });
    return handleJson<OrderResponse>(res);
  }

  const res = await fetch(`${API_URL}/api/checkout/orders`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload)
  });
  return handleJson<OrderResponse>(res);
}

export async function fetchOrders(): Promise<OrderResponse[]> {
  const res = await fetch(`${API_URL}/api/checkout/orders`);
  return handleJson<OrderResponse[]>(res);
}

export async function submitReturn(
  orderId: string,
  payload: { sku: string; quantity: number; reason: string }
): Promise<OrderResponse> {
  const res = await fetch(`${API_URL}/api/checkout/orders/${orderId}/return`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload)
  });
  return handleJson<OrderResponse>(res);
}

export async function fetchReconciliation(): Promise<ReconciliationReportDto> {
  const res = await fetch(`${API_URL}/api/checkout/reconciliation`);
  return handleJson<ReconciliationReportDto>(res);
}

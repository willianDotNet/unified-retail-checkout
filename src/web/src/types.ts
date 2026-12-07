export type SalesChannel = 'Web' | 'Pos';

export type OrderStatus = 'Confirmed' | 'PartiallyReturned' | 'Returned';

export interface StoreDto {
  id: string;
  name: string;
  city: string;
  supportsWebPickup: boolean;
  supportsPos: boolean;
}

export interface CatalogItemDto {
  sku: string;
  name: string;
  category: string;
  unitPrice: number;
  storeId: string;
  availableQuantity: number;
  webEnabled: boolean;
  posEnabled: boolean;
  version: number;
}

export interface CartLineRequest {
  sku: string;
  quantity: number;
}

export interface QuoteLineDto {
  sku: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  lineGross: number;
  lineDiscount: number;
  lineTotal: number;
  appliedRule?: string | null;
  availableQuantity: number;
}

export interface QuoteResponse {
  channel: SalesChannel;
  storeId: string;
  lines: QuoteLineDto[];
  grossSubtotal: number;
  itemDiscountTotal: number;
  couponDiscountTotal: number;
  finalTotal: number;
  appliedCoupon?: string | null;
}

export interface OrderItemDto {
  sku: string;
  productName: string;
  quantity: number;
  returnedQuantity: number;
  unitPrice: number;
  lineDiscount: number;
  lineTotal: number;
}

export interface ReturnRecordDto {
  id: string;
  sku: string;
  quantity: number;
  refundAmount: number;
  reason: string;
  createdAt: string;
}

export interface OrderResponse {
  id: string;
  orderNumber: string;
  channel: SalesChannel;
  storeId: string;
  operatorId?: string | null;
  customerName?: string | null;
  couponCode?: string | null;
  grossSubtotal: number;
  itemDiscountTotal: number;
  couponDiscountTotal: number;
  finalTotal: number;
  status: OrderStatus;
  createdAt: string;
  items: OrderItemDto[];
  returns: ReturnRecordDto[];
}

export interface ReconciliationLogDto {
  id: number;
  storeId: string;
  sku: string;
  channel: SalesChannel;
  eventType: string;
  details: string;
  occurredAt: string;
}

export interface ReconciliationReportDto {
  totalOrders: number;
  totalRevenue: number;
  totalReturnedUnits: number;
  concurrencyConflicts: number;
  byChannel: Array<{ channel: SalesChannel; orderCount: number; totalRevenue: number }>;
  recentEvents: ReconciliationLogDto[];
}

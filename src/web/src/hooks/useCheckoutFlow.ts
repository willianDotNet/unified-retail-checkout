import { useCallback, useMemo, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { fetchCatalog, fetchQuote, fetchStores, submitOrder } from '../api';
import { CartLineRequest, OrderResponse, SalesChannel } from '../types';

export function useCheckoutFlow(channel: SalesChannel, initialStoreId = 'SP-PAULISTA') {
  const queryClient = useQueryClient();
  const [storeId, setStoreId] = useState(initialStoreId);
  const [cart, setCart] = useState<Record<string, number>>({});
  const [couponCode, setCouponCode] = useState('');
  const [lastOrder, setLastOrder] = useState<OrderResponse | null>(null);

  const storesQuery = useQuery({
    queryKey: ['stores'],
    queryFn: fetchStores
  });

  const catalogQuery = useQuery({
    queryKey: ['catalog', storeId, channel],
    queryFn: () => fetchCatalog(storeId, channel)
  });

  const cartLines: CartLineRequest[] = useMemo(
    () =>
      Object.entries(cart)
        .filter(([, qty]) => qty > 0)
        .map(([sku, quantity]) => ({ sku, quantity })),
    [cart]
  );

  const quoteQuery = useQuery({
    queryKey: ['quote', channel, storeId, cartLines, couponCode],
    queryFn: () =>
      fetchQuote({
        channel,
        storeId,
        items: cartLines,
        couponCode: couponCode.trim() || undefined
      }),
    enabled: cartLines.length > 0,
    retry: false
  });

  const checkoutMutation = useMutation({
    mutationFn: (vars: { operatorId?: string; customerName?: string; viaAdapter?: boolean }) =>
      submitOrder(
        {
          channel,
          storeId,
          items: cartLines,
          couponCode: couponCode.trim() || undefined,
          operatorId: vars.operatorId,
          customerName: vars.customerName
        },
        vars.viaAdapter
      ),
    onSuccess: (order) => {
      setLastOrder(order);
      setCart({});
      setCouponCode('');
      queryClient.invalidateQueries({ queryKey: ['catalog'] });
      queryClient.invalidateQueries({ queryKey: ['orders'] });
      queryClient.invalidateQueries({ queryKey: ['reconciliation'] });
    }
  });

  const setItemQuantity = useCallback((sku: string, quantity: number) => {
    setCart((prev) => {
      const next = { ...prev };
      if (quantity <= 0) {
        delete next[sku];
      } else {
        next[sku] = quantity;
      }
      return next;
    });
  }, []);

  const addItem = useCallback((sku: string) => {
    setCart((prev) => ({ ...prev, [sku]: (prev[sku] ?? 0) + 1 }));
  }, []);

  const changeStore = useCallback((nextStoreId: string) => {
    setStoreId(nextStoreId);
    setCart({});
    setLastOrder(null);
  }, []);

  return {
    storeId,
    changeStore,
    stores: storesQuery.data ?? [],
    catalog: catalogQuery.data ?? [],
    isLoadingCatalog: catalogQuery.isLoading,
    cartLines,
    cart,
    addItem,
    setItemQuantity,
    couponCode,
    setCouponCode,
    quote: quoteQuery.data,
    quoteError: quoteQuery.error instanceof Error ? quoteQuery.error.message : null,
    isQuoting: quoteQuery.isFetching,
    checkoutMutation,
    lastOrder
  };
}

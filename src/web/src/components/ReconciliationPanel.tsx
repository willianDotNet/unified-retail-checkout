import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { fetchOrders, fetchReconciliation, submitReturn } from '../api';

export function ReconciliationPanel() {
  const queryClient = useQueryClient();

  const ordersQuery = useQuery({
    queryKey: ['orders'],
    queryFn: fetchOrders
  });

  const reportQuery = useQuery({
    queryKey: ['reconciliation'],
    queryFn: fetchReconciliation
  });

  const returnMutation = useMutation({
    mutationFn: (vars: { orderId: string; sku: string; quantity: number }) =>
      submitReturn(vars.orderId, {
        sku: vars.sku,
        quantity: vars.quantity,
        reason: 'Devolução simulada omnichannel'
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['orders'] });
      queryClient.invalidateQueries({ queryKey: ['reconciliation'] });
      queryClient.invalidateQueries({ queryKey: ['catalog'] });
    }
  });

  const report = reportQuery.data;
  const orders = ordersQuery.data ?? [];

  return (
    <div className="reconciliation-layout">
      <section className="panel">
        <h2>Reconciliação Omnichannel</h2>
        {report && (
          <div className="kpi-grid">
            <div className="kpi-card">
              <span>Pedidos Totais</span>
              <strong>{report.totalOrders}</strong>
            </div>
            <div className="kpi-card">
              <span>Receita Líquida</span>
              <strong>R$ {report.totalRevenue.toFixed(2)}</strong>
            </div>
            <div className="kpi-card">
              <span>Unidades Devolvidas</span>
              <strong>{report.totalReturnedUnits}</strong>
            </div>
            <div className="kpi-card">
              <span>Conflitos Concorrentes</span>
              <strong>{report.concurrencyConflicts}</strong>
            </div>
          </div>
        )}

        {returnMutation.isError && (
          <div className="alert alert-error">{(returnMutation.error as Error).message}</div>
        )}

        <h3>Pedidos Registrados (Web + POS)</h3>
        {orders.length === 0 ? (
          <p className="muted">Nenhum pedido registrado ainda. Conclua uma compra no Web ou POS.</p>
        ) : (
          <div className="orders-list">
            {orders.map((order) => (
              <div key={order.id} className="order-card">
                <div className="order-header">
                  <div>
                    <strong>{order.orderNumber}</strong>{' '}
                    <span className={`badge ${order.channel === 'Web' ? 'badge-web' : 'badge-pos'}`}>
                      {order.channel}
                    </span>{' '}
                    <span className="muted">• Loja {order.storeId}</span>
                  </div>
                  <div>
                    <span className="status-pill">{order.status}</span>{' '}
                    <strong>R$ {order.finalTotal.toFixed(2)}</strong>
                  </div>
                </div>
                <div className="order-items">
                  {order.items.map((item) => {
                    const returnable = item.quantity - item.returnedQuantity;
                    return (
                      <div key={item.sku} className="order-item-row">
                        <span>
                          {item.quantity}x {item.sku} ({item.productName}) — Devolvido:{' '}
                          {item.returnedQuantity}
                        </span>
                        {returnable > 0 && (
                          <button
                            type="button"
                            className="secondary-btn"
                            disabled={returnMutation.isPending}
                            onClick={() =>
                              returnMutation.mutate({
                                orderId: order.id,
                                sku: item.sku,
                                quantity: 1
                              })
                            }
                          >
                            Devolver 1 un.
                          </button>
                        )}
                      </div>
                    );
                  })}
                </div>
              </div>
            ))}
          </div>
        )}
      </section>

      <aside className="panel">
        <h3>Trilha de Auditoria & Eventos</h3>
        {report?.recentEvents.length ? (
          <ul className="event-log">
            {report.recentEvents.map((ev) => (
              <li key={ev.id}>
                <span className="event-type">{ev.eventType}</span>
                <p>{ev.details}</p>
              </li>
            ))}
          </ul>
        ) : (
          <p className="muted">Sem eventos registrados.</p>
        )}
      </aside>
    </div>
  );
}

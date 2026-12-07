import { useState } from 'react';
import { useCheckoutFlow } from '../hooks/useCheckoutFlow';

export function PosMode() {
  const flow = useCheckoutFlow('Pos', 'SP-PAULISTA');
  const [operatorId, setOperatorId] = useState('OP-PAULA-04');
  const [customerName, setCustomerName] = useState('Balcão Presencial');
  const [viaAdapter, setViaAdapter] = useState(false);

  const posStores = flow.stores.filter((s) => s.supportsPos);

  return (
    <div className="workspace-grid">
      <section className="panel">
        <div className="panel-header">
          <div>
            <span className="badge badge-pos">Canal POS • Balcão / Atendente</span>
            <h2>Terminal PDV Loja Física</h2>
          </div>
          <label className="inline-field">
            Loja física:
            <select value={flow.storeId} onChange={(e) => flow.changeStore(e.target.value)}>
              {posStores.map((s) => (
                <option key={s.id} value={s.id}>
                  {s.name} ({s.city})
                </option>
              ))}
            </select>
          </label>
        </div>

        <p className="hint">
          O PDV consulta o mesmo saldo e as mesmas regras de desconto da API .NET. Opcionalmente,
          pode enviar o pedido via adaptador Express legado.
        </p>

        <table className="pos-table">
          <thead>
            <tr>
              <th>SKU</th>
              <th>Produto</th>
              <th>Preço</th>
              <th>Estoque</th>
              <th>Qtd</th>
            </tr>
          </thead>
          <tbody>
            {flow.catalog.map((item) => {
              const qty = flow.cart[item.sku] ?? 0;
              return (
                <tr key={item.sku}>
                  <td><code>{item.sku}</code></td>
                  <td>{item.name}</td>
                  <td>R$ {item.unitPrice.toFixed(2)}</td>
                  <td>{item.availableQuantity}</td>
                  <td>
                    <div className="qty-controls">
                      <button type="button" onClick={() => flow.setItemQuantity(item.sku, qty - 1)}>
                        −
                      </button>
                      <span>{qty}</span>
                      <button
                        type="button"
                        disabled={qty >= item.availableQuantity}
                        onClick={() => flow.setItemQuantity(item.sku, qty + 1)}
                      >
                        +
                      </button>
                    </div>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </section>

      <aside className="panel summary-panel">
        <h3>Resumo do Balcão</h3>

        <label className="stack-field">
          Operador / Atendente
          <input
            type="text"
            value={operatorId}
            onChange={(e) => setOperatorId(e.target.value)}
            placeholder="OP-01"
          />
        </label>

        <label className="stack-field">
          Cliente (opcional)
          <input
            type="text"
            value={customerName}
            onChange={(e) => setCustomerName(e.target.value)}
          />
        </label>

        <label className="stack-field">
          Cupom
          <input
            type="text"
            value={flow.couponCode}
            onChange={(e) => flow.setCouponCode(e.target.value)}
            placeholder="MERIDIANO10"
          />
        </label>

        <label className="checkbox-field">
          <input
            type="checkbox"
            checked={viaAdapter}
            onChange={(e) => setViaAdapter(e.target.checked)}
          />
          Rotear checkout pelo adaptador Node/Express opcional (:4000)
        </label>

        {flow.quoteError && <div className="alert alert-error">{flow.quoteError}</div>}

        {flow.quote ? (
          <div className="quote-box">
            {flow.quote.lines.map((line) => (
              <div key={line.sku} className="quote-line">
                <span>
                  {line.quantity}x {line.sku}
                </span>
                <span>R$ {line.lineTotal.toFixed(2)}</span>
              </div>
            ))}
            <hr />
            <div className="quote-line discount">
              <span>Descontos</span>
              <span>
                − R$ {(flow.quote.itemDiscountTotal + flow.quote.couponDiscountTotal).toFixed(2)}
              </span>
            </div>
            <div className="quote-total">
              <span>Total PDV</span>
              <span>R$ {flow.quote.finalTotal.toFixed(2)}</span>
            </div>
          </div>
        ) : (
          <p className="muted">Selecione itens na tabela ao lado.</p>
        )}

        {flow.checkoutMutation.isError && (
          <div className="alert alert-error">
            {(flow.checkoutMutation.error as Error).message}
          </div>
        )}

        <button
          type="button"
          className="primary-btn pos-btn"
          disabled={
            flow.cartLines.length === 0 ||
            !operatorId.trim() ||
            !!flow.quoteError ||
            flow.checkoutMutation.isPending
          }
          onClick={() => flow.checkoutMutation.mutate({ operatorId, customerName, viaAdapter })}
        >
          {flow.checkoutMutation.isPending ? 'Registrando...' : 'Registrar Venda no Balcão'}
        </button>

        {flow.lastOrder && (
          <div className="alert alert-success">
            Venda <strong>{flow.lastOrder.orderNumber}</strong> registrada por{' '}
            {flow.lastOrder.operatorId} (Total: R$ {flow.lastOrder.finalTotal.toFixed(2)}).
          </div>
        )}
      </aside>
    </div>
  );
}

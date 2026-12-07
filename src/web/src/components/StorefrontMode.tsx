import { useState } from 'react';
import { useCheckoutFlow } from '../hooks/useCheckoutFlow';

export function StorefrontMode() {
  const flow = useCheckoutFlow('Web', 'SP-PAULISTA');
  const [customerName, setCustomerName] = useState('Mariana Costa');

  return (
    <div className="workspace-grid">
      <section className="panel">
        <div className="panel-header">
          <div>
            <span className="badge badge-web">Canal Web • Storefront</span>
            <h2>Vitrine Digital Rede Meridiano</h2>
          </div>
          <label className="inline-field">
            Origem / Retira:
            <select value={flow.storeId} onChange={(e) => flow.changeStore(e.target.value)}>
              {flow.stores.map((s) => (
                <option key={s.id} value={s.id}>
                  {s.name} ({s.city})
                </option>
              ))}
            </select>
          </label>
        </div>

        <p className="hint">
          Preços, regra de atacado (3+ un. = 10% OFF) e cupons (<code>MERIDIANO10</code>,{' '}
          <code>BEMVINDO15</code>, <code>VIP20</code>) vêm diretamente da API .NET compartilhada.
        </p>

        {flow.isLoadingCatalog ? (
          <p>Carregando catálogo...</p>
        ) : (
          <div className="catalog-grid">
            {flow.catalog.map((item) => {
              const qtyInCart = flow.cart[item.sku] ?? 0;
              return (
                <div key={item.sku} className="product-card">
                  <div className="product-meta">
                    <span className="sku">{item.sku}</span>
                    <span className="stock-pill">Saldo: {item.availableQuantity}</span>
                  </div>
                  <h3>{item.name}</h3>
                  <p className="category">{item.category}</p>
                  <div className="product-footer">
                    <strong>R$ {item.unitPrice.toFixed(2)}</strong>
                    <div className="qty-controls">
                      {qtyInCart > 0 && (
                        <>
                          <button type="button" onClick={() => flow.setItemQuantity(item.sku, qtyInCart - 1)}>
                            −
                          </button>
                          <span>{qtyInCart}</span>
                        </>
                      )}
                      <button
                        type="button"
                        disabled={qtyInCart >= item.availableQuantity}
                        onClick={() => flow.addItem(item.sku)}
                      >
                        + Adicionar
                      </button>
                    </div>
                  </div>
                </div>
              );
            })}
          </div>
        )}
      </section>

      <aside className="panel summary-panel">
        <h3>Sacola Storefront</h3>
        <label className="stack-field">
          Cliente
          <input
            type="text"
            value={customerName}
            onChange={(e) => setCustomerName(e.target.value)}
            placeholder="Nome do consumidor"
          />
        </label>

        <label className="stack-field">
          Cupom promocional
          <input
            type="text"
            value={flow.couponCode}
            onChange={(e) => flow.setCouponCode(e.target.value)}
            placeholder="MERIDIANO10 / BEMVINDO15 / VIP20"
          />
        </label>

        {flow.quoteError && <div className="alert alert-error">{flow.quoteError}</div>}

        {flow.quote ? (
          <div className="quote-box">
            {flow.quote.lines.map((line) => (
              <div key={line.sku} className="quote-line">
                <span>
                  {line.quantity}x {line.sku}
                  {line.appliedRule && <small className="rule-tag"> {line.appliedRule}</small>}
                </span>
                <span>R$ {line.lineTotal.toFixed(2)}</span>
              </div>
            ))}
            <hr />
            <div className="quote-line">
              <span>Subtotal bruto</span>
              <span>R$ {flow.quote.grossSubtotal.toFixed(2)}</span>
            </div>
            <div className="quote-line discount">
              <span>Desconto itens</span>
              <span>− R$ {flow.quote.itemDiscountTotal.toFixed(2)}</span>
            </div>
            <div className="quote-line discount">
              <span>Desconto cupom</span>
              <span>− R$ {flow.quote.couponDiscountTotal.toFixed(2)}</span>
            </div>
            <div className="quote-total">
              <span>Total</span>
              <span>R$ {flow.quote.finalTotal.toFixed(2)}</span>
            </div>
          </div>
        ) : (
          <p className="muted">Adicione itens para calcular a cotação no servidor.</p>
        )}

        {flow.checkoutMutation.isError && (
          <div className="alert alert-error">
            {(flow.checkoutMutation.error as Error).message}
          </div>
        )}

        <button
          type="button"
          className="primary-btn"
          disabled={flow.cartLines.length === 0 || !!flow.quoteError || flow.checkoutMutation.isPending}
          onClick={() => flow.checkoutMutation.mutate({ customerName })}
        >
          {flow.checkoutMutation.isPending ? 'Processando...' : 'Finalizar Compra Web'}
        </button>

        {flow.lastOrder && (
          <div className="alert alert-success">
            Pedido <strong>{flow.lastOrder.orderNumber}</strong> confirmado (Total: R${' '}
            {flow.lastOrder.finalTotal.toFixed(2)}).
          </div>
        )}
      </aside>
    </div>
  );
}

import { useState } from 'react';
import { StorefrontMode } from './components/StorefrontMode';
import { PosMode } from './components/PosMode';
import { ReconciliationPanel } from './components/ReconciliationPanel';

type ActiveTab = 'web' | 'pos' | 'reconciliation';

export function App() {
  const [tab, setTab] = useState<ActiveTab>('web');

  return (
    <div className="app-shell">
      <header className="topbar">
        <div>
          <h1>Rede Meridiano — Checkout Omnichannel</h1>
          <p className="subtitle">
            Catálogo, regras de desconto e reserva de estoque centralizados na API .NET 10
          </p>
        </div>

        <nav className="tab-nav" aria-label="Modos de operação">
          <button
            type="button"
            className={tab === 'web' ? 'tab-btn active' : 'tab-btn'}
            onClick={() => setTab('web')}
          >
            Storefront Web
          </button>
          <button
            type="button"
            className={tab === 'pos' ? 'tab-btn active' : 'tab-btn'}
            onClick={() => setTab('pos')}
          >
            POS Balcão (Atendente)
          </button>
          <button
            type="button"
            className={tab === 'reconciliation' ? 'tab-btn active' : 'tab-btn'}
            onClick={() => setTab('reconciliation')}
          >
            Pedidos & Reconciliação
          </button>
        </nav>
      </header>

      <main>
        {tab === 'web' && <StorefrontMode />}
        {tab === 'pos' && <PosMode />}
        {tab === 'reconciliation' && <ReconciliationPanel />}
      </main>
    </div>
  );
}

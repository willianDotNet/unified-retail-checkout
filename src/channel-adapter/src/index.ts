import cors from 'cors';
import express, { Request, Response } from 'express';
import { LegacyPosPayload, translateLegacyPosPayload } from './translator';

const app = express();
const port = Number(process.env.PORT ?? 4000);
const unifiedApiUrl = process.env.UNIFIED_API_URL ?? 'http://localhost:5080';

app.use(cors());
app.use(express.json());

app.get('/health', (_req: Request, res: Response) => {
  res.json({
    status: 'healthy',
    service: 'channel-adapter',
    role: 'optional-pos-translator',
    targetApi: unifiedApiUrl
  });
});

async function forwardToUnifiedApi(path: string, body: unknown, res: Response) {
  try {
    const upstream = await fetch(`${unifiedApiUrl}${path}`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body)
    });

    const data = await upstream.json().catch(() => ({}));
    return res.status(upstream.status).json(data);
  } catch (err) {
    return res.status(502).json({
      title: 'UPSTREAM_UNAVAILABLE',
      detail: err instanceof Error ? err.message : 'Failed to reach UnifiedCheckout.Api'
    });
  }
}

app.post('/adapter/quote', async (req: Request, res: Response) => {
  try {
    const canonical = translateLegacyPosPayload(req.body as LegacyPosPayload);
    return await forwardToUnifiedApi('/api/checkout/quote', canonical, res);
  } catch (err) {
    return res.status(400).json({
      title: 'ADAPTER_TRANSLATION_ERROR',
      detail: err instanceof Error ? err.message : 'Invalid payload'
    });
  }
});

app.post('/adapter/pos-checkout', async (req: Request, res: Response) => {
  try {
    const canonical = translateLegacyPosPayload(req.body as LegacyPosPayload);
    return await forwardToUnifiedApi('/api/checkout/orders', canonical, res);
  } catch (err) {
    return res.status(400).json({
      title: 'ADAPTER_TRANSLATION_ERROR',
      detail: err instanceof Error ? err.message : 'Invalid payload'
    });
  }
});

app.listen(port, () => {
  console.log(`[channel-adapter] listening on :${port} -> ${unifiedApiUrl}`);
});

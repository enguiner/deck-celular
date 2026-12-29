import { achar } from '/comum/elementos.js';
import { acompanhar } from './consulta.js';
import { mostrarQrCode } from './qr.js';

acompanhar('/pc/api/instalacao', (dados) => {
  if (!dados) return;
  achar('#endereco').textContent = dados.endereco ?? '';
  mostrarQrCode('/pc/api/qr-instalar.svg', dados.endereco);
});

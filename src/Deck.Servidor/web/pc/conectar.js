import { achar } from '/comum/elementos.js';
import { acompanhar } from './consulta.js';
import { mostrarQrCode } from './qr.js';

acompanhar('/pc/api/conexao', (dados) => {
  if (!dados) {
    achar('#codigo').textContent = '----';
    return;
  }
  if (achar('#codigo').textContent !== dados.codigo) achar('#codigo').textContent = dados.codigo;
  mostrarQrCode('/pc/api/qr.svg', dados.endereco);
});

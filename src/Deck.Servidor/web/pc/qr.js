import { achar } from '/comum/elementos.js';

/** Troca o desenho só quando o endereço do computador muda. */
export function mostrarQrCode(desenho, endereco) {
  const qr = achar('#qr');
  achar('#sem-rede').hidden = !!endereco;
  qr.hidden = !endereco;
  if (!endereco || qr.dataset.endereco === endereco) return;
  qr.dataset.endereco = endereco;
  qr.title = endereco;
  qr.src = `${desenho}?${encodeURIComponent(endereco)}`; // O endereço aqui só força o desenho novo.
}

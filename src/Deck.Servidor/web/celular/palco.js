import { achar, criarIcone } from '/comum/elementos.js';

/** O aplicativo Android já abre em tela cheia, mantém a tela acesa e sabe procurar o computador de novo. */
export const NO_APLICATIVO = /DeckApp/.test(navigator.userAgent);

const ALTURA = 390;
const LARGURA_MINIMA = 844; // Mais estreito que o desenho, os nomes não caberiam nas teclas.
const DESENHO_TELA_CHEIA = 'M4 9V4h5M15 4h5v5M20 15v5h-5M9 20H4v-5';

let escalaAtual = 1;

/** Quantos pontos da tela valem um ponto do desenho. */
export const escalaDoPalco = () => escalaAtual;

/** Mantém as medidas do desenho e aumenta ou diminui tudo junto; o que sobra vai para as teclas. */
function ajustar() {
  const { clientWidth: largura, clientHeight: altura } = document.documentElement;
  const escala = Math.min(altura / ALTURA, largura / LARGURA_MINIMA);
  escalaAtual = escala;
  Object.assign(achar('#palco').style, {
    width: `${largura / escala}px`, height: `${altura / escala}px`, transform: `scale(${escala})`,
  });
}

function prepararTelaCheia() {
  const botao = achar('#tela-cheia');
  const android = /Android/i.test(navigator.userAgent);
  const atualizar = () => { botao.hidden = !android || !document.fullscreenEnabled || !!document.fullscreenElement; };
  botao.append(criarIcone(DESENHO_TELA_CHEIA, 18, 1.8));
  botao.addEventListener('click', () => document.documentElement.requestFullscreen({ navigationUI: 'hide' }).catch(() => {}));
  document.addEventListener('fullscreenchange', atualizar);
  atualizar();
}

/**
 * O jeito oficial de manter a tela acesa exige HTTPS, que o deck não tem. Um vídeo mudo e minúsculo tocando
 * costuma segurar a tela; onde não funcionar, o README mostra como aumentar o tempo de tela do aparelho.
 */
function manterTelaAcesa() {
  const quadro = document.createElement('canvas');
  if (!quadro.captureStream) return;
  quadro.width = quadro.height = 2;
  const pintor = quadro.getContext('2d');
  setInterval(() => pintor.fillRect(0, 0, 2, 2), 1000);
  const video = document.createElement('video');
  Object.assign(video, { muted: true, playsInline: true, srcObject: quadro.captureStream(1) });
  video.style.cssText = 'position:fixed;right:0;bottom:0;width:2px;height:2px;opacity:.01;pointer-events:none';
  document.body.append(video);
  const tocar = () => video.play().catch(() => {});
  document.addEventListener('pointerup', tocar);
  document.addEventListener('visibilitychange', tocar);
}

export function prepararPalco() {
  addEventListener('resize', ajustar);
  ajustar();
  if (NO_APLICATIVO) return;
  prepararTelaCheia();
  manterTelaAcesa();
}

const SVG = 'http://www.w3.org/2000/svg';
const LETRA_MINIMA = 7;

export const achar = (seletor) => document.querySelector(seletor);

/** Cria um elemento com classe e texto. O texto nunca é lido como HTML. */
export function criar(etiqueta, classe = '', texto = '') {
  const elemento = document.createElement(etiqueta);
  elemento.className = classe;
  elemento.textContent = texto;
  return elemento;
}

/** Troca o conteúdo sem tirar o teclado do lugar: o foco volta para o item na mesma posição. */
export function trocarFilhos(pai, filhos) {
  const posicao = [...pai.children].indexOf(document.activeElement);
  pai.replaceChildren(...filhos);
  if (posicao >= 0) pai.children[posicao]?.focus();
}

export function criarIcone(desenho, tamanho, espessura) {
  const svg = document.createElementNS(SVG, 'svg');
  const atributos = {
    'aria-hidden': 'true', width: tamanho, height: tamanho, viewBox: '0 0 24 24', fill: 'none',
    stroke: 'currentColor', 'stroke-width': espessura, 'stroke-linecap': 'round', 'stroke-linejoin': 'round',
  };
  for (const [nome, valor] of Object.entries(atributos)) svg.setAttribute(nome, valor);
  const caminho = document.createElementNS(SVG, 'path');
  caminho.setAttribute('d', desenho ?? '');
  svg.append(caminho);
  return svg;
}

/**
 * Logo oficial do programa ou, sem ele, o desenho da tecla ou a primeira letra do nome.
 * @param raiz '/logo' no celular, '/pc/logo' no computador.
 */
export function criarLogo(raiz, { id, nome, logo, desenho }) {
  const quadro = criar('div', 'logo', logo || desenho ? '' : nome.charAt(0).toUpperCase());
  quadro.setAttribute('aria-hidden', 'true');
  if (!logo && desenho) quadro.append(criarIcone(desenho, 36, 1.7));
  if (!logo) return quadro;
  const imagem = criar('img');
  imagem.alt = '';
  imagem.draggable = false;
  imagem.src = `${raiz}/${encodeURIComponent(id)}?v=${encodeURIComponent(logo)}`;
  quadro.append(imagem);
  return quadro;
}

/** Diminui a letra dos nomes que não caberiam na tecla em duas linhas. */
export function caberNasTeclas(area) {
  for (const nome of area.querySelectorAll('.tecla .nome')) {
    nome.style.fontSize = '';
    let tamanho = parseFloat(getComputedStyle(nome).fontSize);
    while (tamanho > LETRA_MINIMA && !cabe(nome)) nome.style.fontSize = `${tamanho -= 0.5}px`;
  }
}

/** A palavra mais comprida precisa caber inteira: medir sem quebra mostra se ela passaria da borda. */
function cabe(nome) {
  if (nome.scrollHeight > nome.clientHeight + 1) return false;
  nome.style.overflowWrap = 'normal';
  const passou = nome.scrollWidth > nome.clientWidth;
  nome.style.overflowWrap = '';
  return !passou;
}

import { achar, caberNasTeclas, criar, criarIcone, criarLogo, trocarFilhos } from '/comum/elementos.js';

const MAIS = 'M12 5v14M5 12h14';
const DISCO = 'M12 20a8 8 0 1 0 0-16 8 8 0 0 0 0 16zM12 8V5';
const TRACO = 1.7;

let carga = null; // O que está sendo arrastado.

export function arrastar(elemento, oQue) {
  elemento.draggable = true;
  elemento.addEventListener('dragstart', (evento) => {
    carga = oQue;
    evento.dataTransfer.setData('text/plain', '');
  });
  elemento.addEventListener('dragend', () => { carga = null; });
}

/** Desenha o deck inteiro: programas, opções da página e botão giratório. */
export function mostrarDeck({ teclas, atual, botoes, escolhido }, { aoAbrirPrograma, aoEscolher, aoSoltar }) {
  const programas = teclas.map((tecla, indice) => criarPrograma(tecla, indice, tecla === atual, aoAbrirPrograma));
  const opcoes = botoes.map((botao, indice) => criarOpcao(botao, indice, botao.id === escolhido, aoEscolher, aoSoltar));
  achar('#deck').style.setProperty('--linha-do-giro', Math.max(4, Math.ceil(teclas.length / 2) + 1));
  trocarFilhos(achar('#deck'), [...programas, ...opcoes, criarGiro(atual.giratorio, escolhido === null, aoEscolher)]);
  caberNasTeclas(achar('#deck'));
}

export function mostrarPaginas(quantidade, atual, aoAbrir, aoCriar) {
  const numeros = Array.from({ length: quantidade }, (_, indice) => {
    const numero = criarBotao('', String(indice + 1), indice === atual, () => aoAbrir(indice));
    numero.setAttribute('aria-label', `Página ${indice + 1}`);
    return numero;
  });
  const nova = criar('button', '', '+');
  nova.setAttribute('aria-label', 'Nova página');
  nova.addEventListener('click', aoCriar);
  trocarFilhos(achar('#paginas'), [...numeros, nova]);
}

/** Logo do aplicativo ou desenho da tecla; a vazia mostra um +. */
export const imagemDe = (botao, tamanho) => (botao.aplicativo
  ? criarLogo('/pc/logo', botao.aplicativo)
  : criarIcone(botao.gestos.toque ? botao.desenho : MAIS, tamanho, TRACO));

function criarPrograma(tecla, indice, aberto, aoAbrir) {
  const elemento = criarBotao('tecla programa', '', aberto, () => aoAbrir(tecla.id));
  posicionar(elemento, indice % 2 + 1, Math.floor(indice / 2) + 1);
  elemento.append(criarLogo('/pc/logo', tecla), criar('span', 'nome', tecla.nome));
  return elemento;
}

function criarOpcao(botao, indice, escolhida, aoEscolher, aoSoltar) {
  const vazia = !botao.gestos.toque;
  const elemento = criarBotao(`tecla opcao${vazia ? ' vazia' : ''}`, '', escolhida, () => aoEscolher(botao.id));
  posicionar(elemento, indice % 4 + 3, Math.floor(indice / 4) + 1);
  elemento.append(imagemDe(botao, 40), criar('span', 'nome', vazia ? 'Vazia' : botao.nome));
  if (!vazia) arrastar(elemento, { botao: botao.id });
  receberCarga(elemento, (oQue) => aoSoltar(botao.id, oQue));
  return elemento;
}

function criarGiro(funcoes, escolhido, aoEscolher) {
  const elemento = criarBotao('giro', '', escolhido, () => aoEscolher(null));
  elemento.append(criarIcone(DISCO, 120, TRACO), criar('span', '', `Botão giratório: ${funcoes.map(({ nome }) => nome).join(', ')}`));
  return elemento;
}

function criarBotao(classe, texto, apertado, aoClicar) {
  const elemento = criar('button', classe, texto);
  elemento.setAttribute('aria-pressed', apertado);
  elemento.addEventListener('click', aoClicar);
  return elemento;
}

function posicionar(elemento, coluna, linha) {
  elemento.style.gridColumn = coluna;
  elemento.style.gridRow = linha;
}

function receberCarga(elemento, aoReceber) {
  elemento.addEventListener('dragover', (evento) => {
    if (!carga) return; // Arquivos e textos de fora não entram.
    evento.preventDefault();
    elemento.classList.add('alvo');
  });
  elemento.addEventListener('dragleave', () => elemento.classList.remove('alvo'));
  elemento.addEventListener('drop', (evento) => {
    evento.preventDefault();
    elemento.classList.remove('alvo');
    if (carga) aoReceber(carga);
    carga = null;
  });
}

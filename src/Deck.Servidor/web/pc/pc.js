import { achar } from '/comum/elementos.js';
import { Acoes } from './acoes.js';
import { Adicionar } from './adicionar.js';
import { Celulares } from './celulares.js';
import { acompanhar } from './consulta.js';
import { mostrarDeck, mostrarPaginas } from './deck.js';
import { PainelDaTecla } from './painel-da-tecla.js';
import { PainelDoGiratorio } from './painel-do-giratorio.js';
import { pedir } from './pedido.js';

const PRONTO = 'O celular atualiza na hora.';
const FIXAS = ['windows', 'aplicativos']; // Não são de um programa só, e por isso não saem.

let deck = await (await fetch('/pc/api/deck')).json();
const escolha = { programa: deck.teclas[0].id, pagina: 0, botao: null }; // Sem botão: o giratório está escolhido.

const programa = () => deck.teclas.find(({ id }) => id === escolha.programa) ?? deck.teclas[0];
const pagina = () => programa().paginas[escolha.pagina];
const botao = () => pagina().botoes.find(({ id }) => id === escolha.botao);

const painelDaTecla = new PainelDaTecla(receber);
const painelDoGiratorio = new PainelDoGiratorio(receber);
const painelAberto = () => (escolha.botao ? painelDaTecla : painelDoGiratorio);

/** Guarda o deck já gravado e redesenha as teclas, sem mexer no que está sendo digitado. */
function receber(novo) {
  deck = novo;
  ajustarEscolha();
  if (escolha.botao) painelDaTecla.atualizar(botao());
  else painelDoGiratorio.atualizar(programa());
  desenhar();
}

/** Desfazer ou remover pode tirar da tela o que estava escolhido. */
function ajustarEscolha() {
  if (escolha.programa !== programa().id) Object.assign(escolha, { programa: programa().id, pagina: 0, botao: null });
  escolha.pagina = Math.min(escolha.pagina, programa().paginas.length - 1);
  if (escolha.botao && !botao()) escolha.botao = pagina().botoes[0].id;
}

function desenhar() {
  const atual = programa();
  achar('#titulo').textContent = `Seu deck: ${atual.nome}`;
  mostrarDeck({ teclas: deck.teclas, atual, botoes: pagina().botoes, escolhido: escolha.botao }, {
    aoAbrirPrograma: abrirPrograma,
    aoEscolher: abrirBotao,
    aoSoltar: soltar,
  });
  mostrarPaginas(atual.paginas.length, escolha.pagina, abrirPagina, criarPagina);
  achar('#desfazer').disabled = !deck.podeDesfazer;
  achar('#troca').textContent = `Trocar sozinho: ${atual.trocaSozinho ? 'sim' : 'não'}`;
  for (const id of ['#troca', '#remover-programa']) achar(id).hidden = FIXAS.includes(atual.id);
  achar('#remover-pagina').hidden = atual.paginas.filter(({ perfil }) => perfil === pagina().perfil).length < 2;
}

function mostrarPaineis(aviso = PRONTO, certo = true) {
  achar('#painel-tecla').hidden = !escolha.botao;
  achar('#painel-giratorio').hidden = !!escolha.botao;
  if (escolha.botao) painelDaTecla.mostrar(botao());
  else painelDoGiratorio.mostrar(programa());
  painelAberto().avisar(aviso, certo);
}

function abrir(novaEscolha, aviso) {
  painelAberto().gravarJa();
  Object.assign(escolha, novaEscolha);
  painelDaTecla.gesto = 'toque';
  desenhar();
  mostrarPaineis(aviso);
}

const primeiraTecla = (tecla, indice = 0) => tecla.paginas[indice].botoes[0].id;

function abrirPrograma(id, aviso) {
  const tecla = deck.teclas.find((item) => item.id === id);
  abrir({ programa: id, pagina: 0, botao: primeiraTecla(tecla) }, aviso);
  acoes.abrir(id);
}

/** @param id nulo abre o giratório. */
function abrirBotao(id) { abrir({ botao: id }); }

function abrirPagina(indice, aviso) { abrir({ pagina: indice, botao: primeiraTecla(programa(), indice) }, aviso); }

/** Envia uma mudança e mostra o resultado, bom ou ruim, no painel aberto. */
async function mudar(caminho, dados, aviso) {
  await painelAberto().gravarJa();
  const resposta = await pedir(caminho, dados);
  if (resposta.certo) receber(resposta.deck);
  mostrarPaineis(resposta.certo ? aviso : resposta.mensagem, resposta.certo);
  return resposta.certo;
}

async function criarPagina() {
  const perfil = pagina().perfil;
  if (!await mudar('pagina', { id: perfil }, PRONTO)) return;
  const paginas = programa().paginas.map((item, indice) => (item.perfil === perfil ? indice : -1));
  abrirPagina(Math.max(...paginas), 'Página nova. Arraste ações para as teclas.');
  acoes.abrir('basico');
}

/** @param carga o que foi arrastado: { acao }, { basico }, { aplicativo } ou { botao }. */
async function soltar(id, carga) {
  abrirBotao(id);
  if (carga.botao) {
    if (carga.botao !== id) await mudar('lugar', { id: carga.botao, outro: id }, 'As teclas trocaram de lugar.');
  } else {
    await usar(carga);
  }
}

async function usar({ acao, basico, aplicativo }) {
  if (!escolha.botao) return painelDoGiratorio.avisar('Escolha primeiro a tecla que vai receber a ação.', false);
  if (aplicativo) return porAplicativo(aplicativo);
  if (basico) return painelDaTecla.comecar(basico);
  if (painelDaTecla.gesto !== 'toque') return painelDaTecla.receber(acao);
  await mudar('copiar', { id: escolha.botao, outro: acao.id }, `${acao.nome} foi para a tecla.`);
}

/** @param processo vazio quando a pessoa vai mostrar o programa em uma janela. */
async function porAplicativo({ nome, processo }) {
  if (!processo) painelAberto().avisar('Escolha o programa na janela que abriu.');
  await mudar('aplicativo', { id: escolha.botao, gesto: painelDaTecla.gesto, nome, processo }, `A tecla já abre o ${nome ?? 'programa escolhido'}.`);
}

const acoes = new Acoes(await (await fetch('/pc/api/acoes')).json(), () => deck.teclas, usar);
const adicionar = new Adicionar((novo, id) => {
  receber(novo);
  abrirPrograma(id);
  painelAberto().avisar(`O ${programa().nome} já aparece no celular.`);
});

const celulares = new Celulares();
achar('#abrir-celulares').addEventListener('click', () => celulares.abrir());
achar('#desfazer').addEventListener('click', () => mudar('desfazer', {}, 'Desfeito.'));
achar('#exportar').addEventListener('click', () => {
  painelAberto().avisar('Escolha onde guardar, na janela que abriu.');
  mudar('exportar', {}, 'Teclas guardadas no arquivo.');
});
achar('#importar').addEventListener('click', () => {
  painelAberto().avisar('Escolha o arquivo na janela que abriu. Use só arquivos de quem você confia.');
  mudar('importar', {}, 'As teclas do arquivo já estão no deck. Clique em Desfazer para voltar.');
});
achar('#abrir-adicionar').addEventListener('click', () => adicionar.abrir());
achar('#trocar-logo').addEventListener('click', () => {
  painelAberto().avisar('Escolha a imagem na janela que abriu.');
  mudar('logo', { id: programa().id }, 'Logo trocado.');
});
achar('#troca').addEventListener('click', () => {
  const { perfil, trocaSozinho, nome } = programa();
  mudar('troca', { id: perfil, trocaSozinho: !trocaSozinho },
    trocaSozinho ? `O celular não muda mais sozinho para o ${nome}.` : `O celular muda sozinho quando você abre o ${nome}.`);
});
achar('#remover-programa').addEventListener('click', () => {
  const { perfil, nome } = programa();
  mudar('programas/remover', { id: perfil }, `${nome} saiu do deck. Clique em Desfazer para voltar.`);
});
achar('#remover-pagina').addEventListener('click', () => {
  const { perfil, indice } = pagina();
  mudar('pagina/remover', { id: perfil, indice }, 'Página removida. Clique em Desfazer para voltar.');
});

achar('#abrir-rede').addEventListener('click', () => fetch('/pc/api/rede', { method: 'POST' }));

function descreverCelulares(quantidade) {
  if (quantidade === 0) return 'Nenhum celular conectado';
  return quantidade === 1 ? 'Celular conectado' : `${quantidade} celulares conectados`;
}

/** Os logos são procurados com o Deck já aberto, e podem chegar depois da tela. */
async function atualizarLogos(carimbos) {
  if (carimbos === deck.logos) return;
  receber(await (await fetch('/pc/api/deck')).json());
  acoes.mostrar();
}

acompanhar('/pc/api/situacao', (situacao) => {
  if (situacao) atualizarLogos(situacao.logos);
  achar('#rede').hidden = !situacao?.redePublica;
  achar('#luz').classList.toggle('ligada', situacao?.celulares > 0);
  achar('#celulares').textContent = situacao ? descreverCelulares(situacao.celulares) : 'O Deck está fechado';
});

abrirPrograma(escolha.programa);

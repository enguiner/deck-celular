import { achar } from '/comum/elementos.js';
import { Conexao } from './conexao.js';
import { NO_APLICATIVO, prepararPalco } from './palco.js';
import { TelaCodigo } from './tela-codigo.js';
import { TelaDeck } from './tela-deck.js';

const TELAS = ['deck', 'codigo', 'sem-conexao'];

function mostrar(tela) {
  for (const nome of TELAS) achar(`#tela-${nome}`).hidden = nome !== tela;
}

/** No aplicativo, a busca acha o computador mesmo se ele mudou de endereço. Com a tela apagada, espera ela voltar. */
function procurarOuAvisar() {
  if (NO_APLICATIVO && !document.hidden) location.href = 'deck://procurar';
  else mostrar('sem-conexao');
}

const conexao = new Conexao({
  aoLigar: () => deck.mostrarLigacao(true),
  aoReconectar: () => deck.mostrarLigacao(false),
  aoReceberEstado: (estado) => { deck.mostrarEstado(estado); mostrar('deck'); },
  aoReceberResultado: ({ mensagem }) => deck.avisar(mensagem),
  aoReceberGiro: ({ mensagem }) => { if (mensagem) deck.avisar(mensagem); },
  aoReceberVolume: (volume) => deck.mostrarVolume(volume),
  aoReceberAgulha: (tempo) => deck.mostrarAgulha(tempo),
  aoReceberLuzes: (luzes) => deck.mostrarLuzes(luzes),
  aoCair: procurarOuAvisar,
  aoPedirCodigo: () => { codigo.limpar(); mostrar('codigo'); },
});
const deck = new TelaDeck(conexao);
const codigo = new TelaCodigo(conexao);

achar('#tentar').addEventListener('click', () => {
  if (NO_APLICATIVO) procurarOuAvisar();
  else conexao.abrir();
});
achar('#outro-codigo').addEventListener('click', (evento) => {
  evento.preventDefault();
  conexao.fechar();
  codigo.limpar();
  mostrar('codigo');
});
document.addEventListener('visibilitychange', () => {
  if (!document.hidden && !achar('#tela-sem-conexao').hidden) procurarOuAvisar();
});
document.addEventListener('contextmenu', (evento) => evento.preventDefault());

prepararPalco();
conexao.abrir();

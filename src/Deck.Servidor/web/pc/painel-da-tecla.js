import { achar } from '/comum/elementos.js';
import { imagemDe } from './deck.js';
import { GravadorDeAtalho } from './gravador-de-atalho.js';
import { Gravacao, mostrarRecado } from './gravacao.js';
import { pedir } from './pedido.js';

const SALVO = 'Salvo. O celular já mostra a mudança.';
const ESCOLHER_PASTA = 'Escolher pasta';
const EXEMPLOS = {
  atalho: 'Ctrl + S', sequencia: 'Ctrl + S, Pausa 0,3 s, Ctrl + M', programa: 'Chrome', pasta: 'Downloads',
  site: 'https://www.youtube.com', texto: 'O texto que a tecla vai digitar', obs: 'Cena: Câmera',
};
const PEDIDOS = {
  atalho: 'Clique em Gravar atalho ou escreva as teclas, como Ctrl + S.',
  sequencia: 'Escreva os passos, separados por vírgula: Ctrl + S, Pausa 0,3 s, Ctrl + M.',
  programa: 'Escreva o nome do programa.',
  aplicativo: 'Escolha o aplicativo na coluna Ações, em Aplicativos.',
  pasta: 'Escreva o caminho da pasta, ou clique em Testar no PC para escolher.',
  site: 'Escreva o endereço completo do site.',
  texto: 'Escreva o texto que a tecla vai digitar.',
  obs: 'Escreva como na lista do OBS. O nome da cena precisa ser igual ao do OBS.',
};

/** Quem escreve um endereço ou vários passos no campo não precisa dizer o tipo. */
function entenderTipo(tipo, valor) {
  if (tipo !== 'atalho' && tipo !== 'sequencia') return tipo;
  if (/^https?:\/\//i.test(valor.trim())) return 'site';
  return /,\s+\S/.test(valor) ? 'sequencia' : 'atalho';
}

/** Painel da tecla escolhida: um gesto por vez, com título e atalho. */
export class PainelDaTecla {
  #painel = achar('#painel-tecla');
  #botao = null;
  #tipo = 'atalho';
  #gravacao;
  #gravador;
  gesto = 'toque';

  /** @param aoMudar recebe o deck já gravado. */
  constructor(aoMudar) {
    this.#gravacao = new Gravacao('acao', (resposta, dados) => {
      if (resposta.certo) aoMudar(resposta.deck);
      if (this.#botao.id === dados.id) this.avisar(resposta.certo ? SALVO : resposta.mensagem, resposta.certo);
    });
    this.#gravador = new GravadorDeAtalho(achar('#valor'), (atalho) => this.#mostrarGravador(atalho));
    for (const campo of ['#nome', '#valor']) achar(campo).addEventListener('input', () => this.#anotar());
    for (const botao of achar('#gestos').children) botao.addEventListener('click', () => this.#abrirGesto(botao.dataset.gesto));
    // Sem isto, o clique tiraria o foco do campo e desligaria o gravador antes da hora.
    achar('#gravar').addEventListener('mousedown', (evento) => evento.preventDefault());
    achar('#gravar').addEventListener('click', () => this.#gravador.comecar());
    achar('#testar').addEventListener('click', () => this.#testar());
    achar('#limpar').addEventListener('click', () => this.#limpar(aoMudar));
  }

  mostrar(botao) {
    this.#botao = botao;
    this.#preencher();
  }

  /** O botão gravado passa a ser a referência, sem mexer no que está sendo digitado. */
  atualizar(botao) {
    this.#botao = botao;
    this.#desenharAmostra();
  }

  avisar(texto, certo) { mostrarRecado(this.#painel, texto, certo); }

  gravarJa() { return this.#gravacao.gravarJa(); }

  /** Prepara o campo para uma ação básica, que só é gravada quando estiver escrita. */
  comecar(tipo) {
    this.#gravacao.esquecer();
    this.#tipo = tipo;
    achar('#valor').value = '';
    achar('#valor').placeholder = EXEMPLOS[tipo];
    this.avisar(PEDIDOS[tipo]);
    if (tipo === 'pasta') {
      achar('#valor').value = ESCOLHER_PASTA;
      this.#anotar(0);
    }
    achar(achar('#nome').value ? '#valor' : '#nome').focus();
  }

  /** Põe uma ação pronta no gesto aberto. */
  receber({ nome, gestos: { toque } }) {
    achar('#nome').value = nome;
    achar('#valor').value = toque.valor;
    this.#tipo = toque.tipo;
    this.#anotar(0);
  }

  #abrirGesto(gesto) {
    this.gravarJa();
    this.gesto = gesto;
    this.#preencher();
    this.avisar(gesto === 'duplo' && !this.#acao ? 'Com esta ação, o toque simples espera um instante para ver se vem o segundo.' : '');
  }

  get #acao() { return this.#botao.gestos[this.gesto]; }

  #preencher() {
    const acao = this.#acao;
    this.#tipo = acao?.tipo ?? 'atalho';
    achar('#nome').value = acao ? acao.nome ?? this.#botao.nome : '';
    achar('#valor').value = acao?.valor ?? '';
    achar('#valor').placeholder = '';
    for (const botao of achar('#gestos').children) botao.setAttribute('aria-pressed', botao.dataset.gesto === this.gesto);
    this.#desenharAmostra();
  }

  #desenharAmostra() {
    achar('#amostra').replaceChildren(imagemDe(this.#botao, 62));
    achar('#amostra').classList.toggle('vazia', !this.#botao.gestos.toque);
    achar('#limpar').disabled = achar('#testar').disabled = !this.#acao;
  }

  #anotar(espera) {
    const valor = achar('#valor').value;
    const nome = achar('#nome').value;
    if (!valor.trim() || !nome.trim()) {
      this.#gravacao.esquecer(); // Pela metade ainda não é erro.
      this.avisar(nome.trim() ? PEDIDOS[this.#tipo] : 'Dê um título à tecla.');
      return;
    }
    this.#gravacao.anotar({ id: this.#botao.id, gesto: this.gesto, nome, tipo: entenderTipo(this.#tipo, valor), valor }, espera);
  }

  #mostrarGravador(atalho) {
    achar('#gravar').textContent = this.#gravador.gravando ? 'Aperte as teclas...' : 'Gravar atalho';
    if (this.#gravador.gravando) this.avisar('Aperte o atalho agora. Os que fecham ou trocam esta janela, como Ctrl + W, precisam ser escritos.');
    if (!atalho) return;
    this.#tipo = 'atalho';
    this.#anotar(0);
  }

  async #limpar(aoMudar) {
    this.#gravacao.esquecer();
    const resposta = await pedir('limpar', { id: this.#botao.id, gesto: this.gesto });
    if (resposta.certo) {
      aoMudar(resposta.deck);
      this.#preencher();
    }
    this.avisar(resposta.certo ? 'Limpo. Clique em Desfazer para voltar.' : resposta.mensagem, resposta.certo);
  }

  async #testar() {
    if (!await this.gravarJa()) return; // O aviso do que falta corrigir continua na tela.
    const resposta = await pedir('testar', { id: this.#botao.id, gesto: this.gesto });
    this.avisar(resposta.mensagem, resposta.certo && resposta.enviado);
  }
}

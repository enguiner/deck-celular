import { achar, caberNasTeclas, criar, criarIcone, criarLogo } from '/comum/elementos.js';
import { Dedos } from './dedos.js';
import { Lateral } from './lateral.js';
import { escalaDoPalco } from './palco.js';
import { vibrar } from './vibracao.js';

const DICA = 'Segure a tecla com ponto para mais';
const TEMPO_DO_NOME_SEGURADO = 500;
const NOMES_ACESOS = { 'ao-vivo': 'Encerrar', confirmar: 'Confirmar' }; // Como no desenho.

/** As três partes do deck: programas, opções e botão giratório. */
export class TelaDeck {
  #conexao;
  #lateral;
  #dedos;
  #estado = null;
  #pagina = 0;
  #luzes = {}; // Id da tecla acesa e a luz dela. Quem informa é o programa, nunca o toque.

  constructor(conexao) {
    this.#conexao = conexao;
    this.#lateral = new Lateral(conexao);
    this.#dedos = new Dedos(achar('#opcoes'), (id) => this.#botao(id), escalaDoPalco, {
      aoEncostar: (id) => this.#marcar(id, 'apertada', true),
      aoFazer: (id, gesto) => this.#fazer(id, gesto),
      aoSoltar: (id, gesto) => this.#soltar(id, gesto),
      aoDeslizar: (direcao) => this.#irPara(this.#pagina + direcao),
    });
    addEventListener('resize', () => caberNasTeclas(achar('#tela-deck')));
  }

  mostrarEstado(estado) {
    const anterior = this.#estado;
    this.#estado = estado;
    const mudouDeLugar = anterior?.atual !== estado.atual || anterior.pagina !== estado.pagina;
    // Redesenhar só na troca ou na edição evita apagar a tecla que está debaixo do dedo.
    if (!mudouDeLugar && JSON.stringify(anterior.teclas) === JSON.stringify(estado.teclas)) return;
    this.#dedos.esquecer();
    if (mudouDeLugar) {
      this.#pagina = estado.pagina;
      this.avisar(DICA);
    }
    this.#pagina = Math.min(this.#pagina, this.#programa.paginas.length - 1);
    this.#desenhar();
  }

  mostrarVolume(volume) { this.#lateral.mostrarVolume(volume); }
  mostrarAgulha(tempo) { this.#lateral.mostrarAgulha(tempo); }

  mostrarLuzes({ teclas, volumes }) {
    this.#luzes = teclas;
    this.#lateral.mostrarVolumesDoObs(volumes);
    if (this.#estado) this.#acender();
  }

  /** Na volta da conexão, uma confirmação antiga não pode continuar na tela. */
  mostrarLigacao(ligado) {
    achar('#tela-deck').classList.toggle('reconectando', !ligado);
    achar('#ligacao-texto').textContent = ligado ? 'Conectado' : 'Reconectando...';
    this.avisar(ligado ? DICA : '');
  }

  avisar(texto) { achar('#aviso').textContent = texto; }

  get #programa() { return this.#estado.teclas.find(({ id }) => id === this.#estado.atual); }

  #botao(id) { return this.#programa.paginas[this.#pagina].find((botao) => botao.id === id); }

  #desenhar() {
    achar('#programas').replaceChildren(...this.#estado.teclas.map((tecla) => this.#criarPrograma(tecla)));
    achar('#programas [aria-pressed="true"]').scrollIntoView({ block: 'nearest' });
    this.#desenharPagina();
    this.#lateral.mostrar(this.#programa);
  }

  #desenharPagina() {
    const { paginas } = this.#programa;
    achar('#opcoes').replaceChildren(...paginas[this.#pagina].map((botao) => criarOpcao(botao)));
    this.#acender();
    achar('#paginas').replaceChildren(...(paginas.length > 1 ? paginas.map((_, indice) => this.#criarPonto(indice)) : []));
    caberNasTeclas(achar('#tela-deck'));
  }

  #acender() {
    for (const tecla of achar('#opcoes').querySelectorAll('[data-id]')) {
      const luz = this.#luzes[tecla.dataset.id] ?? '';
      if (luz === (tecla.dataset.luz ?? '')) continue;
      tecla.dataset.luz = luz;
      tecla.setAttribute('aria-pressed', luz !== '');
      if (!tecla.classList.contains('segurada')) tecla.querySelector('.nome').textContent = this.#nomeDe(this.#botao(tecla.dataset.id));
    }
    caberNasTeclas(achar('#opcoes'));
  }

  #nomeDe({ id, nome }) { return NOMES_ACESOS[this.#luzes[id]] ?? nome; }

  #irPara(pagina) {
    if (pagina < 0 || pagina >= this.#programa.paginas.length || pagina === this.#pagina) return;
    this.#dedos.esquecer();
    this.#pagina = pagina;
    this.#desenharPagina();
  }

  #criarPrograma(tecla) {
    const botao = criar('button', 'tecla programa');
    botao.setAttribute('aria-pressed', tecla.id === this.#estado.atual);
    botao.append(criarLogo('/logo', tecla), criar('span', 'nome', tecla.nome));
    // Clique, e não toque: com muitos programas a área rola, e rolar não pode trocar de programa.
    botao.addEventListener('click', () => {
      vibrar(12);
      this.#conexao.fixar(tecla.id);
    });
    return botao;
  }

  #criarPonto(indice) {
    const ponto = criar('button');
    ponto.setAttribute('aria-label', `Página ${indice + 1}`);
    ponto.setAttribute('aria-pressed', indice === this.#pagina);
    ponto.addEventListener('click', () => this.#irPara(indice));
    return ponto;
  }

  #fazer(id, gesto) {
    if (!this.#conexao.tocar(id, gesto)) return;
    vibrar(gesto === 'segurar' ? 30 : 12);
    if (gesto === 'segurar') this.#mostrarSegurada(id, true);
  }

  #soltar(id, gesto) {
    if (gesto !== 'segurar') return this.#marcar(id, 'apertada', false);
    setTimeout(() => {
      this.#marcar(id, 'apertada', false);
      this.#mostrarSegurada(id, false);
    }, TEMPO_DO_NOME_SEGURADO);
  }

  #mostrarSegurada(id, segurada) {
    const botao = this.#botao(id);
    if (!botao) return;
    this.#marcar(id, 'segurada', segurada);
    achar(`#opcoes [data-id="${CSS.escape(id)}"] .nome`).textContent = segurada ? botao.segurar : this.#nomeDe(botao);
    caberNasTeclas(achar('#opcoes'));
  }

  #marcar(id, classe, sim) { achar(`#opcoes [data-id="${CSS.escape(id)}"]`)?.classList.toggle(classe, sim); }
}

function criarOpcao({ id, nome, desenho, aplicativo, vazio, segurar }) {
  if (vazio) return criar('div', 'vazia');
  const tecla = criar('button', segurar ? 'tecla tem-segurar' : 'tecla');
  tecla.dataset.id = id;
  tecla.append(aplicativo ? criarLogo('/logo', aplicativo) : criarIcone(desenho, 36, 1.7), criar('span', 'nome', nome));
  return tecla;
}

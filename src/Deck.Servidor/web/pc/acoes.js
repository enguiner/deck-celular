import { achar, criar, criarIcone, criarLogo, trocarFilhos } from '/comum/elementos.js';
import { arrastar } from './deck.js';

const BASICO = 'basico';
const APLICATIVOS = 'aplicativos';
const JANELA = 'M3 5h18v14H3zM3 9h18';
const OUTRO = { nome: 'Procurar outro programa...', desenho: 'M11 18a7 7 0 1 0 0-14 7 7 0 0 0 0 14zM16 16l5 5', carga: { aplicativo: {} } };
const ABERTO = 'M6 9l6 6 6-6';
const FECHADO = 'M9 6l6 6-6 6';
const TECLADO = 'M3 6h18v12H3zM7 10h.01M11 10h.01M15 10h.01M8 14h8';

const BASICAS = [
  { nome: 'Atalho de teclado', tipo: 'atalho', desenho: TECLADO },
  { nome: 'Vários passos', tipo: 'sequencia', desenho: 'M4 6h16M4 12h16M4 18h10' },
  { nome: 'Abrir programa', tipo: 'programa', desenho: 'M3 4h12v10H3zM9 14v6h12V10h-6' },
  { nome: 'Abrir pasta', tipo: 'pasta', desenho: 'M3 6h7l2 3h9v11H3z' },
  { nome: 'Abrir site', tipo: 'site', desenho: 'M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18zM3 12h18M12 3c-5 6-5 12 0 18M12 3c5 6 5 12 0 18' },
  { nome: 'Escrever texto', tipo: 'texto', desenho: 'M5 7V4h14v3M12 4v16M9 20h6' },
];

const simplificar = (texto) => texto.trim().toLowerCase().normalize('NFD').replace(/\p{M}/gu, '');

const logoDe = (tecla) => ({ logo: tecla?.logo, desenho: tecla?.desenho });

/** Coluna "Ações": as básicas, os aplicativos deste computador e as prontas de cada programa, para arrastar ou clicar. */
export class Acoes {
  #grupos;
  #aberto = BASICO;
  #aoUsar;
  #teclas;
  #aplicativos = { id: APLICATIVOS, nome: 'Aplicativos', itens: [] };
  #busca = null; // Procurar os aplicativos demora: só acontece quando alguém precisa deles.

  /**
   * @param prontas ações de cada programa.
   * @param teclas devolve as teclas do deck, de onde vem o logo.
   * @param aoUsar recebe { acao }, { basico } ou { aplicativo }.
   */
  constructor(prontas, teclas, aoUsar) {
    this.#aoUsar = aoUsar;
    this.#teclas = teclas;
    const basico = { id: BASICO, nome: 'Básico', itens: BASICAS.map((item) => ({ ...item, carga: { basico: item.tipo } })) };
    this.#grupos = [basico, this.#aplicativos, ...prontas.map(({ id, nome, botoes }) => ({
      id, nome, itens: botoes.map((acao) => ({ ...acao, carga: { acao } })),
    }))];
    achar('#procurada').addEventListener('input', () => this.mostrar());
  }

  /** Um programa sem ações prontas deixa aberto o grupo que já estava. */
  abrir(id) {
    if (this.#grupos.some((grupo) => grupo.id === id)) this.#aberto = id;
    this.mostrar();
  }

  /** Usado também quando um logo chega depois. */
  mostrar() {
    const procurada = simplificar(achar('#procurada').value);
    if (procurada || this.#aberto === APLICATIVOS) this.#busca ??= this.#buscarAplicativos();
    const grupos = this.#grupos
      .map((grupo) => ({ ...grupo, itens: grupo.itens.filter(({ nome }) => simplificar(nome).includes(procurada)) }))
      .filter(({ id, itens }) => itens.length > 0 || (id === APLICATIVOS && !procurada));
    trocarFilhos(achar('#acoes'), grupos.length > 0
      ? grupos.map((grupo) => this.#criarGrupo(grupo, procurada !== '' || grupo.id === this.#aberto))
      : [criar('p', '', 'Nenhuma ação com esse nome.')]);
  }

  async #buscarAplicativos() {
    const resposta = await fetch('/pc/api/aplicativos').catch(() => null);
    const achados = resposta?.ok ? await resposta.json() : [];
    this.#aplicativos.itens = [...achados.map((aplicativo) => ({ nome: aplicativo.nome, desenho: JANELA, carga: { aplicativo } })), OUTRO];
    this.mostrar();
  }

  #criarGrupo(grupo, aberto) {
    const titulo = criar('button', 'grupo');
    titulo.setAttribute('aria-expanded', aberto);
    const quadro = grupo.id === BASICO ? criar('div') : criarLogo('/pc/logo', { ...grupo, ...logoDe(this.#teclas().find(({ id }) => id === grupo.id)) });
    quadro.classList.add('quadro');
    if (grupo.id === BASICO) quadro.append(criarIcone(TECLADO, 19, 2));
    titulo.append(quadro, criar('span', '', grupo.nome), criarIcone(aberto ? ABERTO : FECHADO, 16, 2.2));
    titulo.addEventListener('click', () => {
      this.#aberto = aberto ? '' : grupo.id;
      this.mostrar();
    });
    const bloco = criar('div');
    if (aberto && grupo.itens.length === 0) bloco.append(criar('p', '', 'Procurando os aplicativos...'));
    bloco.prepend(titulo);
    bloco.append(...(aberto ? grupo.itens.map((item) => this.#criarAcao(item)) : []));
    return bloco;
  }

  #criarAcao({ nome, desenho, carga }) {
    const acao = criar('button', 'acao');
    acao.append(criarIcone(desenho, 22, 1.8), nome);
    acao.addEventListener('click', () => this.#aoUsar(carga));
    arrastar(acao, carga);
    return acao;
  }
}

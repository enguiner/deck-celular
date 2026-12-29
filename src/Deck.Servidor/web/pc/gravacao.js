import { pedir } from './pedido.js';

const ESPERA_AO_DIGITAR = 350;

/**
 * Grava sozinho o que a pessoa muda: ao digitar, depois de uma pausa curta; no resto, na hora.
 * As mudanças vão em fila, para a mais nova sempre vencer.
 */
export class Gravacao {
  #caminho;
  #aoResponder;
  #pendente = null;
  #relogio = 0;
  #fila = Promise.resolve(true);

  /** @param aoResponder recebe a resposta do programa e os dados enviados. */
  constructor(caminho, aoResponder) {
    this.#caminho = caminho;
    this.#aoResponder = aoResponder;
  }

  anotar(dados, espera = ESPERA_AO_DIGITAR) {
    this.#pendente = dados;
    clearTimeout(this.#relogio);
    this.#relogio = setTimeout(() => this.gravarJa(), espera);
  }

  esquecer() {
    this.#pendente = null;
    clearTimeout(this.#relogio);
  }

  /** @returns {Promise<boolean>} Falso quando a última mudança foi recusada. */
  gravarJa() {
    const dados = this.#pendente;
    this.esquecer();
    if (dados) this.#fila = this.#fila.then(() => this.#enviar(dados));
    return this.#fila;
  }

  async #enviar(dados) {
    const resposta = await pedir(this.#caminho, dados);
    this.#aoResponder(resposta, dados);
    return resposta.certo;
  }
}

/** Mostra um recado no painel. Quando algo precisa de correção, ele muda de cor. */
export function mostrarRecado(painel, texto, certo = true) {
  const recado = painel.querySelector('.recado');
  recado.textContent = texto;
  recado.classList.toggle('problema', !certo);
}

import { achar, criar } from '/comum/elementos.js';

const TAMANHO = 4;
const TECLAS = ['1', '2', '3', '4', '5', '6', '7', '8', '9', 'Limpar', '0', 'Apagar'];
const RECADOS = {
  errado: 'Código errado. Confira no computador.',
  bloqueado: 'Muitas tentativas. Espere 30 segundos.',
  'sem-resposta': 'O computador não respondeu.',
};

export class TelaCodigo {
  #codigo = '';
  #recado = '';
  #conexao;

  constructor(conexao) {
    this.#conexao = conexao;
    achar('#casas').append(...Array.from({ length: TAMANHO }, () => criar('div')));
    achar('#teclado').append(...TECLAS.map((tecla) => this.#criarTecla(tecla)));
    achar('#conectar').addEventListener('click', () => this.#enviar());
    this.limpar();
  }

  limpar(recado = '') {
    this.#codigo = '';
    this.#recado = recado;
    this.#mostrar();
  }

  #criarTecla(tecla) {
    const botao = criar('button', tecla.length > 1 ? 'tecla palavra' : 'tecla', tecla);
    botao.addEventListener('click', () => this.#digitar(tecla));
    return botao;
  }

  #digitar(tecla) {
    if (tecla === 'Limpar') this.#codigo = '';
    else if (tecla === 'Apagar') this.#codigo = this.#codigo.slice(0, -1);
    else this.#codigo = (this.#codigo + tecla).slice(0, TAMANHO);
    this.#recado = '';
    this.#mostrar();
  }

  #mostrar() {
    const faltam = TAMANHO - this.#codigo.length;
    [...achar('#casas').children].forEach((casa, posicao) => {
      casa.textContent = this.#codigo[posicao] ?? '';
      casa.classList.toggle('vez', posicao === this.#codigo.length);
    });
    achar('#conectar').hidden = faltam > 0;
    achar('#dica').hidden = faltam === 0;
    achar('#dica').textContent = this.#recado || (faltam === 1 ? 'Falta 1 número' : `Faltam ${faltam} números`);
  }

  async #enviar() {
    achar('#conectar').disabled = true;
    const resposta = await this.#conexao.parear(this.#codigo);
    achar('#conectar').disabled = false;
    this.limpar(RECADOS[resposta]);
    if (resposta === 'certo') this.#conexao.abrir();
  }
}

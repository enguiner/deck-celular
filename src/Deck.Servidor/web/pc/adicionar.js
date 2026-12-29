import { achar, criar } from '/comum/elementos.js';
import { pedir } from './pedido.js';

/** Janela "Adicionar programa". */
export class Adicionar {
  #programas = [];
  #aoAdicionar;

  /** @param aoAdicionar recebe o deck e o id do novo. */
  constructor(aoAdicionar) {
    this.#aoAdicionar = aoAdicionar;
    achar('#procurado').addEventListener('input', () => this.#mostrar());
    achar('#fechar-adicionar').addEventListener('click', () => achar('#adicionar').close());
  }

  async abrir() {
    achar('#adicionar').showModal();
    achar('#procurado').value = '';
    achar('#achados').replaceChildren(criar('p', 'vazio', 'Procurando os programas...'));
    achar('#procurado').focus();
    const resposta = await pedir('programas');
    this.#programas = resposta.programas ?? [];
    if (resposta.certo) this.#mostrar();
    else achar('#achados').replaceChildren(criar('p', 'vazio', resposta.mensagem));
  }

  #mostrar() {
    const texto = achar('#procurado').value.trim();
    const procurado = texto.toLowerCase();
    const achados = this.#programas.filter(({ nome }) => nome.toLowerCase().includes(procurado));
    if (texto && !achados.some(({ nome }) => nome.toLowerCase() === procurado)) achados.push({ nome: texto });
    achar('#achados').replaceChildren(...achados.map((programa) => this.#criarLinha(programa)));
  }

  #criarLinha({ nome, processo, pronto }) {
    const linha = criar('div');
    const info = criar('span', '', pronto ? 'Botões prontos' : 'Começa com os botões gerais');
    const botao = criar('button', 'cinza', 'Adicionar');
    info.setAttribute('aria-live', 'polite');
    botao.setAttribute('aria-label', `Adicionar ${nome}`);
    botao.addEventListener('click', async () => {
      botao.disabled = true;
      if (!processo) info.textContent = 'Mostre o programa na janela que abriu';
      const resposta = await pedir('programas', { nome, processo });
      botao.disabled = false;
      if (resposta.certo) {
        achar('#adicionar').close();
        this.#aoAdicionar(resposta.deck, resposta.novo);
      } else info.textContent = resposta.mensagem;
    });
    linha.append(criar('b', '', nome), info, botao);
    return linha;
  }
}

import { achar, criar } from '/comum/elementos.js';
import { pedir } from './pedido.js';

/** Janela "Celulares autorizados". */
export class Celulares {
  constructor() {
    achar('#fechar-celulares').addEventListener('click', () => achar('#lista-celulares').close());
  }

  async abrir() {
    achar('#autorizados').replaceChildren();
    achar('#lista-celulares').showModal();
    this.#mostrar(await pedir('celulares'));
  }

  #mostrar({ certo, mensagem, celulares }) {
    const linhas = certo ? celulares.map((celular) => this.#criarLinha(celular)) : [];
    const aviso = certo ? 'Nenhum celular autorizado.' : mensagem;
    achar('#autorizados').replaceChildren(...(linhas.length ? linhas : [criar('p', 'vazio', aviso)]));
  }

  #criarLinha({ id, nome, ultimoUso, conectado }) {
    const linha = criar('div');
    const uso = ultimoUso ? `Último uso em ${ultimoUso}` : 'Ainda sem data de uso';
    const botao = criar('button', 'cinza', 'Remover');
    botao.setAttribute('aria-label', `Remover ${nome}`);
    botao.addEventListener('click', async () => {
      botao.disabled = true;
      this.#mostrar(await pedir('celulares/remover', { id }));
      achar('#fechar-celulares').focus();
    });
    linha.append(criar('b', '', nome), criar('span', '', conectado ? 'Conectado agora' : uso), botao);
    return linha;
  }
}

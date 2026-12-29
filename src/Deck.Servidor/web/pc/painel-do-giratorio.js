import { achar, criar, trocarFilhos } from '/comum/elementos.js';
import { Gravacao, mostrarRecado } from './gravacao.js';

const SENSIBILIDADES = ['Muito suave', 'Suave', 'Normal', 'Rápida', 'Muito rápida'];
const SALVO = 'Salvo. O celular já mostra a mudança.';
const CAMPOS = { nome: '#funcao-nome', esquerda: '#funcao-esquerda', direita: '#funcao-direita', sensibilidade: '#sensibilidade' };

/** Ajustes das três funções do botão giratório de um programa. */
export class PainelDoGiratorio {
  #painel = achar('#painel-giratorio');
  #programa = null;
  #indice = 0;
  #gravacao;

  /** @param aoMudar recebe o deck já gravado. */
  constructor(aoMudar) {
    this.#gravacao = new Gravacao('giratorio', (resposta) => {
      if (resposta.certo) aoMudar(resposta.deck);
      this.avisar(resposta.certo ? SALVO : resposta.mensagem, resposta.certo);
    });
    for (const campo of Object.values(CAMPOS)) achar(campo).addEventListener('input', () => this.#anotar());
  }

  mostrar(programa) {
    if (programa.id !== this.#programa?.id) this.#indice = 0;
    this.#programa = programa;
    this.#preencher();
  }

  atualizar(programa) {
    this.#programa = programa;
    this.#mostrarFuncoes();
  }

  avisar(texto, certo) { mostrarRecado(this.#painel, texto, certo); }

  gravarJa() { return this.#gravacao.gravarJa(); }

  #abrirFuncao(indice) {
    this.gravarJa();
    this.#indice = indice;
    this.#preencher();
  }

  #preencher() {
    const funcao = this.#programa.giratorio[this.#indice];
    for (const [nome, campo] of Object.entries(CAMPOS)) achar(campo).value = funcao[nome];
    this.#mostrarSensibilidade();
    this.#mostrarFuncoes();
  }

  #mostrarFuncoes() {
    trocarFilhos(achar('#funcoes'), this.#programa.giratorio.map(({ nome }, indice) => {
      const botao = criar('button', '', nome);
      botao.setAttribute('aria-pressed', indice === this.#indice);
      botao.addEventListener('click', () => this.#abrirFuncao(indice));
      return botao;
    }));
  }

  #mostrarSensibilidade() { achar('#sensibilidade-nome').textContent = SENSIBILIDADES[achar('#sensibilidade').value - 1]; }

  #anotar() {
    this.#mostrarSensibilidade();
    this.#gravacao.anotar({
      id: this.#programa.perfil, indice: this.#indice, nome: achar(CAMPOS.nome).value, esquerda: achar(CAMPOS.esquerda).value,
      direita: achar(CAMPOS.direita).value, sensibilidade: Number(achar(CAMPOS.sensibilidade).value),
    });
  }
}

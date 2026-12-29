import { achar, criar } from '/comum/elementos.js';
import { Giratorio, grausPorPasso } from './giratorio.js';
import { vibrar } from './vibracao.js';

const PORCENTAGEM = 'porcentagem';
const TEMPO = 'tempo';
const OBS = 'obs';
const LEITURA_CURTA = 8; // Cabe 01:12:08; com as horas, a letra diminui.

/** Parte do botão giratório: visor, disco, as três funções e os botões − e +. */
export class Lateral {
  #conexao;
  #giratorio;
  #tecla = null;
  #escolhidas = new Map(); // Função usada por último em cada programa.
  #passos = new Map(); // Passos dados em cada função, só para mostrar.
  #volume = null;
  #volumesDoObs = {}; // Pela mesma chave dos passos. Sem o OBS ou sem aquele som, não há valor.
  #tempo = null; // Tempo da agulha, escrito pelo Premiere. Nulo sem o plugin.

  constructor(conexao) {
    this.#conexao = conexao;
    this.#giratorio = new Giratorio(achar('#giratorio'), (passos) => this.#girar(passos));
    for (const [botao, passo] of [['#menos', -1], ['#mais', 1]]) {
      achar(botao).addEventListener('click', () => this.#girar(passo));
    }
  }

  mostrar(tecla) {
    this.#tecla = tecla;
    this.#desenharFuncoes();
  }

  /** O valor vem sempre do Windows; aqui ele nunca é calculado. */
  mostrarVolume(volume) {
    if (volume === this.#volume) return;
    this.#volume = volume;
    if (this.#tecla) this.#desenhar();
  }

  mostrarVolumesDoObs(volumes) {
    this.#volumesDoObs = volumes;
    if (this.#tecla) this.#desenhar();
  }

  mostrarAgulha(tempo) {
    if (tempo === this.#tempo) return;
    this.#tempo = tempo;
    if (this.#tecla) this.#desenhar();
  }

  get #indice() { return Math.min(this.#escolhidas.get(this.#tecla.id) ?? 0, this.#tecla.giratorio.length - 1); }
  get #funcao() { return this.#tecla.giratorio[this.#indice]; }
  get #chave() { return `${this.#tecla.id}/${this.#indice}`; }

  #girar(passos) {
    if (!this.#conexao.girar(this.#tecla.id, this.#indice, passos)) return;
    vibrar(8);
    this.#passos.set(this.#chave, (this.#passos.get(this.#chave) ?? 0) + passos);
    this.#desenhar();
  }

  #escolher(indice) {
    this.#escolhidas.set(this.#tecla.id, indice);
    this.#passos.delete(this.#chave);
    this.#desenharFuncoes();
  }

  #desenharFuncoes() {
    achar('#funcoes').replaceChildren(...this.#tecla.giratorio.map(({ nome }, indice) => {
      const botao = criar('button', '', nome);
      botao.setAttribute('aria-pressed', indice === this.#indice);
      botao.addEventListener('click', () => this.#escolher(indice));
      return botao;
    }));
    this.#giratorio.usarSensibilidade(this.#funcao.sensibilidade);
    this.#desenhar();
  }

  #ler(medida, passos) {
    if (medida === PORCENTAGEM) return descreverVolume(this.#volume);
    if (medida === OBS) return this.#chave in this.#volumesDoObs ? `${this.#volumesDoObs[this.#chave]}%` : '—';
    return medida === TEMPO && this.#tempo ? encurtar(this.#tempo) : descreverPassos(passos);
  }

  #desenhar() {
    const { nome, medida, sensibilidade } = this.#funcao;
    const passos = this.#passos.get(this.#chave) ?? 0;
    const emPorcentagem = medida === PORCENTAGEM || medida === OBS;
    const volume = (medida === OBS ? this.#volumesDoObs[this.#chave] : this.#volume) ?? 0;
    const arco = emPorcentagem ? Math.min(volume, 100) * 3 : (((passos * 12.5) % 300) + 300) % 300;
    const angulo = emPorcentagem ? arco - 150 : passos * grausPorPasso(sensibilidade);
    achar('#funcao').textContent = nome;
    const leitura = this.#ler(medida, passos);
    achar('#leitura').textContent = leitura;
    achar('#leitura').classList.toggle('longa', leitura.length > LEITURA_CURTA);
    achar('#giratorio').style.setProperty('--arco', `${arco}deg`);
    achar('#disco').style.transform = `rotate(${angulo}deg)`;
  }
}

/** Como no desenho, tira as horas e os minutos zerados: 00:00:12:08 vira 12:08. */
const encurtar = (tempo) => tempo.replace(/^(00[:;]){1,2}(?=\d\d[:;]\d\d)/, '');
const descreverVolume = (volume) => (volume === null ? 'Sem som' : `${volume}%`);
const descreverPassos = (passos) => (passos > 0 ? `+${passos}` : `${passos}`.replace('-', '−'));

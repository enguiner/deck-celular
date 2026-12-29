const TEMPO_DE_SEGURAR = 450;
const TEMPO_DO_DUPLO = 280;
const FOLGA_DO_TOQUE = 14; // O dedo sempre escorrega um pouco; mais que isto já é deslizar.
const DESLIZE_DA_PAGINA = 50;

/**
 * Entende o que os dedos fazem sobre as teclas: tocar, tocar duas vezes, segurar ou deslizar. Um dedo faz uma coisa
 * só: quem segurou não toca ao soltar, e quem deslizou nunca executa.
 * Avisos: aoEncostar(id), aoFazer(id, gesto), aoSoltar(id, gesto), aoDeslizar(direcao).
 */
export class Dedos {
  #avisos;
  #teclas;
  #escala;
  #dedos = new Map();
  #primeiroToque = null; // { id, relogio }

  /**
   * @param teclas devolve { duplo, segurar } da tecla com este id.
   * @param escala quantos pontos da tela valem um ponto do desenho.
   */
  constructor(area, teclas, escala, avisos) {
    this.#avisos = avisos;
    this.#teclas = teclas;
    this.#escala = escala;
    area.addEventListener('pointerdown', (evento) => this.#encostar(area, evento));
    area.addEventListener('pointermove', (evento) => this.#mover(evento));
    area.addEventListener('pointerup', (evento) => this.#soltar(evento));
    area.addEventListener('pointercancel', (evento) => this.#soltar(evento, true));
    // Clique sem dedo (detail 0): leitor de tela e teclado.
    area.addEventListener('click', ({ detail, target }) => {
      const id = idDaTecla(target);
      if (detail === 0 && id) avisos.aoFazer(id, 'toque');
    });
  }

  /** Ao trocar de programa, um toque que esperava o segundo não pode agir no programa errado. */
  esquecer() {
    clearTimeout(this.#primeiroToque?.relogio);
    this.#primeiroToque = null;
    for (const dedo of this.#dedos.values()) this.#desistir(dedo);
  }

  #encostar(area, evento) {
    if (evento.button !== 0) return;
    area.setPointerCapture(evento.pointerId); // As teclas podem ser redesenhadas com o dedo em cima.
    const id = idDaTecla(evento.target);
    const dedo = { id, x: evento.clientX, y: evento.clientY, gesto: null, relogio: 0 };
    this.#dedos.set(evento.pointerId, dedo);
    if (!id) return;
    this.#avisos.aoEncostar(id);
    if (this.#teclas(id)?.segurar) dedo.relogio = setTimeout(() => this.#segurar(dedo), TEMPO_DE_SEGURAR);
  }

  #segurar(dedo) {
    dedo.gesto = 'segurar';
    this.#avisos.aoFazer(dedo.id, 'segurar');
  }

  #mover(evento) {
    const dedo = this.#dedos.get(evento.pointerId);
    if (dedo && !dedo.gesto && this.#distancia(dedo, evento) > FOLGA_DO_TOQUE) this.#desistir(dedo);
  }

  #desistir(dedo) {
    clearTimeout(dedo.relogio);
    if (dedo.gesto) return;
    dedo.gesto = 'deslizar';
    if (dedo.id) this.#avisos.aoSoltar(dedo.id, 'deslizar');
  }

  #soltar(evento, cancelado = false) {
    const dedo = this.#dedos.get(evento.pointerId);
    if (!dedo) return;
    this.#dedos.delete(evento.pointerId);
    clearTimeout(dedo.relogio);
    if (dedo.gesto === 'deslizar') {
      const andou = (evento.clientX - dedo.x) / this.#escala();
      if (!cancelado && Math.abs(andou) >= DESLIZE_DA_PAGINA) this.#avisos.aoDeslizar(andou < 0 ? 1 : -1);
      return;
    }
    if (!dedo.id) return;
    this.#avisos.aoSoltar(dedo.id, dedo.gesto ?? 'toque');
    if (!cancelado && !dedo.gesto) this.#tocar(dedo.id);
  }

  /** Só a tecla com ação de tocar duas vezes espera; as outras agem na hora. */
  #tocar(id) {
    const anterior = this.#primeiroToque;
    if (anterior?.id === id) {
      this.#primeiroToque = null;
      clearTimeout(anterior.relogio);
      this.#avisos.aoFazer(id, 'duplo');
    } else if (this.#teclas(id)?.duplo) {
      const toque = { id };
      toque.relogio = setTimeout(() => {
        if (this.#primeiroToque === toque) this.#primeiroToque = null;
        this.#avisos.aoFazer(id, 'toque');
      }, TEMPO_DO_DUPLO);
      this.#primeiroToque = toque;
    } else {
      this.#avisos.aoFazer(id, 'toque');
    }
  }

  #distancia(dedo, { clientX, clientY }) { return Math.hypot(clientX - dedo.x, clientY - dedo.y) / this.#escala(); }
}

const idDaTecla = (elemento) => elemento.closest?.('[data-id]')?.dataset.id ?? null;

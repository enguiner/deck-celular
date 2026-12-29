const GRAUS_POR_SENSIBILIDADE = [45, 30, 15, 10, 6]; // De 1 a 5.
const CENTRO_MORTO = 0.2; // Perto do meio, um movimento mínimo do dedo viraria meia volta.

export const grausPorPasso = (sensibilidade) => GRAUS_POR_SENSIBILIDADE[sensibilidade - 1] ?? 15;

/** Transforma o arrastar em círculo em passos. Horário é positivo, anti-horário é negativo. */
export class Giratorio {
  #aoGirar;
  #graus = 15;
  #sobra = 0;
  #dedo = null; // { id, angulo }

  constructor(area, aoGirar) {
    this.#aoGirar = aoGirar;
    area.addEventListener('pointerdown', (evento) => this.#comecar(area, evento));
    area.addEventListener('pointermove', (evento) => this.#mover(area, evento));
    for (const fim of ['pointerup', 'pointercancel']) {
      area.addEventListener(fim, ({ pointerId }) => { if (pointerId === this.#dedo?.id) this.#dedo = null; });
    }
  }

  usarSensibilidade(sensibilidade) {
    this.#graus = grausPorPasso(sensibilidade);
    this.#sobra = 0;
  }

  #comecar(area, evento) {
    if (this.#dedo || evento.button !== 0) return;
    area.setPointerCapture(evento.pointerId);
    this.#sobra = 0;
    this.#dedo = { id: evento.pointerId, angulo: anguloDoDedo(area, evento) };
  }

  #mover(area, evento) {
    if (evento.pointerId !== this.#dedo?.id) return;
    const angulo = anguloDoDedo(area, evento);
    const anterior = this.#dedo.angulo;
    this.#dedo.angulo = angulo;
    if (angulo === null || anterior === null) return;
    this.#sobra += caminhoMaisCurto(angulo - anterior);
    const passos = Math.trunc(this.#sobra / this.#graus);
    if (passos === 0) return;
    this.#sobra -= passos * this.#graus;
    this.#aoGirar(passos);
  }
}

function anguloDoDedo(area, { clientX, clientY }) {
  const { left, top, width, height } = area.getBoundingClientRect();
  const x = clientX - left - width / 2;
  const y = clientY - top - height / 2;
  return Math.hypot(x, y) < (width / 2) * CENTRO_MORTO ? null : Math.atan2(y, x) * 180 / Math.PI;
}

/** De 179° para −179° são 2 graus, e não 358 para trás. */
function caminhoMaisCurto(graus) {
  if (graus > 180) return graus - 360;
  return graus < -180 ? graus + 360 : graus;
}

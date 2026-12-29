const TECLAS = {
  Enter: 'Enter', NumpadEnter: 'Enter', Space: 'Espaço', Tab: 'Tab', Escape: 'Esc', Delete: 'Delete', Backspace: 'Backspace',
  Insert: 'Insert', Home: 'Home', End: 'End', PageUp: 'PageUp', PageDown: 'PageDown', PrintScreen: 'PrtSc',
  ArrowLeft: 'Esquerda', ArrowRight: 'Direita', ArrowUp: 'Cima', ArrowDown: 'Baixo',
};
const SINAIS = "-=[]`,./\\;'";

/** Escreve o atalho apertado do jeito que o Deck lê: "Ctrl + Shift + S". Nulo enquanto só há Ctrl, Shift, Alt ou Win. */
export function descreverAtalho(evento) {
  const tecla = descreverTecla(evento);
  if (!tecla) return null;
  const juntas = [[evento.ctrlKey, 'Ctrl'], [evento.shiftKey, 'Shift'], [evento.altKey, 'Alt'], [evento.metaKey, 'Win']];
  return [...juntas.filter(([apertada]) => apertada).map(([, nome]) => nome), tecla].join(' + ');
}

function descreverTecla({ code, key }) {
  if (TECLAS[code]) return TECLAS[code];
  if (/^F([1-9]|1[0-2])$/.test(code)) return code;
  if (/^[a-z]$/i.test(key)) return key.toUpperCase(); // Letra e sinal seguem o idioma do teclado.
  if (/^(Digit|Numpad)[0-9]$/.test(code)) return code.slice(-1);
  if (/^Key[A-Z]$/.test(code)) return code.slice(-1); // Com Alt, o navegador pode informar outro caractere.
  return key.length === 1 && SINAIS.includes(key) ? key : null;
}

/** Transforma um campo de texto em gravador: a próxima combinação apertada vira o texto dele. */
export class GravadorDeAtalho {
  #campo;
  #aoMudar;
  gravando = false;

  /** @param aoMudar recebe o atalho gravado, ou nulo quando a gravação começa ou é abandonada. */
  constructor(campo, aoMudar) {
    this.#campo = campo;
    this.#aoMudar = aoMudar;
    campo.addEventListener('keydown', (evento) => this.#ouvir(evento), true);
    campo.addEventListener('blur', () => this.#mudar(false));
  }

  comecar() {
    this.#campo.focus();
    this.#mudar(true);
  }

  #ouvir(evento) {
    if (!this.gravando) return;
    evento.preventDefault();
    evento.stopPropagation();
    const atalho = evento.repeat ? null : descreverAtalho(evento);
    if (!atalho) return;
    this.#campo.value = atalho;
    this.#mudar(false, atalho);
  }

  #mudar(gravando, atalho = null) {
    if (this.gravando === gravando) return;
    this.gravando = gravando;
    this.#campo.classList.toggle('gravando', gravando);
    this.#aoMudar(atalho);
  }
}

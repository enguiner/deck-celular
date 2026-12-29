const PORTAS = [47470, 47471, 47472, 47473, 47474]; // As mesmas que o Deck tenta usar.
const PAUSA_ENTRE_TENTATIVAS = 2000;
const PEDIDO_VELHO = 1000; // Se o Premiere travou, o giro de antes não pode sair depois.

/** Procura o Deck neste computador e fica ligado a ele. Avisos: aoLigar(), aoCair(motivo), aoMover(quadros). */
class Ligacao {
  constructor(avisos) {
    this.avisos = avisos;
    this.canal = null;
    this.porta = 0;
  }

  procurar() {
    let canal;
    try {
      canal = new WebSocket(`ws://localhost:${PORTAS[this.porta]}/pc/premiere`);
    } catch (erro) {
      return this.tentarOutra(String(erro));
    }
    let acabou = false;
    const terminar = (motivo) => { // Uma falha pode avisar pelo erro, pelo fechamento ou pelos dois.
      if (acabou) return;
      acabou = true;
      const estavaLigado = this.canal === canal;
      this.canal = null;
      if (!estavaLigado) return this.tentarOutra(motivo);
      this.avisos.aoCair(motivo);
      setTimeout(() => this.procurar(), PAUSA_ENTRE_TENTATIVAS);
    };
    canal.onopen = () => {
      this.canal = canal;
      this.avisos.aoLigar();
    };
    canal.onmessage = ({ data }) => this.receber(data);
    canal.onerror = (erro) => terminar((erro && erro.message) || '');
    canal.onclose = () => terminar('');
  }

  tentarOutra(motivo) {
    this.porta = (this.porta + 1) % PORTAS.length;
    this.avisos.aoCair(motivo);
    setTimeout(() => this.procurar(), this.porta === 0 ? PAUSA_ENTRE_TENTATIVAS : 100);
  }

  /** @returns {boolean} Falso quando o Deck não está ligado. */
  contar(tempo) {
    if (!this.canal || this.canal.readyState !== 1) return false;
    this.canal.send(JSON.stringify({ tempo }));
    return true;
  }

  receber(dados) {
    const { mover, em } = JSON.parse(dados);
    if (Number.isInteger(mover) && Date.now() - em <= PEDIDO_VELHO) this.avisos.aoMover(mover);
  }
}

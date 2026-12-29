const ESPERA_POR_RESPOSTA = 2500;
const SILENCIO_MAXIMO = 3500; // O computador manda um pulso por segundo.
const INTERVALO_ENTRE_TENTATIVAS = 700;
const QUEDA_VISIVEL = 3000; // Uma falha mais curta que isto se resolve sem trocar de tela.
const CHAVE_CANCELADA = 4001;
const { versao: VERSAO } = document.documentElement.dataset;

/**
 * Ligação com o computador. Tenta de novo sozinha quando cai e nunca guarda toque para depois.
 * Avisos: aoLigar(), aoReconectar(), aoCair(), aoPedirCodigo(), aoReceberEstado(estado), aoReceberResultado(resultado),
 * aoReceberGiro(giro), aoReceberVolume(volume), aoReceberAgulha(tempo), aoReceberLuzes(luzes).
 */
export class Conexao {
  #avisos;
  #canal = null;
  #numero = 0;
  #pulso = 0;
  #toques = new Map();
  #vigia = 0;
  #proxima = 0;
  #queda = 0;
  #ultimoSinal = 0;
  #emUso = false; // Falso com a tela apagada ou em outro app: nesse caso, perder a ligação é normal.
  #inicioDaQueda = 0;

  constructor(avisos) {
    this.#avisos = avisos;
    // Ao voltar de outro app ou da tela apagada, a ligação antiga pode estar morta sem o navegador saber.
    document.addEventListener('visibilitychange', () => {
      if (document.hidden) this.#ignorarQueda();
      else if (this.#canal) this.#vigiar();
    });
  }

  /** Procura o computador e abre a ligação, ou pede o código se este celular não estiver autorizado. */
  async abrir() {
    this.#largar();
    try {
      const resposta = await fetch('/api/situacao', { signal: AbortSignal.timeout(ESPERA_POR_RESPOSTA) });
      const { autorizado, versao } = await resposta.json();
      if (versao !== VERSAO) return location.reload(); // O Deck do computador foi atualizado: busca as telas novas.
      if (autorizado) this.#ligar();
      else {
        this.fechar();
        this.#avisos.aoPedirCodigo();
      }
    } catch {
      this.#caiu();
    }
  }

  /** Encerra sem tentar de novo. */
  fechar() {
    this.#ignorarQueda();
    this.#largar();
    clearTimeout(this.#queda);
    this.#queda = 0;
  }

  #largar() {
    clearTimeout(this.#vigia);
    clearTimeout(this.#proxima);
    const canal = this.#canal;
    this.#canal = null;
    this.#toques.clear();
    canal?.close();
  }

  /** @returns {Promise<'certo'|'errado'|'bloqueado'|'sem-resposta'>} */
  async parear(codigo) {
    try {
      const resposta = await fetch('/api/parear', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ codigo }),
        signal: AbortSignal.timeout(ESPERA_POR_RESPOSTA),
      });
      if (resposta.ok) return 'certo';
      return resposta.status === 429 ? 'bloqueado' : 'errado';
    } catch {
      return 'sem-resposta';
    }
  }

  /** @returns {boolean} Falso quando não há ligação: o toque se perde, e nunca é guardado. */
  tocar(id, gesto) {
    const numero = ++this.#numero;
    this.#toques.set(numero, performance.now());
    return this.#enviar({ tipo: 'tocar', id, gesto, numero, pulso: this.#pulso });
  }

  girar(id, funcao, passos) {
    return this.#enviar({ tipo: 'girar', id, funcao, passos, numero: ++this.#numero, pulso: this.#pulso });
  }
  fixar(id) { this.#enviar({ tipo: 'fixar', id }); }

  #enviar(mensagem) {
    if (this.#canal?.readyState !== WebSocket.OPEN) return false;
    this.#canal.send(JSON.stringify(mensagem));
    return true;
  }

  #ligar() {
    const canal = new WebSocket(`ws://${location.host}/ws?versao=${VERSAO}`);
    this.#canal = canal;
    this.#numero = 0;
    this.#vigiar();
    canal.onmessage = ({ data }) => { if (canal === this.#canal) this.#receber(JSON.parse(data)); };
    canal.onclose = ({ code }) => {
      if (canal !== this.#canal) return;
      if (code !== CHAVE_CANCELADA) return this.#caiu();
      this.fechar();
      this.#avisos.aoPedirCodigo();
    };
  }

  #receber(mensagem) {
    this.#vigiar();
    this.#ultimoSinal = performance.now();
    this.#emUso = !document.hidden;
    if ('volume' in mensagem) this.#avisos.aoReceberVolume(mensagem.volume);
    if (mensagem.tipo === 'pulso') {
      if (this.#pulso === 0 || mensagem.numero === 1) this.#voltou();
      this.#pulso = mensagem.numero;
    } else if (mensagem.tipo === 'giro') {
      this.#avisos.aoReceberGiro(mensagem);
    } else if (mensagem.tipo === 'agulha') {
      this.#avisos.aoReceberAgulha(mensagem.tempo);
    } else if (mensagem.tipo === 'luzes') {
      this.#avisos.aoReceberLuzes(mensagem);
    } else if (mensagem.tipo === 'estado') {
      this.#avisos.aoReceberEstado(mensagem);
    } else if (mensagem.tipo === 'resultado') {
      this.#medir(mensagem);
      this.#avisos.aoReceberResultado(mensagem);
    }
  }

  #voltou() {
    clearTimeout(this.#queda);
    this.#queda = 0;
    if (this.#inicioDaQueda) this.#enviar({ tipo: 'queda', tempo: performance.now() - this.#inicioDaQueda });
    this.#inicioDaQueda = 0;
    this.#avisos.aoLigar();
  }

  #ignorarQueda() {
    this.#emUso = false;
    this.#inicioDaQueda = 0;
  }

  #medir({ numero, enviado }) {
    const inicio = this.#toques.get(numero);
    this.#toques.delete(numero);
    if (enviado && inicio) this.#enviar({ tipo: 'medida', tempo: performance.now() - inicio });
  }

  /** Sem nenhum sinal por alguns segundos, a rede caiu mesmo que o navegador ainda não tenha notado. */
  #vigiar() {
    clearTimeout(this.#vigia);
    this.#vigia = setTimeout(() => this.#caiu(), SILENCIO_MAXIMO);
  }

  #caiu() {
    if (this.#emUso) this.#inicioDaQueda = this.#ultimoSinal;
    this.#emUso = false;
    this.#largar();
    this.#pulso = 0;
    if (!this.#queda) {
      this.#avisos.aoReconectar();
      const semSinal = this.#ultimoSinal ? performance.now() - this.#ultimoSinal : 0;
      this.#queda = setTimeout(() => this.#avisos.aoCair(), Math.max(0, QUEDA_VISIVEL - semSinal));
    }
    this.#proxima = setTimeout(() => this.abrir(), INTERVALO_ENTRE_TENTATIVAS);
  }
}

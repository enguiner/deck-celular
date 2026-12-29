const VALIDADE_DO_ALVO = 300; // Logo depois de mover, o Premiere ainda pode responder o lugar antigo.

/** Lê e move a agulha da sequência aberta no Premiere. */
class Agulha {
  constructor(premiere) {
    this.premiere = premiere;
    this.quadros = 0; // Pedidos que esperam a vez.
    this.movendo = false;
    this.alvo = null; // { posicao, em }
  }

  /** @returns {Promise<string|null>} O tempo escrito como na linha do tempo, ou nulo sem sequência aberta. */
  async ler() {
    const sequencia = await this.sequenciaAberta();
    if (!sequencia) return null;
    return this.escrever(sequencia, await sequencia.getPlayerPosition());
  }

  /** Junta os giros que chegam enquanto o Premiere trabalha, para a agulha não ficar para trás. */
  async mover(quadros) {
    this.quadros += quadros;
    if (this.movendo) return;
    this.movendo = true;
    try {
      while (this.quadros !== 0) {
        const agora = this.quadros;
        this.quadros = 0;
        await this.andar(agora);
      }
    } finally {
      this.quadros = 0;
      this.movendo = false;
    }
  }

  async andar(quadros) {
    const { TickTime } = this.premiere;
    const sequencia = await this.sequenciaAberta();
    if (!sequencia) return;
    const ritmo = await this.ritmo(sequencia);
    const distancia = TickTime.createWithFrameAndFrameRate(Math.abs(quadros), ritmo);
    const partida = (await this.partida(sequencia)).alignToNearestFrame(ritmo);
    let posicao = quadros > 0 ? partida.add(distancia) : partida.subtract(distancia);
    if (posicao.seconds < 0) posicao = TickTime.createWithSeconds(0);
    await sequencia.setPlayerPosition(posicao);
    this.alvo = { posicao, em: Date.now() };
  }

  async partida(sequencia) {
    if (this.alvo && Date.now() - this.alvo.em < VALIDADE_DO_ALVO) return this.alvo.posicao;
    return sequencia.getPlayerPosition();
  }

  async sequenciaAberta() {
    const projeto = await this.premiere.Project.getActiveProject();
    return projeto ? projeto.getActiveSequence() : null;
  }

  async ritmo(sequencia) {
    return (await sequencia.getSettings()).getVideoFrameRate();
  }

  /** A sequência pode começar em outro tempo, como 01:00:00:00: é o ponto zero dela. */
  async escrever(sequencia, posicao) {
    const zero = await sequencia.getZeroPoint();
    const formato = await sequencia.getSequenceVideoTimeDisplayFormat();
    return this.premiere.TickTime.timeToTimecode(posicao.add(zero), await this.ritmo(sequencia), formato);
  }
}

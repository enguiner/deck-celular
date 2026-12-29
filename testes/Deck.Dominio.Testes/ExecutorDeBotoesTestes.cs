namespace Deck.Dominio.Testes;

public class ExecutorDeBotoesTestes
{
    private static readonly Perfil Geral = Fabrica.Perfil("geral", "Geral", []);
    private static readonly Perfil Premiere = Fabrica.Perfil("premiere", "Premiere", ["Adobe Premiere Pro.exe"]);

    private readonly List<TimeSpan> _pausas = [];
    private readonly TecladoFalso _teclado = new();
    private readonly ComputadorFalso _computador = new();

    private ExecutorDeBotoes Criar(TecladoFalso? teclado = null, ComputadorFalso? computador = null) =>
        new(new DigitadorDeAtalhos(teclado ?? _teclado, _pausas.Add), computador ?? _computador);

    private static Botao Criar(string tipo, string valor) => Fabrica.Botao("teste.botao", "Botão", valor, tipo: tipo);

    private ResultadoDoToque Tocar(string tipo, string valor, Perfil? dono = null, TecladoFalso? teclado = null, ComputadorFalso? computador = null) =>
        Criar(teclado, computador).Executar(Criar(tipo, valor), Gestos.NomeDoToque, dono ?? Geral);

    [Fact]
    public void Aperta_juntas_e_solta_na_ordem_inversa()
    {
        var resultado = Tocar(Acao.Atalho, "Ctrl + Shift + S");
        Assert.Equal(["+Ctrl", "+Shift", "+S", "-S", "-Shift", "-Ctrl", "modificadores soltos"], _teclado.Eventos);
        Assert.Equal(new ResultadoDoToque(true, "Botão: enviado"), resultado);
    }

    [Fact]
    public void Solta_tudo_quando_apertar_falha_no_meio()
    {
        var teclado = new TecladoFalso { FalhaAoPressionar = Tecla.S };
        Assert.Throws<InvalidOperationException>(() => Tocar(Acao.Atalho, "Ctrl + Shift + S", teclado: teclado));
        Assert.Equal(["+Ctrl", "+Shift", "-S", "-Shift", "-Ctrl", "modificadores soltos"], teclado.Eventos);
    }

    [Fact]
    public void Continua_soltando_quando_soltar_uma_tecla_falha()
    {
        var teclado = new TecladoFalso { FalhaAoSoltar = Tecla.Shift };
        Assert.Throws<AggregateException>(() => Tocar(Acao.Atalho, "Ctrl + Shift + S", teclado: teclado));
        Assert.Equal(["-S", "-Ctrl", "modificadores soltos"], teclado.Eventos.Skip(3));
    }

    [Fact]
    public void Sequencia_faz_pausa_entre_os_atalhos()
    {
        Tocar(Acao.Sequencia, "Ctrl + C, Ctrl + F");
        Assert.Single(_pausas);
        Assert.Equal(["+Ctrl", "+F"], _teclado.Eventos.Skip(5).Take(2));
    }

    [Fact]
    public void Pausa_escrita_substitui_a_pausa_comum()
    {
        Tocar(Acao.Sequencia, "Ctrl + S, Pausa 0,3 s, Ctrl + M");
        Assert.Equal([TimeSpan.FromMilliseconds(300)], _pausas);
    }

    [Fact]
    public void Segurar_faz_so_a_segunda_acao_e_mostra_o_nome_dela()
    {
        var botao = Criar(Acao.Atalho, "F1") with { Gestos = new Gestos(new Acao(Acao.Atalho, "F1"), null, new Acao(Acao.Atalho, "F2", "Outra")) };
        Assert.Equal("Outra: enviado", Criar().Executar(botao, Gestos.NomeDoSegurar, Geral).Mensagem);
        Assert.Equal(["+F2", "-F2", "modificadores soltos"], _teclado.Eventos);
    }

    [Theory]
    [InlineData(Gestos.NomeDoDuplo)]
    [InlineData("Ctrl + C")]
    [InlineData("")]
    public void Gesto_vazio_ou_desconhecido_nao_faz_nada(string gesto)
    {
        Assert.False(Criar().Executar(Criar(Acao.Atalho, "F1"), gesto, Geral).Enviado);
        Assert.Empty(_teclado.Eventos);
    }

    [Fact]
    public void Programa_como_administrador_avisa_e_nao_aperta_nada()
    {
        var resultado = Tocar(Acao.Atalho, "Ctrl + C", computador: new ComputadorFalso { Administrador = true });
        Assert.Equal(new ResultadoDoToque(false, ExecutorDeBotoes.AvisoDeAdministrador), resultado);
        Assert.Empty(_teclado.Eventos);
    }

    [Fact]
    public void Botao_de_um_programa_traz_o_programa_para_a_frente_antes_de_apertar()
    {
        Assert.True(Tocar(Acao.Atalho, "Ctrl + K", Premiere).Enviado);
        Assert.Equal(["frente Adobe Premiere Pro.exe"], _computador.Feitos);
        Assert.Equal("+Ctrl", _teclado.Eventos[0]);
    }

    [Fact]
    public void Programa_fechado_avisa_e_nao_aperta_nada_em_outro_lugar()
    {
        var resultado = Tocar(Acao.Atalho, "Ctrl + K", Premiere, computador: new ComputadorFalso { ProgramaAberto = false });
        Assert.Equal(new ResultadoDoToque(false, "Abra o Premiere no computador"), resultado);
        Assert.Empty(_teclado.Eventos);
    }

    [Fact]
    public void Botoes_do_Geral_e_do_Windows_nao_trocam_de_janela()
    {
        Tocar(Acao.Atalho, "Ctrl + C");
        Tocar(Acao.Atalho, "Win + D", Fabrica.Perfil("windows", "Windows", ["explorer.exe"]));
        Assert.Empty(_computador.Feitos);
    }

    [Fact]
    public void Win_L_bloqueia_sem_usar_o_teclado()
    {
        var computador = new ComputadorFalso { Administrador = true };
        Tocar(Acao.Atalho, "Win + L", computador: computador);
        Assert.Equal(["bloquear"], computador.Feitos);
        Assert.Empty(_teclado.Eventos);
    }

    [Fact]
    public void Pasta_nao_escolhida_pede_para_escolher_no_computador()
    {
        var resultado = Tocar(Acao.Pasta, "Escolher pasta", computador: new ComputadorFalso { Abertura = Abertura.EscolherNoComputador });
        Assert.Equal(new ResultadoDoToque(false, "Escolha a pasta no computador"), resultado);
    }

    [Fact]
    public void Abre_programa_e_site_e_escreve_texto()
    {
        Tocar(Acao.Programa, "Chrome");
        Tocar(Acao.Site, "https://exemplo.com");
        Tocar(Acao.Texto, "Olá, ação!");
        Assert.Equal(["programa Chrome", "site https://exemplo.com"], _computador.Feitos);
        Assert.Equal(["escrever Olá, ação!"], _teclado.Eventos);
    }

    private static readonly FuncaoDoGiratorio Volume = new("Volume", FuncaoDoGiratorio.Porcentagem, "Tecla de mídia: abaixar", "Tecla de mídia: aumentar");
    private static readonly FuncaoDoGiratorio Agulha = new("Agulha", FuncaoDoGiratorio.Tempo, "Esquerda", "Direita");

    [Theory]
    [InlineData(3, 3)]
    [InlineData(-1, -1)]
    [InlineData(24, 24)]
    [InlineData(25, 24)]
    [InlineData(int.MinValue, -24)]
    public void Rolagem_tem_limite_de_passos(int pedido, int feito)
    {
        Assert.Null(Criar().Girar(Fabrica.Rolagem, Geral, pedido));
        Assert.Equal([$"rolar {feito}"], _computador.Feitos);
    }

    [Fact]
    public void Volume_muda_cinco_pontos_por_passo_sem_apertar_teclas()
    {
        Criar().Girar(Volume, Geral, 2);
        Criar().Girar(Volume, Geral, -1);
        Assert.Equal(["volume 10", "volume -5"], _computador.Feitos);
        Assert.Empty(_teclado.Eventos);
    }

    [Fact]
    public void Agulha_aperta_a_seta_uma_vez_por_passo_no_Premiere()
    {
        Assert.Null(Criar().Girar(Agulha, Premiere, 2));
        Assert.Equal(["frente Adobe Premiere Pro.exe"], _computador.Feitos);
        Assert.Equal(["+Direita", "-Direita", "modificadores soltos", "+Direita", "-Direita", "modificadores soltos"], _teclado.Eventos);
        Assert.Empty(_pausas);
    }

    [Fact]
    public void Giro_com_o_programa_fechado_explica_e_nao_aperta_nada()
    {
        Assert.Equal("Abra o Premiere no computador", Criar(computador: new ComputadorFalso { ProgramaAberto = false }).Girar(Agulha, Premiere, -1));
        Assert.Empty(_teclado.Eventos);
    }

    [Fact]
    public void Sem_o_plugin_a_agulha_mostra_passos_e_so_o_volume_mostra_porcentagem()
    {
        Assert.Equal(FuncaoDoGiratorio.Passos, Agulha.MedidaReal());
        Assert.Equal(FuncaoDoGiratorio.Porcentagem, Volume.MedidaReal());
    }
}

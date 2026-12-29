using Deck.Dominio;

namespace Deck.Servidor.Testes;

public sealed class CorretorDeAtalhosTestes
{
    private static readonly Configuracao Inicial = ArquivosEmbutidos.LerDados<Configuracao>("perfis-iniciais.json");

    private static Configuracao Criar(string perfil, string botao, Gestos gestos, FuncaoDoGiratorio? funcao = null) => new()
    {
        Versao = CorretorDeAtalhos.UltimaVersaoComErros,
        Perfis = [new Perfil(perfil, perfil, [], funcao is null ? [] : [funcao], [[new Botao(botao, "Meu nome", null, Botao.CorPadrao, gestos)]])],
    };

    private static Gestos Corrigir(string perfil, string botao, Gestos gestos) =>
        CorretorDeAtalhos.Corrigir(Criar(perfil, botao, gestos)).Perfis[0].Paginas[0][0].Gestos;

    [Theory]
    [InlineData("premiere", "premiere.tela-cheia", "toque", "Ctrl + `")]
    [InlineData("affinity", "affinity.formas", "toque", "M")]
    [InlineData("affinity", "affinity.desfazer", "segurar", "Ctrl + Y")]
    [InlineData("affinity", "affinity.bloquear", "segurar", "Ctrl + Shift + L")]
    public void Atalho_errado_de_fabrica_fica_igual_ao_dos_perfis_prontos(string perfil, string botao, string gesto, string errado)
    {
        var corrigido = Corrigir(perfil, botao, Gestos.Nenhum.Com(gesto, new Acao(Acao.Atalho, errado))).Obter(gesto)!.Valor;
        var pronto = Inicial.Perfis.Single(p => p.Id == perfil).TodosOsBotoes().Single(b => b.Id == botao).Gestos.Obter(gesto)!.Valor;
        Assert.NotEqual(errado, corrigido);
        Assert.Equal(pronto, corrigido);
    }

    [Fact]
    public void Atalho_que_a_pessoa_mudou_fica_como_esta()
    {
        var meu = new Gestos(new Acao(Acao.Atalho, "Ctrl + 9"), Segurar: new Acao(Acao.Texto, "Ctrl + Y"));
        Assert.Equal(meu, Corrigir("affinity", "affinity.formas", meu));
        Assert.Equal(meu, Corrigir("affinity", "affinity.desfazer", meu));
    }

    [Theory]
    [InlineData("premiere", "]", @"\")]
    [InlineData("premiere", "Ctrl + 9", "Ctrl + 9")]
    [InlineData("affinity", "]", "]")]
    public void Volume_do_clipe_so_muda_no_Premiere_e_se_estiver_como_veio(string perfil, string direita, string esperado)
    {
        var audio = new FuncaoDoGiratorio("Áudio", "passos", "[", direita, 3);
        Assert.Equal(esperado, CorretorDeAtalhos.Corrigir(Criar(perfil, "x", Gestos.Nenhum, audio)).Perfis[0].Giratorio[0].Direita);
    }

    [Fact]
    public void Arquivo_antigo_editado_abre_corrigido()
    {
        var texto = System.Text.Json.JsonSerializer.Serialize(Inicial with { Versao = 2, PerfisEditados = true }, Json.Opcoes).Replace("\"Ctrl + P\"", "\"Ctrl + `\"");
        var lida = new LeitorDeConfiguracao(Inicial).Ler(texto)!;
        Assert.Equal("Ctrl + P", lida.Perfis.SelectMany(perfil => perfil.TodosOsBotoes()).Single(botao => botao.Id == "premiere.tela-cheia").Gestos.Toque!.Valor);
    }
}
using Deck.Dominio;

namespace Deck.Servidor.Testes;

public class DeckTestes : IAsyncLifetime
{
    private readonly AmbienteDeTeste _ambiente = new();
    private CelularDeTeste _celular = null!;

    public async Task InitializeAsync()
    {
        await _ambiente.InitializeAsync();
        _celular = await _ambiente.ConectarCelular(await _ambiente.ParearCelular());
        await _celular.Esperar("estado"); // O primeiro pulso vem antes do estado.
    }

    public async Task DisposeAsync()
    {
        _celular.Dispose();
        await _ambiente.DisposeAsync();
    }

    private static readonly string[] CtrlC = ["+Ctrl", "+C", "-C", "-Ctrl", "modificadores soltos"];

    [Fact]
    public async Task Toque_aperta_o_atalho_e_confirma()
    {
        await _celular.Tocar("geral.copiar", 1);
        var resultado = await _celular.Esperar("resultado");
        Assert.Equal("Copiar: enviado", resultado!.Value.GetProperty("mensagem").GetString());
        Assert.Equal(CtrlC, _ambiente.Teclado.Eventos);
    }

    [Fact]
    public async Task Toque_repetido_executa_uma_vez()
    {
        await _celular.Tocar("geral.copiar", 1);
        await _celular.Tocar("geral.copiar", 1);
        await _celular.Tocar("nao-existe", 2);
        await _celular.Esperar("resultado");
        await _celular.Esperar("resultado");
        Assert.Equal(CtrlC, _ambiente.Teclado.Eventos);
    }

    [Fact]
    public async Task Toque_sem_pulso_recente_e_descartado()
    {
        await _celular.Tocar("geral.copiar", 1, pulso: 999);
        var resultado = await _celular.Esperar("resultado");
        Assert.False(resultado!.Value.GetProperty("enviado").GetBoolean());
        Assert.Empty(_ambiente.Teclado.Eventos);
    }

    [Theory]
    [InlineData("Ctrl + Alt + Delete")]
    [InlineData("C:\\Windows\\System32\\calc.exe")]
    [InlineData("obs.gravar")]
    public async Task Celular_nao_consegue_mandar_teclas_nem_comandos(string id)
    {
        await _celular.Tocar(id, 1);
        Assert.False((await _celular.Esperar("resultado"))!.Value.GetProperty("enviado").GetBoolean());
        Assert.Empty(_ambiente.Teclado.Eventos);
    }

    [Fact]
    public async Task Giratorio_rola_e_ignora_giro_repetido_ou_atrasado()
    {
        await _celular.Enviar(new { tipo = "girar", id = "windows", funcao = 1, passos = 2, numero = 1, pulso = 1 });
        await _celular.Enviar(new { tipo = "girar", id = "windows", funcao = 1, passos = 2, numero = 1, pulso = 1 });
        await _celular.Enviar(new { tipo = "girar", id = "windows", funcao = 1, passos = 5, numero = 2, pulso = 999 });
        await _celular.Tocar("nao-existe", 3); // A resposta mostra que os giros já foram tratados.
        await _celular.Esperar("resultado");
        Assert.Equal(["rolar 2"], _ambiente.Computador.Feitos);
    }

    [Fact]
    public async Task Volume_volta_com_o_valor_verdadeiro()
    {
        Assert.Equal(50, (await _celular.Esperar("pulso"))!.Value.GetProperty("volume").GetInt32());
        await _celular.Enviar(new { tipo = "girar", id = "windows", funcao = 0, passos = 3, numero = 1, pulso = 1 });
        Assert.Equal(65, (await _celular.Esperar("giro"))!.Value.GetProperty("volume").GetInt32());
    }

    [Theory]
    [InlineData("windows", 3)]
    [InlineData("windows", -1)]
    [InlineData("obs", 0)]
    [InlineData("Ctrl + W", 0)]
    public async Task Giro_de_funcao_desconhecida_nao_faz_nada(string id, int funcao)
    {
        await _celular.Enviar(new { tipo = "girar", id, funcao, passos = 1, numero = 1, pulso = 1 });
        Assert.NotNull((await _celular.Esperar("giro"))!.Value.GetProperty("mensagem").GetString());
        Assert.Empty(_ambiente.Computador.Feitos);
        Assert.Empty(_ambiente.Teclado.Eventos);
    }

    [Fact]
    public async Task Segurar_faz_a_segunda_acao_sem_o_toque()
    {
        await _celular.Tocar("premiere.desfazer", 1, gesto: "segurar");
        Assert.Equal("Refazer: enviado", (await _celular.Esperar("resultado"))!.Value.GetProperty("mensagem").GetString());
        Assert.Equal(["+Ctrl", "+Shift", "+Z"], _ambiente.Teclado.Eventos.Take(3));
        Assert.Single(_ambiente.Teclado.Eventos, "+Z");
    }

    [Fact]
    public async Task Tela_de_antes_da_atualizacao_recebe_a_versao_nova_e_e_desligada()
    {
        using var antiga = await _ambiente.ConectarCelular(await _ambiente.ParearCelular(), versao: "antiga");
        Assert.Equal(Paginas.Versao, (await antiga.Esperar("estado"))!.Value.GetProperty("versao").GetString());
        Assert.Null(await antiga.Esperar("pulso"));
    }

    [Fact]
    public async Task Botao_do_Premiere_procura_o_Premiere()
    {
        await _celular.Tocar("premiere.cortar", 1);
        Assert.True((await _celular.Esperar("resultado"))!.Value.GetProperty("enviado").GetBoolean());
        Assert.Equal(["frente Adobe Premiere Pro.exe"], _ambiente.Computador.Feitos);
    }

    [Fact]
    public async Task Troca_sozinho_quando_o_programa_muda()
    {
        _ambiente.Servidor.Painel.ProgramaMudou("Adobe Premiere Pro.exe");
        Assert.Equal("premiere", (await _celular.Esperar("estado"))!.Value.GetProperty("atual").GetString());
        _ambiente.Servidor.Painel.ProgramaMudou("notepad.exe");
        Assert.Equal("windows", (await _celular.Esperar("estado"))!.Value.GetProperty("atual").GetString());
    }

    [Fact]
    public async Task Explorador_aberto_mostra_a_segunda_pagina_da_tecla_Windows()
    {
        _ambiente.Servidor.Painel.ProgramaMudou("explorer.exe");
        var estado = (await _celular.Esperar("estado"))!.Value;
        Assert.Equal(("windows", 1), (estado.GetProperty("atual").GetString(), estado.GetProperty("pagina").GetInt32()));
        await _celular.Enviar(new { tipo = "fixar", id = "windows" });
        Assert.Equal(0, (await _celular.Esperar("estado"))!.Value.GetProperty("pagina").GetInt32());
    }

    [Fact]
    public async Task Estado_esconde_OBS_que_nao_existe_e_nao_conta_os_atalhos()
    {
        await _celular.Enviar(new { tipo = "fixar", id = "affinity" });
        var estado = (await _celular.Esperar("estado"))!.Value;
        var ids = estado.GetProperty("teclas").EnumerateArray().Select(tecla => tecla.GetProperty("id").GetString());
        Assert.Equal(["premiere", "affinity", "illustrator", "aplicativos", "windows"], ids);
        Assert.DoesNotContain("Ctrl", estado.ToString());
    }

    [Fact]
    public void Todos_os_botoes_prontos_tem_atalho_valido_e_desenho()
    {
        var icones = ArquivosEmbutidos.LerDados<Dictionary<string, string>>("icones.json");
        foreach (var botao in _ambiente.Servidor.Painel.Perfis.SelectMany(perfil => perfil.TodosOsBotoes()).Where(botao => !botao.EstaVazio()))
        {
            Assert.Contains(botao.Icone!, icones);
            foreach (var acao in botao.Gestos.Todos().Where(acao => acao.Tipo is Acao.Atalho or Acao.Sequencia)) Assert.NotEmpty(Sequencia.Ler(acao.Valor));
        }
        foreach (var funcao in _ambiente.Servidor.Painel.Perfis.SelectMany(perfil => perfil.Giratorio))
        {
            FuncaoDoGiratorio.Conferir(funcao.Esquerda);
            FuncaoDoGiratorio.Conferir(funcao.Direita);
        }
    }
}

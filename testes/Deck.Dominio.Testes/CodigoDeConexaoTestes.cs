namespace Deck.Dominio.Testes;

public class CodigoDeConexaoTestes
{
    private readonly RelogioFalso _relogio = new();
    private readonly CodigoDeConexao _codigo;
    private int _gerados = 1000;

    public CodigoDeConexaoTestes() => _codigo = new CodigoDeConexao(_relogio, () => (++_gerados).ToString());

    private void Errar(int vezes)
    {
        for (var i = 0; i < vezes; i++) _codigo.Tentar("0000");
    }

    [Fact]
    public void Codigo_certo_vale_para_uma_conexao()
    {
        var codigo = _codigo.Atual();
        Assert.Equal(RespostaDoCodigo.Certo, _codigo.Tentar(codigo));
        Assert.Equal(RespostaDoCodigo.Errado, _codigo.Tentar(codigo));
        Assert.NotEqual(codigo, _codigo.Atual());
    }

    [Fact]
    public void Vale_ate_pouco_antes_de_2_minutos()
    {
        var codigo = _codigo.Atual();
        _relogio.Avancar(CodigoDeConexao.Validade - TimeSpan.FromSeconds(1));
        Assert.Equal(RespostaDoCodigo.Certo, _codigo.Tentar(codigo));
    }

    [Fact]
    public void Vence_em_2_minutos()
    {
        var codigo = _codigo.Atual();
        _relogio.Avancar(CodigoDeConexao.Validade);
        Assert.Equal(RespostaDoCodigo.Errado, _codigo.Tentar(codigo));
    }

    [Fact]
    public void Sem_a_tela_aberta_nenhum_codigo_serve() =>
        Assert.Equal(RespostaDoCodigo.Errado, _codigo.Tentar("1001"));

    [Fact]
    public void Quinto_erro_bloqueia_e_troca_o_codigo()
    {
        var antigo = _codigo.Atual();
        Errar(4);
        Assert.Equal(antigo, _codigo.Atual());
        Assert.Equal(RespostaDoCodigo.Bloqueado, _codigo.Tentar("0000"));
        Assert.NotEqual(antigo, _codigo.Atual());
    }

    [Fact]
    public void Bloqueio_recusa_ate_o_codigo_certo_por_30_segundos()
    {
        Errar(5);
        var novo = _codigo.Atual();
        _relogio.Avancar(CodigoDeConexao.Bloqueio - TimeSpan.FromSeconds(1));
        Assert.Equal(RespostaDoCodigo.Bloqueado, _codigo.Tentar(novo));
        _relogio.Avancar(TimeSpan.FromSeconds(1));
        Assert.Equal(RespostaDoCodigo.Certo, _codigo.Tentar(novo));
    }

    [Fact]
    public void Esperar_o_codigo_vencer_nao_zera_os_erros()
    {
        Errar(4);
        _relogio.Avancar(CodigoDeConexao.Validade);
        _codigo.Atual();
        Assert.Equal(RespostaDoCodigo.Bloqueado, _codigo.Tentar("0000"));
    }
}

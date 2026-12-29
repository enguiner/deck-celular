namespace Deck.Dominio.Testes;

public class FiltroDeToquesTestes
{
    private readonly RelogioFalso _relogio = new();
    private readonly FiltroDeToques _filtro;

    public FiltroDeToquesTestes() => _filtro = new FiltroDeToques(_relogio);

    [Fact]
    public void Mesmo_toque_so_vale_uma_vez()
    {
        var pulso = _filtro.NovoPulso();
        Assert.Equal(Toque.Aceito, _filtro.Avaliar(1, pulso));
        Assert.Equal(Toque.Repetido, _filtro.Avaliar(1, pulso));
        Assert.Equal(Toque.Aceito, _filtro.Avaliar(2, pulso));
    }

    [Fact]
    public void Toque_que_ficou_preso_na_rede_e_descartado()
    {
        var pulso = _filtro.NovoPulso();
        _relogio.Avancar(FiltroDeToques.IdadeMaxima);
        Assert.Equal(Toque.Aceito, _filtro.Avaliar(1, pulso));
        _relogio.Avancar(TimeSpan.FromMilliseconds(1));
        Assert.Equal(Toque.Atrasado, _filtro.Avaliar(2, pulso));
    }

    [Fact]
    public void Pulso_inventado_e_descartado() => Assert.Equal(Toque.Atrasado, _filtro.Avaliar(1, 999));
}

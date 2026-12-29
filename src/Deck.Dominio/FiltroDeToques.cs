namespace Deck.Dominio;

public enum Toque { Aceito, Repetido, Atrasado }

/// <summary>
/// Impede que um toque execute duas vezes ou saia atrasado. O computador manda um pulso numerado por segundo
/// e cada toque traz o número do último pulso que o celular viu: pulso velho significa toque preso na rede.
/// </summary>
public sealed class FiltroDeToques(TimeProvider relogio)
{
    public static readonly TimeSpan IdadeMaxima = TimeSpan.FromSeconds(2.5);

    private readonly Lock _trava = new();
    private readonly Dictionary<long, DateTimeOffset> _pulsos = [];
    private long _ultimoPulso;
    private long _ultimoToque;

    public long NovoPulso()
    {
        lock (_trava)
        {
            var velhos = _pulsos.Where(pulso => !EhRecente(pulso.Value)).Select(pulso => pulso.Key).ToList();
            velhos.ForEach(velho => _pulsos.Remove(velho));
            _pulsos[++_ultimoPulso] = relogio.GetUtcNow();
            return _ultimoPulso;
        }
    }

    public Toque Avaliar(long numeroDoToque, long pulsoVisto)
    {
        lock (_trava)
        {
            if (numeroDoToque <= _ultimoToque) return Toque.Repetido;
            _ultimoToque = numeroDoToque;
            return _pulsos.TryGetValue(pulsoVisto, out var enviadoEm) && EhRecente(enviadoEm)
                ? Toque.Aceito
                : Toque.Atrasado;
        }
    }

    private bool EhRecente(DateTimeOffset enviadoEm) => relogio.GetUtcNow() - enviadoEm <= IdadeMaxima;
}

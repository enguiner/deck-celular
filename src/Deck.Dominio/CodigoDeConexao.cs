namespace Deck.Dominio;

public enum RespostaDoCodigo { Certo, Errado, Bloqueado }

/// <summary>
/// Código de 4 números que autoriza um celular. Só existe enquanto a tela "Conectar celular" o pede,
/// vale por 2 minutos e para uma conexão. Depois de 5 erros é trocado e há um bloqueio de 30 segundos.
/// </summary>
public sealed class CodigoDeConexao(TimeProvider relogio, Func<string> gerar)
{
    public static readonly TimeSpan Validade = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan Bloqueio = TimeSpan.FromSeconds(30);
    public const int MaximoDeErros = 5;

    private readonly Lock _trava = new();
    private string? _codigo;
    private DateTimeOffset _venceEm;
    private DateTimeOffset _bloqueadoAte;
    private int _erros;

    public string Atual()
    {
        lock (_trava)
        {
            if (!Vale()) Trocar();
            return _codigo!;
        }
    }

    public RespostaDoCodigo Tentar(string tentativa)
    {
        lock (_trava)
        {
            if (relogio.GetUtcNow() < _bloqueadoAte) return RespostaDoCodigo.Bloqueado;
            if (!Vale() || tentativa != _codigo) return RegistrarErro();
            Descartar();
            return RespostaDoCodigo.Certo;
        }
    }

    private bool Vale() => _codigo is not null && relogio.GetUtcNow() < _venceEm;

    private void Trocar()
    {
        // Os erros não zeram aqui: esperar o código vencer não pode dar novas tentativas.
        _codigo = gerar();
        _venceEm = relogio.GetUtcNow() + Validade;
    }

    private void Descartar()
    {
        _codigo = null;
        _erros = 0;
    }

    private RespostaDoCodigo RegistrarErro()
    {
        if (++_erros < MaximoDeErros) return RespostaDoCodigo.Errado;
        Descartar();
        _bloqueadoAte = relogio.GetUtcNow() + Bloqueio;
        return RespostaDoCodigo.Bloqueado;
    }
}

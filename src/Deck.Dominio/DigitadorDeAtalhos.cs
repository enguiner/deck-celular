namespace Deck.Dominio;

/// <summary>Aperta as teclas de um atalho e garante que nenhuma fique presa.</summary>
public sealed class DigitadorDeAtalhos(ITeclado teclado, Action<TimeSpan> esperar)
{
    private static readonly TimeSpan PausaEntreAtalhos = TimeSpan.FromMilliseconds(120);

    public void Digitar(IReadOnlyList<Passo> passos)
    {
        Atalho? anterior = null;
        foreach (var passo in passos)
        {
            if (passo.Atalho is null) esperar(passo.Pausa);
            else
            {
                if (anterior is not null) esperar(PausaEntreAtalhos);
                Digitar(passo.Atalho);
            }
            anterior = passo.Atalho; // Depois de uma pausa pedida, não precisa de outra.
        }
    }

    public void Escrever(string texto) => teclado.Escrever(texto);

    private void Digitar(Atalho atalho)
    {
        var apertadas = new Stack<Tecla>();
        try
        {
            foreach (var tecla in atalho.Teclas)
            {
                // Entra na pilha antes: se o envio falhar no meio, soltar uma tecla a mais não faz mal.
                apertadas.Push(tecla);
                teclado.Pressionar(tecla);
            }
        }
        catch
        {
            // Os erros de soltar não podem esconder o erro que veio primeiro.
            SoltarTodas(apertadas);
            throw;
        }

        var erros = SoltarTodas(apertadas);
        if (erros.Count > 0) throw new AggregateException("Falha ao soltar as teclas", erros);
    }

    private List<Exception> SoltarTodas(Stack<Tecla> apertadas)
    {
        var erros = new List<Exception>();
        foreach (var tecla in apertadas) Tentar(() => teclado.Soltar(tecla), erros);
        Tentar(teclado.SoltarModificadores, erros);
        return erros;
    }

    private static void Tentar(Action acao, List<Exception> erros)
    {
        try { acao(); }
        catch (Exception erro) { erros.Add(erro); }
    }
}

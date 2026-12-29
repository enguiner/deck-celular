using Deck.Dominio;

namespace Deck.Servidor;

/// <summary>Diz quais teclas estão acesas no celular e o volume verdadeiro de cada som do OBS.</summary>
public static class LuzesDoDeck
{
    private const string Ligada = "ligada";
    private const string Gravando = "gravando";
    private const string AoVivo = "ao-vivo";
    private const string Confirmar = "confirmar";

    public static object Descrever(IReadOnlyList<TeclaDePrograma> teclas, ControleDoObs obs)
    {
        var estado = obs.Estado;
        return new
        {
            Tipo = "luzes",
            Teclas = estado is null ? [] : Acesas(teclas, estado, obs.EsperandoConfirmar),
            Volumes = estado is null ? [] : Volumes(teclas, estado),
        };
    }

    private static Dictionary<string, string> Acesas(IReadOnlyList<TeclaDePrograma> teclas, EstadoDoObs estado, bool esperando) =>
        teclas.SelectMany(tecla => tecla.Paginas).SelectMany(pagina => pagina.Botoes)
            .Where(botao => botao.Gestos.Toque is { Tipo: Acao.Obs })
            .Select(botao => (botao.Id, Luz: Luz(ComandoDoObs.Ler(botao.Gestos.Toque!.Valor), estado, esperando)))
            .Where(item => item.Luz is not null)
            .ToDictionary(item => item.Id, item => item.Luz!);

    private static string? Luz(ComandoDoObs comando, EstadoDoObs estado, bool esperando) => comando.Ordem switch
    {
        OrdemAoObs.Cena when estado.Cena == comando.Alvo => Ligada,
        OrdemAoObs.Mudo when estado.Sons.GetValueOrDefault(comando.Canal) is { Mudo: true } => Ligada,
        OrdemAoObs.Fonte when estado.Fonte(comando.Alvo) is { Visivel: true } => Ligada,
        OrdemAoObs.Gravacao when estado.Gravando => Gravando,
        OrdemAoObs.Transmissao when estado.AoVivo => AoVivo,
        OrdemAoObs.Transmissao when esperando => Confirmar,
        _ => null,
    };

    /// <summary>A chave é a tecla de programa e a posição da função, como "obs/0".</summary>
    private static Dictionary<string, int> Volumes(IReadOnlyList<TeclaDePrograma> teclas, EstadoDoObs estado) =>
        teclas.SelectMany(tecla => tecla.Principal.Giratorio.Select((funcao, indice) => (Chave: $"{tecla.Id}/{indice}", Canal: funcao.SomDoObs())))
            .Where(item => item.Canal is { } canal && estado.Sons.ContainsKey(canal))
            .ToDictionary(item => item.Chave, item => estado.Sons[item.Canal!.Value].Volume);
}

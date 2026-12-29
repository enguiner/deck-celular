using System.Collections.Concurrent;

namespace Deck.Servidor;

public sealed class CelularesConectados
{
    private readonly ConcurrentDictionary<ConexaoDoCelular, string> _conexoes = new();
    private readonly Preferencias _preferencias;

    public CelularesConectados(PainelDoDeck painel, Preferencias preferencias)
    {
        _preferencias = preferencias;
        painel.Mudou += () => _ = Task.WhenAll(_conexoes.Keys.Select(conexao => conexao.EnviarEstado()));
        // Uma edição pode mudar o que cada tecla acende.
        painel.Mudou += () => _ = Task.WhenAll(_conexoes.Keys.Select(conexao => conexao.EnviarLuzes()));
        painel.LuzesMudaram += () => _ = Task.WhenAll(_conexoes.Keys.Select(conexao => conexao.EnviarLuzes()));
        painel.AgulhaMudou += () => _ = Task.WhenAll(_conexoes.Keys.Select(conexao => conexao.EnviarAgulha()));
    }

    public int Quantidade => _conexoes.Count;

    public bool EstaConectado(string id) => _conexoes.Values.Contains(id);

    public async Task Atender(ConexaoDoCelular conexao, string id, CancellationToken parar)
    {
        _conexoes[conexao] = id;
        try
        {
            // Ele pode ter sido removido entre a conferência da chave e a entrada nesta lista.
            if (_preferencias.Celulares.Any(celular => celular.Id == id)) await conexao.Atender(parar);
            else await conexao.Desautorizar();
        }
        finally { _conexoes.TryRemove(conexao, out _); }
    }

    /// <summary>Apaga a chave de um celular e derruba só ele.</summary>
    public Task Remover(string id)
    {
        _preferencias.EsquecerCelular(id);
        return Task.WhenAll(_conexoes.Where(item => item.Value == id).Select(item => item.Key.Desautorizar()));
    }

    /// <summary>Apaga todas as chaves e derruba quem está ligado. Para voltar, só com um código novo.</summary>
    public Task DesconectarTodos()
    {
        _preferencias.EsquecerCelulares();
        return Task.WhenAll(_conexoes.Keys.Select(conexao => conexao.Desautorizar()));
    }
}

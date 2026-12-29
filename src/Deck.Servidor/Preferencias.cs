using System.Security.Cryptography;
using System.Text;
using Deck.Dominio;

namespace Deck.Servidor;

/// <summary>Configuração em uso. Toda mudança é gravada na hora.</summary>
public sealed class Preferencias(RepositorioDeConfiguracao repositorio) : ILocaisEscolhidos
{
    private readonly Lock _trava = new();
    private Configuracao _atual = repositorio.Carregar();

    public IReadOnlyList<Perfil> Perfis => _atual.Perfis;
    public string? EnderecoPreferido => _atual.EnderecoPreferido;
    public bool TemCelularAutorizado => _atual.Celulares.Count > 0;
    public IReadOnlyList<CelularAutorizado> Celulares => _atual.Celulares;

    public void PreferirEndereco(string endereco) => Mudar(atual => atual with { EnderecoPreferido = endereco });

    public string? Obter(string chave) => _atual.Locais.GetValueOrDefault(chave);

    public void Guardar(string chave, string caminho) =>
        Mudar(atual => atual with { Locais = new Dictionary<string, string>(atual.Locais) { [chave] = caminho } });

    public void Esquecer(string chave)
    {
        if (Obter(chave) is null) return;
        Mudar(atual => atual with { Locais = atual.Locais.Where(local => local.Key != chave).ToDictionary() });
    }

    public void MudarPerfis(Func<IReadOnlyList<Perfil>, IReadOnlyList<Perfil>> mudanca) =>
        Mudar(atual => atual with { Perfis = mudanca(atual.Perfis), PerfisEditados = true });

    /// <summary>Cria a chave que o celular guarda. No computador fica só o resumo dela.</summary>
    /// <param name="anterior">Chave que o mesmo celular já tinha, para ele não aparecer duas vezes na lista.</param>
    public string AutorizarCelular(string nome = CelularAutorizado.SemNome, string? anterior = null)
    {
        var chave = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var antigo = ProcurarCelular(anterior);
        Mudar(atual => atual with
        {
            Celulares = [.. atual.Celulares.Where(celular => celular.Resumo != antigo?.Resumo), new CelularAutorizado(Resumir(chave), nome)],
        });
        return chave;
    }

    /// <returns>Nulo quando a chave não vale.</returns>
    public CelularAutorizado? ProcurarCelular(string? chave)
    {
        if (string.IsNullOrEmpty(chave)) return null;
        var resumo = Resumir(chave);
        return _atual.Celulares.FirstOrDefault(celular => celular.Resumo == resumo);
    }

    /// <summary>Grava no máximo uma vez por dia para cada celular.</summary>
    public void AnotarUso(CelularAutorizado usado, string nome, DateOnly dia)
    {
        var novo = usado with { Nome = nome == CelularAutorizado.SemNome ? usado.Nome : nome, UltimoUso = dia };
        if (novo == usado) return;
        Mudar(atual => atual with { Celulares = [.. atual.Celulares.Select(celular => celular.Resumo == usado.Resumo ? novo : celular)] });
    }

    public void EsquecerCelular(string id) => Mudar(atual => atual with { Celulares = [.. atual.Celulares.Where(celular => celular.Id != id)] });

    public void EsquecerCelulares() => Mudar(atual => atual with { Celulares = [] });

    private void Mudar(Func<Configuracao, Configuracao> mudanca)
    {
        lock (_trava)
        {
            var nova = mudanca(_atual);
            repositorio.Salvar(nova);
            _atual = nova;
        }
    }

    private static string Resumir(string chave) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(chave)));
}

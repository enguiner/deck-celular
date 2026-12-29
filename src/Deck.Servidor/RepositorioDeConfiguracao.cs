using System.Text.Json;
using Deck.Dominio;

namespace Deck.Servidor;

public sealed class RepositorioDeConfiguracao(string caminho, Configuracao inicial, TimeProvider relogio)
{
    private const int CopiasGuardadas = 10;

    private string PastaDasCopias => Path.Combine(Path.GetDirectoryName(caminho)!, "copias");

    public Configuracao Carregar() => ComAplicativos(Ler());

    /// <summary>Quem já usava o Deck ganha a área de aplicativos sem perder nada do que mudou.</summary>
    private Configuracao ComAplicativos(Configuracao lida)
    {
        if (lida.Perfis.Any(perfil => perfil.Id == Perfil.IdAplicativos)) return lida;
        return lida with { Perfis = [.. lida.Perfis, .. inicial.Perfis.Where(perfil => perfil.Id == Perfil.IdAplicativos)] };
    }

    private Configuracao Ler()
    {
        if (!File.Exists(caminho)) return inicial;
        var salva = new LeitorDeConfiguracao(inicial).Ler(File.ReadAllText(caminho));
        if (salva is null)
        {
            File.Copy(caminho, $"{caminho}.corrompido-{DateTime.Now:yyyyMMdd-HHmmss-fff}", overwrite: true);
            return inicial;
        }
        if (salva.Versao >= inicial.Versao) return salva;
        GuardarCopia($"perfis-versao-{salva.Versao}.json");
        return salva with { Versao = inicial.Versao, Perfis = JuntarPerfis(salva) };
    }

    /// <summary>Grava em um arquivo temporário e troca: uma queda de energia não deixa o arquivo pela metade.</summary>
    public void Salvar(Configuracao configuracao)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(caminho)!);
        GuardarCopiaDoDia();
        var temporario = caminho + ".tmp";
        using (var arquivo = File.Create(temporario))
        {
            JsonSerializer.Serialize(arquivo, configuracao, Json.Opcoes);
            arquivo.Flush(flushToDisk: true);
        }
        File.Move(temporario, caminho, overwrite: true);
    }

    /// <summary>Perfis que a pessoa editou ficam como estão e ganham só os que ainda não existiam.</summary>
    private IReadOnlyList<Perfil> JuntarPerfis(Configuracao salva) => salva.PerfisEditados
        ? [.. salva.Perfis, .. inicial.Perfis.Where(novo => salva.Perfis.All(perfil => perfil.Id != novo.Id))]
        : inicial.Perfis;

    /// <summary>A primeira gravação de cada dia guarda antes o arquivo como ele estava.</summary>
    private void GuardarCopiaDoDia()
    {
        var nome = $"perfis-{relogio.GetLocalNow():yyyy-MM-dd}.json";
        if (!File.Exists(caminho) || File.Exists(Path.Combine(PastaDasCopias, nome))) return;
        GuardarCopia(nome);
        foreach (var antiga in Directory.GetFiles(PastaDasCopias, "perfis-????-??-??.json").Order().SkipLast(CopiasGuardadas)) File.Delete(antiga);
    }

    private void GuardarCopia(string nome)
    {
        Directory.CreateDirectory(PastaDasCopias);
        File.Copy(caminho, Path.Combine(PastaDasCopias, nome), overwrite: true);
    }
}

using System.Xml.Linq;
using Deck.Dominio;

namespace Deck.Windows;

/// <summary>Programas do Menu Iniciar com o nome do executável, que é como o Deck reconhece o programa aberto.</summary>
public sealed class CatalogoDeProgramas(SynchronizationContext bandeja) : ICatalogoDeProgramas
{
    private static readonly string PastaDoWindows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

    /// <summary>O próprio Deck e os que só abrem outro programa: o Deck nunca os veria na frente.</summary>
    private static readonly HashSet<string> Ignorados = new(StringComparer.OrdinalIgnoreCase)
    {
        "Deck.exe", "chrome_proxy.exe", "msedge_proxy.exe", "PWALauncher.exe", "Update.exe",
    };

    public IReadOnlyList<ProgramaInstalado> Listar()
    {
        IReadOnlyList<ItemDoMenuIniciar> itens = [];
        bandeja.Send(_ => itens = ListarItens(), null);
        return itens.Select(item => new ProgramaInstalado(item.Nome, item.Processo)).ToList();
    }

    /// <summary>Precisa de uma thread STA, como a da bandeja.</summary>
    internal static IReadOnlyList<ItemDoMenuIniciar> ListarItens()
    {
        var achados = new List<ItemDoMenuIniciar>();
        dynamic windows = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
        foreach (var item in windows.NameSpace("shell:AppsFolder").Items())
            if (ExecutavelDe(item) is string caminho) achados.Add(new ItemDoMenuIniciar((string)item.Name, caminho, (string)item.Path));
        // Um programa com vários atalhos ("OneNote" e "Sticky Notes") fica com o de nome mais curto.
        return achados.GroupBy(item => item.Processo, StringComparer.OrdinalIgnoreCase)
            .Select(grupo => grupo.OrderBy(item => item.Nome.Length).First()).ToList();
    }

    public string? Escolher(string nome)
    {
        string? caminho = null;
        var titulo = nome.Length == 0 ? "Escolha o programa" : $"Mostre onde está o programa {nome}";
        bandeja.Send(_ =>
        {
            using var janela = new OpenFileDialog { Title = titulo, Filter = "Programas (*.exe;*.lnk)|*.exe;*.lnk" };
            using var dona = new Form { TopMost = true };
            if (janela.ShowDialog(dona) == DialogResult.OK) caminho = janela.FileName;
        }, null);
        return caminho;
    }

    private static string? ExecutavelDe(dynamic item)
    {
        var caminho = item.ExtendedProperty("System.Link.TargetParsingPath") as string
            ?? DaMicrosoftStore((string)item.Path, item.ExtendedProperty("System.AppUserModel.PackageInstallPath") as string);
        // As ferramentas do próprio Windows (cmd, regedit...) só encheriam a lista.
        if (caminho is null || !caminho.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            || caminho.StartsWith(PastaDoWindows, StringComparison.OrdinalIgnoreCase)) return null;
        return Ignorados.Contains(Path.GetFileName(caminho)) ? null : caminho;
    }

    /// <summary>
    /// O endereço é "Familia!Aplicativo", e o manifesto do pacote diz o executável. Aplicativos no formato antigo
    /// ficam de fora: a janela deles pertence a outro programa do Windows, e o Deck não os reconheceria.
    /// </summary>
    private static string? DaMicrosoftStore(string endereco, string? pasta)
    {
        if (pasta is null) return null;
        try
        {
            var manifesto = XDocument.Load(Path.Combine(pasta, "AppxManifest.xml"));
            var aplicativo = manifesto.Descendants().FirstOrDefault(item =>
                item.Name.LocalName == "Application" && (string?)item.Attribute("Id") == endereco[(endereco.IndexOf('!') + 1)..]);
            var comum = (string?)aplicativo?.Attribute("EntryPoint") == "Windows.FullTrustApplication"
                || aplicativo?.Attributes().Any(item => item.Name.LocalName == "TrustLevel" && item.Value == "mediumIL") == true;
            return comum && (string?)aplicativo!.Attribute("Executable") is { } executavel ? Path.Combine(pasta, executavel) : null;
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException or System.Xml.XmlException)
        {
            return null;
        }
    }
}

/// <param name="Caminho">Onde está o executável.</param>
/// <param name="Endereco">Nome do item dentro de shell:AppsFolder.</param>
internal sealed record ItemDoMenuIniciar(string Nome, string Caminho, string Endereco)
{
    public string Processo => Path.GetFileName(Caminho);
}

using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Deck.Dominio;

namespace Deck.Windows;

/// <summary>Abre programas e pastas e bloqueia o PC. Janelas e o catálogo de programas usam a thread da bandeja.</summary>
public sealed class ComputadorWindows(ILocaisEscolhidos locais, SynchronizationContext bandeja) : IComputador
{
    private const string Downloads = "Downloads";
    private static readonly Guid PastaDownloads = new("374DE290-123F-4565-9164-39C4925E467B");

    private bool _perguntando;
    private IReadOnlyList<ItemDoMenuIniciar> _aplicativos = [];

    public bool ProgramaAtivoEhAdministrador() => ProgramaEmPrimeiroPlano.EhAdministrador();

    public bool TrazerParaFrente(IReadOnlyList<string> processos) => JanelaDoPrograma.TrazerParaFrente(processos);

    public bool VoltarAoProgramaAnterior() => JanelaDoPrograma.VoltarAAnterior();

    public void Rolar(int passos)
    {
        PonteiroDoMouse.LevarAoProgramaAtivo();
        RodaDoMouse.Girar(passos);
    }

    public int? Volume() => VolumeDoWindows.Ler();

    public void MudarVolume(int pontos) => VolumeDoWindows.Mudar(pontos);

    /// <summary>Confere de novo o endereço: o arquivo de perfis pode ter sido mudado fora do Deck.</summary>
    public void AbrirSite(string endereco)
    {
        var site = new Uri(endereco);
        if (site.Scheme is not ("http" or "https")) throw new InvalidOperationException("Endereço que não é da internet");
        Abrir(site.AbsoluteUri);
    }

    public void Bloquear()
    {
        if (!LockWorkStation()) throw new Win32Exception(Marshal.GetLastPInvokeError());
    }

    public Abertura AbrirPrograma(string nome)
    {
        var chave = $"programa.{nome}";
        if (locais.Obter(chave) is { } escolhido && File.Exists(escolhido)) return Abrir(escolhido);
        if (ProcurarInstalado(nome) is { } instalado) return Abrir("explorer.exe", $@"shell:AppsFolder\{instalado}");
        return Perguntar(chave, () => EscolherPrograma(nome));
    }

    public Abertura AbrirAplicativo(string processo)
    {
        if (JanelaDoPrograma.TrazerParaFrente([processo])) return Abertura.Aberto;
        if (processo.Equals(Aplicativo.Explorador, StringComparison.OrdinalIgnoreCase)) return Abrir(Aplicativo.Explorador);
        var chave = Aplicativo.ChaveDoLocal(processo);
        if (locais.Obter(chave) is { } escolhido && File.Exists(escolhido)) return Abrir(escolhido);
        if (ProcurarAplicativo(processo) is { } instalado) return Abrir("explorer.exe", $@"shell:AppsFolder\{instalado.Endereco}");
        return Perguntar(chave, () => EscolherPrograma(processo));
    }

    public Abertura AbrirPasta(string idDoBotao, string pasta)
    {
        if (pasta.Equals(Downloads, StringComparison.OrdinalIgnoreCase)) return Abrir(SHGetKnownFolderPath(PastaDownloads, 0, 0));
        if (Path.IsPathFullyQualified(pasta) && Directory.Exists(pasta)) return Abrir(pasta);
        if (locais.Obter(idDoBotao) is { } escolhida && Directory.Exists(escolhida)) return Abrir(escolhida);
        return Perguntar(idDoBotao, EscolherPasta);
    }

    private static Abertura Abrir(string caminho, string argumentos = "")
    {
        using var _ = Process.Start(new ProcessStartInfo(caminho, argumentos) { UseShellExecute = true });
        return Abertura.Aberto;
    }

    /// <summary>Procura na mesma lista do Menu Iniciar, que inclui os programas da Microsoft Store.</summary>
    private string? ProcurarInstalado(string nome)
    {
        string? endereco = null;
        bandeja.Send(_ =>
        {
            dynamic windows = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
            var instalados = new Dictionary<string, string>();
            foreach (var item in windows.NameSpace("shell:AppsFolder").Items()) instalados[(string)item.Name] = (string)item.Path;
            if (BuscaDePrograma.MaisParecido(instalados.Keys, nome) is { } achado) endereco = instalados[achado];
        }, null);
        return endereco;
    }

    /// <summary>Ler o Menu Iniciar demora: a lista só é lida de novo quando o aplicativo não está nela ou mudou de lugar.</summary>
    private ItemDoMenuIniciar? ProcurarAplicativo(string processo)
    {
        ItemDoMenuIniciar? Achar() => _aplicativos.FirstOrDefault(item =>
            item.Processo.Equals(processo, StringComparison.OrdinalIgnoreCase) && File.Exists(item.Caminho));
        if (Achar() is { } conhecido) return conhecido;
        bandeja.Send(_ => _aplicativos = CatalogoDeProgramas.ListarItens(), null);
        return Achar();
    }

    /// <summary>Abre a pergunta no computador sem prender o celular. Só uma janela por vez.</summary>
    private Abertura Perguntar(string chave, Func<string?> escolher)
    {
        bandeja.Post(_ =>
        {
            if (_perguntando) return;
            _perguntando = true;
            try
            {
                if (escolher() is { } caminho) locais.Guardar(chave, caminho);
            }
            finally { _perguntando = false; }
        }, null);
        return Abertura.EscolherNoComputador;
    }

    private static string? EscolherPasta()
    {
        using var janela = new FolderBrowserDialog
        {
            Description = "Escolha a pasta que o botão do celular vai abrir",
            UseDescriptionForTitle = true,
        };
        return MostrarNaFrente(janela) ? janela.SelectedPath : null;
    }

    private static string? EscolherPrograma(string nome)
    {
        using var janela = new OpenFileDialog
        {
            Title = $"Não achei o {nome}. Escolha o programa",
            Filter = "Programas (*.exe;*.lnk)|*.exe;*.lnk",
            DereferenceLinks = false,
        };
        return MostrarNaFrente(janela) ? janela.FileName : null;
    }

    private static bool MostrarNaFrente(CommonDialog janela)
    {
        using var dona = new Form { TopMost = true };
        return janela.ShowDialog(dona) == DialogResult.OK;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool LockWorkStation();

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, PreserveSig = false)]
    private static extern string SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid pasta, uint opcoes, nint usuario);
}

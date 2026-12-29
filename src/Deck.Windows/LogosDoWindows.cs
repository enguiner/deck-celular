using Deck.Dominio;

namespace Deck.Windows;

/// <summary>
/// Guarda em %APPDATA%\Deck\icones o logo de cada programa, tirado do próprio Windows. O nome do arquivo leva a data
/// do executável ("premiere@123.png"), para o logo ser buscado de novo quando o programa mudar de versão.
/// </summary>
public sealed class LogosDoWindows(string pasta, SynchronizationContext bandeja) : ILogosDosProgramas
{
    private const string Trocado = "@trocado-";
    private const int TamanhoMaximo = 2 * 1024 * 1024;

    private static readonly Dictionary<string, string> Tipos = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = "image/png", [".ico"] = "image/x-icon", [".svg"] = "image/svg+xml",
    };

    private readonly Lock _trava = new();
    private readonly HashSet<string> _procurados = [];

    public event Action? Mudou;

    /// <summary>Cada programa é procurado uma vez por abertura do Deck, sem prender quem chamou.</summary>
    public void Atualizar(IReadOnlyList<ProgramaComLogo> programas)
    {
        List<ProgramaComLogo> novos;
        lock (_trava) novos = programas.Where(programa => _procurados.Add(programa.Id)).ToList();
        if (novos.Count == 0) return;
        var busca = new Thread(() => Buscar(novos)) { IsBackground = true };
        busca.SetApartmentState(ApartmentState.STA); // A lista do Menu Iniciar exige.
        busca.Start();
    }

    public string? Carimbo(string id) =>
        Arquivo(id) is { } arquivo ? Path.GetFileNameWithoutExtension(arquivo).Split('@')[1] : null;

    public Imagem? Ler(string id) =>
        Arquivo(id) is { } arquivo ? new Imagem(File.ReadAllBytes(arquivo), Tipos[Path.GetExtension(arquivo)]) : null;

    public bool Trocar(string id)
    {
        if (!IdValido(id) || EscolherImagem() is not { } escolhida) return false;
        if (new FileInfo(escolhida).Length > TamanhoMaximo) throw new EdicaoInvalida("Escolha uma imagem de até 2 MB.");
        Directory.CreateDirectory(pasta);
        foreach (var antiga in Arquivos(id).Where(FoiTrocado)) File.Delete(antiga);
        File.Copy(escolhida, Path.Combine(pasta, $"{id}{Trocado}{DateTime.UtcNow.Ticks}{Path.GetExtension(escolhida).ToLowerInvariant()}"));
        Mudou?.Invoke();
        return true;
    }

    private void Buscar(IReadOnlyList<ProgramaComLogo> programas)
    {
        try
        {
            Directory.CreateDirectory(pasta);
            var itens = CatalogoDeProgramas.ListarItens();
            var guardados = programas.Count(programa => Guardar(programa, itens));
            if (guardados > 0) Mudou?.Invoke();
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
        {
            // Sem o logo, a tecla mostra a primeira letra do nome. Na próxima abertura o Deck tenta de novo.
        }
    }

    /// <returns>Falso quando não achou o programa ou o logo guardado já é o desta versão.</returns>
    private bool Guardar(ProgramaComLogo programa, IReadOnlyList<ItemDoMenuIniciar> itens)
    {
        if (Localizar(programa, itens) is not { } achado) return false;
        var destino = Path.Combine(pasta, $"{programa.Id}@{File.GetLastWriteTimeUtc(achado.Executavel).Ticks}.png");
        if (File.Exists(destino)) return false;
        if (LogoDoArquivo.Ler(achado.Origem) is not { } logo) return false;
        using (logo) logo.Save(destino, System.Drawing.Imaging.ImageFormat.Png);
        foreach (var antigo in Arquivos(programa.Id).Where(arquivo => arquivo != destino && !FoiTrocado(arquivo))) File.Delete(antigo);
        return true;
    }

    private static (string Origem, string Executavel)? Localizar(ProgramaComLogo programa, IReadOnlyList<ItemDoMenuIniciar> itens)
    {
        if (programa.Caminho is { } mostrado && File.Exists(mostrado)) return (mostrado, mostrado);
        foreach (var processo in programa.Processos)
        {
            if (itens.FirstOrDefault(item => item.Processo.Equals(processo, StringComparison.OrdinalIgnoreCase)) is { } item)
                return ($@"shell:AppsFolder\{item.Endereco}", item.Caminho);
            var doWindows = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), processo);
            if (File.Exists(doWindows)) return (doWindows, doWindows);
        }
        return null;
    }

    private string? EscolherImagem()
    {
        string? escolhida = null;
        bandeja.Send(_ =>
        {
            using var janela = new OpenFileDialog { Title = "Escolha a imagem da tecla", Filter = "Imagens (*.png;*.ico;*.svg)|*.png;*.ico;*.svg" };
            using var dona = new Form { TopMost = true };
            if (janela.ShowDialog(dona) == DialogResult.OK) escolhida = janela.FileName;
        }, null);
        return escolhida is not null && Tipos.ContainsKey(Path.GetExtension(escolhida)) ? escolhida : null;
    }

    private string? Arquivo(string id) =>
        Arquivos(id).OrderByDescending(FoiTrocado).ThenByDescending(arquivo => arquivo).FirstOrDefault();

    private string[] Arquivos(string id) =>
        IdValido(id) && Directory.Exists(pasta) ? Directory.GetFiles(pasta, $"{id}@*") : [];

    private static bool FoiTrocado(string arquivo) => arquivo.Contains(Trocado, StringComparison.Ordinal);

    /// <summary>O id vem do endereço da página e vira nome de arquivo: nada de pontos, barras ou curingas.</summary>
    private static bool IdValido(string id) => id.Length > 0 && id.All(letra => char.IsAsciiLetterOrDigit(letra) || letra == '-');
}

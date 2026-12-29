using Deck.Dominio;

namespace Deck.Windows;

/// <summary>Janelas do Windows para guardar e abrir o arquivo de teclas. Usam a thread da bandeja.</summary>
public sealed class EscolhaDeArquivo(SynchronizationContext bandeja) : IEscolhaDeArquivo
{
    private const string Filtro = "Teclas do Deck (*.json)|*.json";

    public string? ParaGuardar(string nomeSugerido) => Mostrar(() => new SaveFileDialog
    {
        Title = "Onde guardar as teclas do Deck",
        Filter = Filtro,
        FileName = nomeSugerido,
        InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
    });

    public string? ParaAbrir() => Mostrar(() => new OpenFileDialog
    {
        Title = "Escolha o arquivo de teclas do Deck",
        Filter = Filtro,
        InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
    });

    private string? Mostrar(Func<FileDialog> criar)
    {
        string? caminho = null;
        bandeja.Send(_ =>
        {
            using var janela = criar();
            using var dona = new Form { TopMost = true };
            if (janela.ShowDialog(dona) == DialogResult.OK) caminho = janela.FileName;
        }, null);
        return caminho;
    }
}

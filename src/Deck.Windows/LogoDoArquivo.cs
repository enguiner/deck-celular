using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Deck.Windows;

/// <summary>Pede ao Windows a imagem de um programa no maior tamanho (256 × 256), com fundo transparente.</summary>
internal static class LogoDoArquivo
{
    private const int Lado = 256;
    private const int SoOIcone = 0x04;

    /// <param name="origem">Caminho de um arquivo ou item de shell:AppsFolder.</param>
    /// <returns>Nulo quando o Windows não tem a imagem.</returns>
    public static Bitmap? Ler(string origem)
    {
        if (SHCreateItemFromParsingName(origem, 0, typeof(IFabricaDeImagens).GUID, out var item) != 0) return null;
        if (((IFabricaDeImagens)item).GetImage(new Size(Lado, Lado), SoOIcone, out var imagem) != 0) return null;
        try { return Copiar(imagem); }
        finally { DeleteObject(imagem); }
    }

    /// <summary>O caminho comum (Image.FromHbitmap) perderia a transparência.</summary>
    private static Bitmap? Copiar(nint imagem)
    {
        if (GetObject(imagem, Marshal.SizeOf<DadosDaImagem>(), out var dados) == 0 || dados.BitsPorPonto != 32 || dados.Pontos == 0) return null;
        using var original = new Bitmap(dados.Largura, dados.Altura, dados.BytesPorLinha, PixelFormat.Format32bppPArgb, dados.Pontos);
        var copia = new Bitmap(original.Width, original.Height, PixelFormat.Format32bppArgb);
        using (var pintor = Graphics.FromImage(copia)) pintor.DrawImage(original, 0, 0, original.Width, original.Height);
        copia.RotateFlip(RotateFlipType.RotateNoneFlipY); // O Windows guarda as linhas de baixo para cima.
        return copia;
    }

    [ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFabricaDeImagens
    {
        [PreserveSig] int GetImage(Size tamanho, int opcoes, out nint imagem);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DadosDaImagem
    {
        public int Tipo, Largura, Altura, BytesPorLinha;
        public short Planos, BitsPorPonto;
        public nint Pontos;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(
        string caminho, nint contexto, [MarshalAs(UnmanagedType.LPStruct)] Guid tipo, [MarshalAs(UnmanagedType.IUnknown)] out object item);

    [DllImport("gdi32.dll")]
    private static extern int GetObject(nint objeto, int tamanho, out DadosDaImagem dados);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(nint objeto);
}

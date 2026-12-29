using System.Diagnostics;
using Microsoft.Win32;

namespace Deck.Windows;

/// <summary>Mostra as telas do PC em uma janela limpa do Edge ou, sem ele, no navegador padrão.</summary>
public sealed class JanelaDoPc(int porta)
{
    private const string LocalDoEdge = @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe";

    public void Abrir(string caminho, Size tamanho)
    {
        var endereco = $"http://127.0.0.1:{porta}{caminho}";
        var edge = Registry.LocalMachine.OpenSubKey(LocalDoEdge)?.GetValue(null) as string;
        var pedido = File.Exists(edge)
            ? new ProcessStartInfo(edge, $"--app={endereco} --window-size={tamanho.Width},{tamanho.Height}")
            : new ProcessStartInfo(endereco) { UseShellExecute = true };
        using var _ = Process.Start(pedido);
    }
}

using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using Deck.Dominio;

namespace Deck.Windows;

public sealed class RedeDoWindows : IRedeDoComputador
{
    private const int Publica = 0;
    private static readonly Guid GerenteDeRedes = new("DCB00C01-570F-4A9B-8D69-199FDBA5723B");
    private static readonly TimeSpan Validade = TimeSpan.FromSeconds(5);

    private readonly Lock _trava = new();
    private (string? Endereco, bool Publica, DateTime Ate) _ultima;

    /// <summary>A tela pergunta a cada segundo, e o Windows só é consultado de tempos em tempos.</summary>
    public bool EstaComoPublica(string? endereco)
    {
        lock (_trava)
        {
            if (_ultima.Endereco != endereco || DateTime.UtcNow >= _ultima.Ate)
                _ultima = (endereco, Consultar(endereco), DateTime.UtcNow + Validade);
            return _ultima.Publica;
        }
    }

    public void AbrirConfiguracao()
    {
        using var _ = Process.Start(new ProcessStartInfo("ms-settings:network-status") { UseShellExecute = true });
    }

    /// <summary>Olha só a rede do celular: uma rede virtual pública, como a de uma VPN, não atrapalha.</summary>
    private static bool Consultar(string? endereco)
    {
        try
        {
            if (Adaptador(endereco) is not { } adaptador) return false;
            dynamic gerente = Activator.CreateInstance(Type.GetTypeFromCLSID(GerenteDeRedes)!)!;
            foreach (var conexao in gerente.GetNetworkConnections())
                if (((IConexaoDeRede)conexao).GetAdapterId() == adaptador)
                    return (int)conexao.GetNetwork().GetCategory() == Publica;
            return false;
        }
        catch (Exception erro) when (erro is COMException or NetworkInformationException or InvalidCastException)
        {
            return false; // Sem resposta do Windows, melhor não dar um aviso errado.
        }
    }

    private static Guid? Adaptador(string? endereco) =>
        NetworkInterface.GetAllNetworkInterfaces()
            .Where(rede => rede.GetIPProperties().UnicastAddresses.Any(item => item.Address.ToString() == endereco))
            .Select(rede => (Guid?)Guid.Parse(rede.Id))
            .FirstOrDefault();

    /// <summary>INetworkConnection. A ordem dos métodos é a do Windows, e os que não usamos só guardam o lugar.</summary>
    [ComImport, Guid("DCB00005-570F-4A9B-8D69-199FDBA5723B"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    private interface IConexaoDeRede
    {
        [return: MarshalAs(UnmanagedType.IDispatch)] object GetNetwork();
        [return: MarshalAs(UnmanagedType.VariantBool)] bool IsConnectedToInternet();
        [return: MarshalAs(UnmanagedType.VariantBool)] bool IsConnected();
        int GetConnectivity();
        Guid GetConnectionId();
        Guid GetAdapterId();
    }
}

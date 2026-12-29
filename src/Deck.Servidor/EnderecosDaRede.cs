using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Deck.Servidor;

public sealed record EnderecoDaRede(string Rede, string Endereco);

/// <summary>Endereços deste computador nas redes locais. Os que têm saída para a rede vêm primeiro.</summary>
public sealed class EnderecosDaRede(TimeProvider relogio, Preferencias preferencias)
{
    private static readonly TimeSpan Validade = TimeSpan.FromSeconds(5);

    private readonly Lock _trava = new();
    private IReadOnlyList<EnderecoDaRede> _lista = [];
    private DateTimeOffset _lidaEm;

    public IReadOnlyList<EnderecoDaRede> Listar()
    {
        lock (_trava)
        {
            var agora = relogio.GetUtcNow();
            if (agora - _lidaEm <= Validade) return _lista;
            _lista = Ler();
            _lidaEm = agora;
            return _lista;
        }
    }

    /// <summary>Endereço que vai no QR Code: o escolhido pelo usuário, se ainda existir, ou o da rede ativa.</summary>
    public string? Principal()
    {
        var lista = Listar();
        var preferido = lista.FirstOrDefault(item => item.Endereco == preferencias.EnderecoPreferido);
        return (preferido ?? lista.FirstOrDefault())?.Endereco;
    }

    public bool Contem(string endereco) => Listar().Any(item => item.Endereco == endereco);

    private static List<EnderecoDaRede> Ler() =>
        NetworkInterface.GetAllNetworkInterfaces()
            .Where(placa => placa.OperationalStatus == OperationalStatus.Up
                && placa.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .Select(placa => (Nome: placa.Name, Dados: placa.GetIPProperties()))
            .OrderByDescending(placa => placa.Dados.GatewayAddresses.Any(saida => !saida.Address.Equals(IPAddress.Any)))
            .SelectMany(placa => placa.Dados.UnicastAddresses
                .Where(item => item.Address.AddressFamily == AddressFamily.InterNetwork && !EhAutomatico(item.Address))
                .Select(item => new EnderecoDaRede(placa.Nome, item.Address.ToString())))
            .ToList();

    /// <summary>169.254.x.x é o que o Windows inventa quando a placa não está em rede nenhuma.</summary>
    private static bool EhAutomatico(IPAddress endereco) => endereco.GetAddressBytes() is [169, 254, ..];
}

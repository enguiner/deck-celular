using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Deck.Servidor;

/// <summary>
/// Responde ao aplicativo do celular quando ele pergunta na rede onde está o computador. Conta só a porta:
/// para controlar o PC, o celular ainda precisa do código.
/// </summary>
public sealed class RespostaAosCelulares : IDisposable
{
    public const string Pergunta = "DECK-PROCURA";

    private readonly CancellationTokenSource _fim = new();
    private readonly UdpClient? _canal;

    public RespostaAosCelulares(IPAddress endereco, int porta)
    {
        try
        {
            _canal = new UdpClient(new IPEndPoint(endereco, porta));
        }
        catch (SocketException)
        {
            return; // Sem a busca automática, o endereço ainda pode ser digitado no aplicativo.
        }
        _ = Atender(_canal, Encoding.ASCII.GetBytes($"DECK {porta}"));
    }

    public void Dispose()
    {
        _fim.Cancel();
        _canal?.Dispose();
        _fim.Dispose();
    }

    private async Task Atender(UdpClient canal, byte[] resposta)
    {
        var fim = _fim.Token;
        while (!fim.IsCancellationRequested)
        {
            try
            {
                var recebido = await canal.ReceiveAsync(fim);
                if (EhPergunta(recebido.Buffer) && EhDaRedeLocal(recebido.RemoteEndPoint.Address))
                    await canal.SendAsync(resposta, recebido.RemoteEndPoint, fim);
            }
            catch (Exception erro) when (erro is OperationCanceledException or ObjectDisposedException)
            {
                return;
            }
            catch (SocketException)
            {
                // O celular saiu da rede antes da resposta. O próximo pedido segue normal.
            }
        }
    }

    private static bool EhPergunta(byte[] dados) => Encoding.ASCII.GetString(dados) == Pergunta;

    public static bool EhDaRedeLocal(IPAddress endereco) => endereco.GetAddressBytes() switch
    {
        [127, ..] or [10, ..] or [192, 168, ..] or [169, 254, ..] => true,
        [172, var segundo, ..] => segundo is >= 16 and <= 31,
        _ => false,
    };
}

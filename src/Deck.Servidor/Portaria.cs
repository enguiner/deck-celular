using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Deck.Servidor;

/// <summary>
/// Confere a origem de cada pedido antes de qualquer rota. Um site aberto no navegador não consegue falar com o
/// deck (Origin), nem se passar por ele com um nome falso (Host), e as telas do PC só abrem no próprio computador.
/// </summary>
public sealed class Portaria(EnderecosDaRede enderecos, ILogger<Portaria> registro)
{
    /// <summary>É assim que o Premiere 27 apresenta o plugin. Um site da internet não consegue usar esta origem.</summary>
    private const string OrigemDoPlugin = "file://";

    private bool _pluginAnotado;

    public async Task Conferir(HttpContext contexto, RequestDelegate seguir)
    {
        if (!HostAceito(contexto) || !OrigemAceita(contexto.Request) || !PodeVerTelasDoPc(contexto))
        {
            AnotarPluginRecusado(contexto.Request);
            contexto.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
        ProtegerPagina(contexto);
        await seguir(contexto);
    }

    /// <summary>A Adobe não documenta a origem que o plugin informa; anotar ajuda a descobrir uma ligação recusada.</summary>
    private void AnotarPluginRecusado(HttpRequest pedido)
    {
        if (_pluginAnotado || !pedido.Path.StartsWithSegments(RotaDoPremiere.Caminho)) return;
        _pluginAnotado = true;
        var origem = new string([.. pedido.Headers.Origin.ToString().Where(letra => !char.IsControl(letra)).Take(100)]);
        registro.LogError("Ligação com o Premiere recusada. Origem: {Origem}", origem);
    }

    private bool HostAceito(HttpContext contexto)
    {
        var host = contexto.Request.Host;
        return host.Port == contexto.Connection.LocalPort && (EhDesteComputador(host.Host) || enderecos.Contem(host.Host));
    }

    private static bool OrigemAceita(HttpRequest pedido)
    {
        var origem = pedido.Headers.Origin.ToString();
        if (origem == "") return HttpMethods.IsGet(pedido.Method) && !pedido.Path.StartsWithSegments(RotasDoCelular.Conexao);
        return origem == $"http://{pedido.Host}" || (origem == OrigemDoPlugin && pedido.Path == RotaDoPremiere.Caminho);
    }

    private static bool PodeVerTelasDoPc(HttpContext contexto) =>
        !contexto.Request.Path.StartsWithSegments("/pc")
        || (contexto.Connection.RemoteIpAddress is { } remoto && IPAddress.IsLoopback(remoto)
            && EhDesteComputador(contexto.Request.Host.Host));

    private static bool EhDesteComputador(string host) => host is "localhost" or "127.0.0.1";

    private static void ProtegerPagina(HttpContext contexto)
    {
        var cabecalhos = contexto.Response.Headers;
        // O Safari antigo não inclui ws:// em 'self', por isso o endereço aparece por extenso.
        cabecalhos.ContentSecurityPolicy =
            $"default-src 'self'; connect-src 'self' ws://{contexto.Request.Host}; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";
        cabecalhos.XContentTypeOptions = "nosniff";
        cabecalhos["Referrer-Policy"] = "no-referrer";
        cabecalhos.CacheControl = "no-store";
    }
}

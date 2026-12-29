using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;

namespace Deck.Servidor;

/// <summary>Entrada do plugin do Premiere. Por começar com /pc, a portaria só aceita quem está neste computador.</summary>
public static class RotaDoPremiere
{
    public const string Caminho = "/pc/premiere";

    public static void Mapear(IEndpointRouteBuilder rotas) => rotas.MapGet(Caminho, Conectar);

    private static async Task Conectar(HttpContext contexto, AgulhaDoPremiere agulha, IHostApplicationLifetime vida)
    {
        if (!contexto.WebSockets.IsWebSocketRequest)
        {
            contexto.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }
        using var canal = await contexto.WebSockets.AcceptWebSocketAsync();
        await agulha.Atender(canal, vida.ApplicationStopping);
    }
}

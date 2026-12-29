using System.Text.Json;
using Deck.Dominio;

namespace Deck.Servidor;

/// <param name="Nome">Nome da fonte de som no OBS.</param>
/// <param name="Volume">De 0 a 100, na curva dos controles de som.</param>
public sealed record SomDoObs(string Nome, bool Mudo, int Volume);

/// <summary>Item de uma cena. O id só vale dentro dela.</summary>
public sealed record FonteDoObs(string Nome, int Id, bool Visivel);

/// <summary>Retrato do OBS em um instante. Sempre lido dele, nunca suposto a partir dos toques.</summary>
public sealed record EstadoDoObs(
    string? Cena, bool Gravando, bool AoVivo, IReadOnlyList<FonteDoObs> Fontes, IReadOnlyDictionary<CanalDoObs, SomDoObs> Sons)
{
    private const string NomeDaMusica = "Música";

    public static async Task<EstadoDoObs> Ler(LigacaoComObs obs)
    {
        var cena = Texto(await obs.Pedir("GetSceneList"), "currentProgramSceneName");
        return new EstadoDoObs(
            cena,
            (await obs.Pedir("GetRecordStatus")).GetProperty("outputActive").GetBoolean(),
            (await obs.Pedir("GetStreamStatus")).GetProperty("outputActive").GetBoolean(),
            cena is null ? [] : await LerFontes(obs, cena),
            await LerSons(obs));
    }

    public FonteDoObs? Fonte(string nome) => Fontes.FirstOrDefault(fonte => fonte.Nome == nome);

    /// <summary>O ouvido percebe o volume em curva: na metade do controle, o som passa com um oitavo da força.</summary>
    public static double ParaMultiplicador(int volume) => Math.Pow(volume / 100.0, 3);

    private static int ParaVolume(double multiplicador) => (int)Math.Round(Math.Cbrt(multiplicador) * 100);

    private static async Task<IReadOnlyList<FonteDoObs>> LerFontes(LigacaoComObs obs, string cena) =>
        (await obs.Pedir("GetSceneItemList", new { sceneName = cena })).GetProperty("sceneItems").EnumerateArray()
            .Select(item => new FonteDoObs(
                Texto(item, "sourceName") ?? "", item.GetProperty("sceneItemId").GetInt32(), item.GetProperty("sceneItemEnabled").GetBoolean()))
            .ToList();

    private static async Task<IReadOnlyDictionary<CanalDoObs, SomDoObs>> LerSons(LigacaoComObs obs)
    {
        var especiais = await obs.Pedir("GetSpecialInputs");
        var nomes = new Dictionary<CanalDoObs, string?>
        {
            [CanalDoObs.Microfone] = Texto(especiais, "mic1") ?? Texto(especiais, "mic2") ?? Texto(especiais, "mic3") ?? Texto(especiais, "mic4"),
            [CanalDoObs.SomDoPc] = Texto(especiais, "desktop1") ?? Texto(especiais, "desktop2"),
            [CanalDoObs.Musica] = NomeDaMusica,
        };
        var sons = new Dictionary<CanalDoObs, SomDoObs>();
        foreach (var (canal, nome) in nomes)
            if (nome is not null && await LerSom(obs, nome) is { } som) sons[canal] = som;
        return sons;
    }

    private static async Task<SomDoObs?> LerSom(LigacaoComObs obs, string nome)
    {
        try
        {
            var mudo = (await obs.Pedir("GetInputMute", new { inputName = nome })).GetProperty("inputMuted").GetBoolean();
            var volume = (await obs.Pedir("GetInputVolume", new { inputName = nome })).GetProperty("inputVolumeMul").GetDouble();
            return new SomDoObs(nome, mudo, ParaVolume(volume));
        }
        catch (PedidoRecusado)
        {
            return null; // Não existe som com este nome, ou ele não é um som.
        }
    }

    private static string? Texto(JsonElement dados, string campo) =>
        dados.TryGetProperty(campo, out var valor) && valor.ValueKind == JsonValueKind.String ? valor.GetString() : null;
}

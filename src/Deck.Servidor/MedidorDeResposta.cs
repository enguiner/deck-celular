using System.Text.Json;

namespace Deck.Servidor;

/// <summary>
/// Tempo entre o toque e a confirmação do computador, e quedas da conexão, medidos pelo próprio celular.
/// Fica em um arquivo neste computador, para o número não se perder ao fechar o Deck.
/// </summary>
public sealed class MedidorDeResposta : IDisposable
{
    private const int ToquesGuardados = 200;
    private const int DiasGuardados = 30;
    private const double Rapido = 100;
    private static readonly TimeSpan MaiorQueda = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan IntervaloEntreGravacoes = TimeSpan.FromMinutes(1);

    private readonly Lock _trava = new();
    private readonly string _caminho;
    private readonly TimeProvider _relogio;
    private readonly Queue<double> _tempos;
    private readonly Dictionary<DateOnly, int> _quedas;
    private DateTimeOffset _gravado;
    private bool _mudou;

    public MedidorDeResposta(string caminho, TimeProvider relogio)
    {
        _caminho = caminho;
        _relogio = relogio;
        _gravado = relogio.GetUtcNow();
        var salvo = Ler();
        _tempos = new Queue<double>(salvo.Tempos ?? []);
        _quedas = salvo.Quedas ?? [];
    }

    private DateOnly Hoje => DateOnly.FromDateTime(_relogio.GetLocalNow().DateTime);

    public void Anotar(double milissegundos)
    {
        if (milissegundos is not (>= 0 and < 60_000)) return;
        lock (_trava)
        {
            _tempos.Enqueue(milissegundos);
            if (_tempos.Count > ToquesGuardados) _tempos.Dequeue();
            GravarDeVezEmQuando();
        }
    }

    /// <summary>Uma ausência longa é o computador desligado ou o celular longe, e não uma falha da conexão.</summary>
    public void AnotarQueda(double milissegundos)
    {
        if (!(milissegundos > 0 && milissegundos < MaiorQueda.TotalMilliseconds)) return;
        lock (_trava)
        {
            _quedas[Hoje] = _quedas.GetValueOrDefault(Hoje) + 1;
            Gravar();
        }
    }

    public string Resumo()
    {
        lock (_trava)
        {
            if (_tempos.Count == 0) return "Tempo de resposta: toque em um botão no celular";
            var ordenados = _tempos.Order().ToList();
            var rapidos = 100 * ordenados.Count(tempo => tempo < Rapido) / ordenados.Count;
            var toques = ordenados.Count == 1 ? "último toque" : $"últimos {ordenados.Count} toques";
            return $"Tempo de resposta: {ordenados[ordenados.Count / 2]:0} ms ({rapidos}% abaixo de 100 ms, {toques})";
        }
    }

    public string ResumoDasQuedas()
    {
        lock (_trava)
        {
            EsquecerDiasAntigos();
            return $"Quedas da conexão: {_quedas.GetValueOrDefault(Hoje)} hoje, {_quedas.Values.Sum()} em {DiasGuardados} dias";
        }
    }

    public void Dispose()
    {
        lock (_trava)
            if (_mudou) Gravar();
    }

    private void EsquecerDiasAntigos()
    {
        var limite = Hoje.AddDays(-DiasGuardados);
        foreach (var dia in _quedas.Keys.Where(dia => dia <= limite).ToList()) _quedas.Remove(dia);
    }

    private void GravarDeVezEmQuando()
    {
        _mudou = true;
        if (_relogio.GetUtcNow() - _gravado >= IntervaloEntreGravacoes) Gravar();
    }

    private void Gravar()
    {
        _gravado = _relogio.GetUtcNow();
        EsquecerDiasAntigos();
        try
        {
            var novo = _caminho + ".novo";
            File.WriteAllText(novo, JsonSerializer.Serialize(new Salvo([.. _tempos], _quedas), Json.Opcoes));
            File.Move(novo, _caminho, overwrite: true);
            _mudou = false;
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
        {
            // É só uma medida: não pode atrapalhar o toque. Tenta de novo na próxima vez.
        }
    }

    private Salvo Ler()
    {
        try
        {
            return JsonSerializer.Deserialize<Salvo>(File.ReadAllText(_caminho), Json.Opcoes) ?? new Salvo(null, null);
        }
        catch (Exception erro) when (erro is IOException or UnauthorizedAccessException or JsonException)
        {
            return new Salvo(null, null); // Ainda não existe ou está estragado: começa de novo.
        }
    }

    private sealed record Salvo(List<double>? Tempos, Dictionary<DateOnly, int>? Quedas);
}

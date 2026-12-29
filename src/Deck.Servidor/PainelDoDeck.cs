using Deck.Dominio;
using Microsoft.Extensions.Logging;

namespace Deck.Servidor;

/// <param name="Mensagem">O motivo, quando não deu para girar.</param>
/// <param name="Volume">Valor verdadeiro do volume do Windows depois do giro.</param>
public sealed record ResultadoDoGiro(string? Mensagem, int? Volume);

/// <summary>Fachada do deck: junta a escolha do perfil, os toques e o giratório, e avisa quando algo muda.</summary>
public sealed class PainelDoDeck
{
    private readonly Lock _travaDoPerfil = new();
    private readonly Lock _travaDoTeclado = new();
    private readonly Preferencias _preferencias;
    private readonly ExecutorDeBotoes _executor;
    private readonly ILogosDosProgramas _logos;
    private readonly AgulhaDoPremiere _agulha;
    private readonly ControleDoObs _obs;
    private readonly ILogger<PainelDoDeck> _registro;
    private readonly SeletorDePerfil _seletor;

    public PainelDoDeck(
        Preferencias preferencias, ExecutorDeBotoes executor, ILogosDosProgramas logos, AgulhaDoPremiere agulha, ControleDoObs obs,
        ILogger<PainelDoDeck> registro)
    {
        (_preferencias, _executor, _logos, _agulha, _obs, _registro) = (preferencias, executor, logos, agulha, obs, registro);
        obs.EstadoMudou += () => LuzesMudaram?.Invoke();
        obs.InstalacaoMudou += () => Mudou?.Invoke();
        agulha.Mudou += () => AgulhaMudou?.Invoke();
        _seletor = new SeletorDePerfil(preferencias.Perfis);
        logos.Mudou += () => Mudou?.Invoke();
        logos.Atualizar(LogosDoDeck.Programas(Perfis, preferencias));
    }

    public event Action? Mudou;
    public event Action? AgulhaMudou;
    public event Action? LuzesMudaram;

    public string? TempoDaAgulha => _agulha.Tempo;

    public IReadOnlyList<Perfil> Perfis => _seletor.Perfis;

    public IReadOnlyList<TeclaDePrograma> Teclas => TeclaDePrograma.Montar(Perfis);

    public object Luzes() => LuzesDoDeck.Descrever(Teclas, _obs);

    public void ProgramaMudou(string processo) => MudarPerfil(() => _seletor.ProgramaMudou(processo));

    /// <param name="idDaTecla">Tecla da área de programas tocada no celular.</param>
    public void FixarPrograma(string idDaTecla) => MudarPerfil(() =>
    {
        if (EncontrarTecla(idDaTecla) is { } tecla) _seletor.Fixar(tecla.Principal.Id);
    });

    /// <summary>Grava os perfis editados e mostra a mudança nos celulares.</summary>
    public void MudarPerfis(Func<IReadOnlyList<Perfil>, IReadOnlyList<Perfil>> mudanca)
    {
        lock (_travaDoPerfil)
        {
            _preferencias.MudarPerfis(mudanca);
            _seletor.TrocarPerfis(_preferencias.Perfis);
        }
        _logos.Atualizar(LogosDoDeck.Programas(Perfis, _preferencias));
        Mudou?.Invoke();
    }

    public ResultadoDoToque Tocar(string idDoBotao, string gesto) => Fazer(idDoBotao, gesto, _executor.Executar);

    public ResultadoDoToque Testar(string idDoBotao, string gesto) => Fazer(idDoBotao, gesto, _executor.Testar);

    /// <param name="passos">Passos do botão giratório. Horário é positivo.</param>
    public ResultadoDoGiro Girar(string idDaTecla, int funcao, int passos)
    {
        if (EncontrarTecla(idDaTecla)?.Principal is not { } dono || funcao < 0 || funcao >= dono.Giratorio.Count)
            return new ResultadoDoGiro("Esta função não existe mais", null);
        try
        {
            var funcaoAtual = dono.Giratorio[funcao];
            if (MoveAgulha(funcaoAtual, dono) && _agulha.Mover(FuncaoDoGiratorio.SentidoDaAgulha(funcaoAtual.Direita) * passos))
                return new ResultadoDoGiro(null, _executor.Volume());
            if (VolumeDoObs.Ler(funcaoAtual.Lado(passos)) is { } som)
                return new ResultadoDoGiro(_obs.MudarVolume(som, passos).GetAwaiter().GetResult(), _executor.Volume());
            lock (_travaDoTeclado) return new ResultadoDoGiro(_executor.Girar(dono.Giratorio[funcao], dono, passos), _executor.Volume());
        }
        catch (Exception erro)
        {
            _registro.LogError(erro, "Falha ao girar {Funcao} de {Perfil}", funcao, dono.Id);
            return new ResultadoDoGiro("Não deu certo. Tente de novo.", null);
        }
    }

    public int? Volume()
    {
        try { return _executor.Volume(); }
        catch (Exception erro)
        {
            _registro.LogError(erro, "Falha ao ler o volume");
            return null;
        }
    }

    /// <summary>
    /// O que o celular precisa para desenhar o deck. Os atalhos não saem do computador. A tecla do OBS só aparece onde
    /// ele existe: nos outros computadores, ela tomaria lugar sem servir para nada.
    /// </summary>
    public object EstadoParaCelular()
    {
        lock (_travaDoPerfil)
        {
            var atual = _seletor.Atual;
            var teclas = Teclas.Where(item => item.Id != Perfil.IdObs || _obs.Instalado || item.Mostra(atual)).ToList();
            var tecla = teclas.First(item => item.Mostra(atual));
            return new
            {
                Tipo = "estado",
                Paginas.Versao,
                Atual = tecla.Id,
                Pagina = tecla.PrimeiraPaginaDe(atual),
                Teclas = teclas.Select(DescreverTecla).ToList(),
            };
        }
    }

    /// <summary>Com o plugin ligado, o celular troca os passos pelo tempo verdadeiro.</summary>
    private static string Medir(FuncaoDoGiratorio funcao, Perfil dono) =>
        MoveAgulha(funcao, dono) ? FuncaoDoGiratorio.Tempo : funcao.MedidaReal();

    private static bool MoveAgulha(FuncaoDoGiratorio funcao, Perfil dono) => dono.Atende(AgulhaDoPremiere.Processo) && funcao.MoveAgulha();

    private object DescreverTecla(TeclaDePrograma tecla) => new
    {
        tecla.Id,
        tecla.Nome,
        Logo = _logos.Carimbo(tecla.Id),
        Desenho = Desenhos.DaTecla(tecla),
        Giratorio = tecla.Principal.Giratorio.Select(funcao => new { funcao.Nome, Medida = Medir(funcao, tecla.Principal), funcao.Sensibilidade }).ToList(),
        Paginas = tecla.Paginas.Select(pagina => pagina.Botoes.Select(DescreverBotao).ToList()).ToList(),
    };

    private object DescreverBotao(Botao botao) => new
    {
        botao.Id,
        botao.Nome,
        Desenho = Desenhos.De(botao.Icone),
        Aplicativo = LogosDoDeck.Descrever(botao, _logos),
        Vazio = botao.EstaVazio(),
        Duplo = botao.Gestos.Duplo is not null,
        Segurar = botao.Gestos.Segurar is { } segurar ? segurar.Nome ?? botao.Nome : null,
    };

    private TeclaDePrograma? EncontrarTecla(string id) => Teclas.FirstOrDefault(tecla => tecla.Id == id);

    /// <summary>Executa um botão por vez, mesmo com mais de um celular tocando ao mesmo tempo.</summary>
    private ResultadoDoToque Fazer(string idDoBotao, string gesto, Func<Botao, string, Perfil, ResultadoDoToque> executar)
    {
        if (_seletor.EncontrarBotao(idDoBotao) is not { } botao || _seletor.DonoDoBotao(idDoBotao) is not { } dono)
            return new ResultadoDoToque(false, "Este botão não existe mais");
        try
        {
            if (botao.Gestos.Obter(gesto) is { Tipo: Acao.Obs } acao)
                return _obs.Executar(ComandoDoObs.Ler(acao.Valor), acao.Nome ?? botao.Nome).GetAwaiter().GetResult();
            lock (_travaDoTeclado) return executar(botao, gesto, dono);
        }
        catch (Exception erro)
        {
            _registro.LogError(erro, "Falha ao executar o botão {Botao}", idDoBotao);
            return new ResultadoDoToque(false, "Não deu certo. Tente de novo.");
        }
    }

    private void MudarPerfil(Action mudanca)
    {
        lock (_travaDoPerfil)
        {
            var anterior = _seletor.Atual;
            mudanca();
            if (_seletor.Atual == anterior) return;
        }
        Mudou?.Invoke();
    }
}

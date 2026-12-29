namespace Deck.Dominio.Testes;

public sealed class RelogioFalso : TimeProvider
{
    private DateTimeOffset _agora = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => _agora;
    public void Avancar(TimeSpan tempo) => _agora += tempo;
}

/// <summary>Anota as teclas em vez de apertar. "+" aperta, "-" solta.</summary>
public sealed class TecladoFalso : ITeclado
{
    public List<string> Eventos { get; } = [];
    public Tecla? FalhaAoPressionar { get; init; }
    public Tecla? FalhaAoSoltar { get; init; }

    public void Pressionar(Tecla tecla)
    {
        if (tecla == FalhaAoPressionar) throw new InvalidOperationException("falha simulada");
        Eventos.Add($"+{tecla}");
    }

    public void Soltar(Tecla tecla)
    {
        if (tecla == FalhaAoSoltar) throw new InvalidOperationException("falha simulada");
        Eventos.Add($"-{tecla}");
    }

    public void SoltarModificadores() => Eventos.Add("modificadores soltos");

    public void Escrever(string texto) => Eventos.Add($"escrever {texto}");
}

public sealed class LogosFalsos : ILogosDosProgramas
{
    public Dictionary<string, Imagem> Imagens { get; } = [];
    public event Action? Mudou;
    public IReadOnlyList<ProgramaComLogo> Procurados { get; private set; } = [];
    public void Atualizar(IReadOnlyList<ProgramaComLogo> programas) => Procurados = programas;
    public string? Carimbo(string idDoPerfil) => Imagens.ContainsKey(idDoPerfil) ? "1" : null;
    public Imagem? Ler(string idDoPerfil) => Imagens.GetValueOrDefault(idDoPerfil);
    public bool Trocar(string idDoPerfil)
    {
        Mudou?.Invoke();
        return Imagens.ContainsKey(idDoPerfil);
    }
}

/// <summary>Perfis curtos para os testes. Cada botão é (nome, atalho).</summary>
public static class Fabrica
{
    public static readonly FuncaoDoGiratorio Rolagem = new("Rolar", FuncaoDoGiratorio.Passos, "Roda do mouse: para cima", "Roda do mouse: para baixo");

    public static Botao Botao(string id, string nome, string teclas, string? icone = null, string tipo = Acao.Atalho) =>
        new(id, nome, icone, Dominio.Botao.CorPadrao, new Gestos(new Acao(tipo, teclas)));

    public static Perfil Perfil(string id, string nome, string[] processos, params Botao[] botoes) => new(id, nome, processos, [Rolagem], [botoes]);
}

public sealed class RedeFalsa : IRedeDoComputador
{
    public bool Publica { get; set; }
    public int Aberturas { get; private set; }
    public bool EstaComoPublica(string? endereco) => Publica;
    public void AbrirConfiguracao() => Aberturas++;
}

public sealed class EscolhaFalsa : IEscolhaDeArquivo
{
    /// <summary>Nulo imita a pessoa que clica em Cancelar.</summary>
    public string? Caminho { get; set; }
    public string? NomeSugerido { get; private set; }
    public string? ParaAbrir() => Caminho;
    public string? ParaGuardar(string nomeSugerido)
    {
        NomeSugerido = nomeSugerido;
        return Caminho;
    }
}

public sealed class CatalogoFalso : ICatalogoDeProgramas
{
    public string? Escolhido { get; set; }
    public IReadOnlyList<ProgramaInstalado> Listar() =>
        [new("Google Chrome", "chrome.exe"), new("CapCut", "CapCut.exe"), new("Adobe Premiere Pro 2027", "Adobe Premiere Pro.exe")];
    public string? Escolher(string nome) => Escolhido;
}

public sealed class ComputadorFalso : IComputador
{
    public bool Administrador { get; init; }
    public Abertura Abertura { get; init; } = Abertura.Aberto;
    public List<string> Feitos { get; } = [];

    public bool ProgramaAtivoEhAdministrador() => Administrador;
    public bool ProgramaAberto { get; init; } = true;

    public bool TrazerParaFrente(IReadOnlyList<string> processos)
    {
        Feitos.Add($"frente {string.Join(",", processos)}");
        return ProgramaAberto;
    }

    public bool VoltarAoProgramaAnterior()
    {
        Feitos.Add("programa anterior");
        return ProgramaAberto;
    }

    public int? NivelDoVolume { get; set; } = 50;
    public int? Volume() => NivelDoVolume;
    public void MudarVolume(int pontos)
    {
        NivelDoVolume = Math.Clamp((NivelDoVolume ?? 0) + pontos, 0, 100);
        Feitos.Add($"volume {pontos}");
    }

    public void AbrirSite(string endereco) => Feitos.Add($"site {endereco}");
    public void Rolar(int passos) => Feitos.Add($"rolar {passos}");
    public void Bloquear() => Feitos.Add("bloquear");

    public Abertura AbrirPrograma(string nome)
    {
        Feitos.Add($"programa {nome}");
        return Abertura;
    }

    public Abertura AbrirAplicativo(string processo)
    {
        Feitos.Add($"aplicativo {processo}");
        return Abertura;
    }

    public Abertura AbrirPasta(string idDoBotao, string pasta)
    {
        Feitos.Add($"pasta {pasta}");
        return Abertura;
    }
}

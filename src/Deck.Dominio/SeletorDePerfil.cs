namespace Deck.Dominio;

/// <summary>
/// Escolhe o perfil mostrado no celular: o do programa em primeiro plano, o que o usuário fixou
/// (até o programa mudar) ou o Geral.
/// </summary>
public sealed class SeletorDePerfil
{
    private string _programaAtivo = "";
    private string? _fixado;

    public SeletorDePerfil(IEnumerable<Perfil> perfis) => Perfis = SoDisponiveis(perfis);

    public IReadOnlyList<Perfil> Perfis { get; private set; }

    public Perfil Atual => Encontrar(_fixado) ?? DoProgramaAtivo ?? Geral;

    private Perfil Geral => Encontrar(Perfil.IdGeral)!;

    private Perfil? DoProgramaAtivo => Perfis.FirstOrDefault(perfil => perfil.TrocaSozinho && perfil.Atende(_programaAtivo));

    /// <summary>Usa os perfis editados sem mudar o que está na tela do celular.</summary>
    public void TrocarPerfis(IEnumerable<Perfil> perfis) => Perfis = SoDisponiveis(perfis);

    public void ProgramaMudou(string processo)
    {
        if (string.Equals(processo, _programaAtivo, StringComparison.OrdinalIgnoreCase)) return;
        var anterior = Atual.Id;
        _programaAtivo = processo;
        // Com a troca do Geral desligada, um programa sem botões próprios deixa o celular como estava.
        _fixado = DoProgramaAtivo is null && !Geral.TrocaSozinho ? anterior : null;
    }

    public void Fixar(string idDoPerfil) => _fixado = Encontrar(idDoPerfil)?.Id ?? _fixado;

    public Perfil? DonoDoBotao(string idDoBotao) =>
        Perfis.FirstOrDefault(perfil => perfil.TodosOsBotoes().Any(botao => botao.Id == idDoBotao));

    public Botao? EncontrarBotao(string idDoBotao) =>
        Perfis.SelectMany(perfil => perfil.TodosOsBotoes()).FirstOrDefault(botao => botao.Id == idDoBotao);

    public Perfil? Encontrar(string? id) => Perfis.FirstOrDefault(perfil => perfil.Id == id);

    private static List<Perfil> SoDisponiveis(IEnumerable<Perfil> perfis) => perfis.Where(perfil => perfil.Disponivel()).ToList();
}

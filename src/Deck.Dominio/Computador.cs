namespace Deck.Dominio;

public interface ITeclado
{
    void Pressionar(Tecla tecla);
    void Soltar(Tecla tecla);

    /// <summary>Solta Ctrl, Shift, Alt e Win que ainda estiverem apertados.</summary>
    void SoltarModificadores();

    /// <summary>Escreve letra por letra, sem depender do idioma do teclado.</summary>
    void Escrever(string texto);
}

public enum Abertura { Aberto, EscolherNoComputador }

public interface IComputador
{
    /// <summary>O Windows ignora teclas enviadas a um programa aberto como administrador.</summary>
    bool ProgramaAtivoEhAdministrador();
    /// <returns>Falso quando nenhum dos programas está aberto.</returns>
    bool TrazerParaFrente(IReadOnlyList<string> processos);
    /// <summary>Volta à janela usada antes desta, para testar um botão pela tela do computador.</summary>
    /// <returns>Falso quando não há outra janela aberta.</returns>
    bool VoltarAoProgramaAnterior();
    /// <param name="passos">Passos da roda do mouse. Positivo desce, negativo sobe.</param>
    void Rolar(int passos);
    /// <summary>Volume do Windows, de 0 a 100. Nulo quando não há saída de som.</summary>
    int? Volume();
    /// <param name="pontos">Quantos pontos somar ou, com sinal negativo, tirar.</param>
    void MudarVolume(int pontos);
    void Bloquear();
    Abertura AbrirPrograma(string nome);
    /// <summary>Traz o aplicativo para a frente ou, se estiver fechado, abre.</summary>
    /// <param name="processo">Nome do executável, como "chrome.exe".</param>
    Abertura AbrirAplicativo(string processo);
    Abertura AbrirPasta(string idDoBotao, string pasta);
    void AbrirSite(string endereco);
}

/// <param name="Processo">Nome do executável, como "chrome.exe".</param>
public sealed record ProgramaInstalado(string Nome, string Processo);

public interface ICatalogoDeProgramas
{
    IReadOnlyList<ProgramaInstalado> Listar();
    /// <summary>Pede para a pessoa apontar o programa no computador.</summary>
    /// <returns>Caminho do executável, ou nulo se ela desistir.</returns>
    string? Escolher(string nome);
}

/// <summary>Janelas do computador para escolher onde guardar as teclas e de onde trazê-las.</summary>
public interface IEscolhaDeArquivo
{
    /// <returns>Caminho completo, ou nulo se a pessoa desistir.</returns>
    string? ParaGuardar(string nomeSugerido);
    /// <returns>Caminho completo, ou nulo se a pessoa desistir.</returns>
    string? ParaAbrir();
}

/// <summary>Como o Windows trata a rede. O Deck só avisa: quem muda essa configuração é a pessoa.</summary>
public interface IRedeDoComputador
{
    /// <summary>Em rede pública, a permissão "somente redes privadas" do firewall não vale e o celular pode não entrar.</summary>
    /// <param name="endereco">Endereço deste computador na rede que o celular usa.</param>
    bool EstaComoPublica(string? endereco);
    void AbrirConfiguracao();
}

/// <summary>Caminhos de pastas e programas que o usuário indicou no computador.</summary>
public interface ILocaisEscolhidos
{
    string? Obter(string chave);
    void Guardar(string chave, string caminho);
    void Esquecer(string chave);
}

/// <param name="Tipo">Tipo do arquivo para o navegador, como "image/png".</param>
public sealed record Imagem(byte[] Conteudo, string Tipo);

/// <summary>Logos oficiais, lidos dos programas instalados. Nenhum vem dentro do Deck.</summary>
public interface ILogosDosProgramas
{
    /// <summary>Procura os logos que faltam ou mudaram de versão. Avisa quando houver novidade.</summary>
    void Atualizar(IReadOnlyList<ProgramaComLogo> programas);
    event Action? Mudou;
    /// <summary>Muda junto com a imagem, para a tela saber que deve buscá-la de novo. Nulo quando não há logo.</summary>
    string? Carimbo(string id);
    Imagem? Ler(string id);
    /// <summary>Pede uma imagem do computador para usar no lugar do logo.</summary>
    /// <returns>Falso se a pessoa desistir.</returns>
    bool Trocar(string id);
}

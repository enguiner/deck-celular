using Deck.Dominio;
using Deck.Servidor;

namespace Deck.Windows;

/// <summary>Ícone perto do relógio e seu menu.</summary>
public sealed class Bandeja : ApplicationContext
{
    private static readonly Size TamanhoDosBotoes = new(1376, 860);
    private static readonly Size TamanhoDeConectar = new(736, 600);

    private readonly ServidorDoDeck _servidor;
    private readonly IRedeDoComputador _rede;
    private readonly JanelaDoPc _janela;
    private readonly NotifyIcon _icone;
    private readonly ToolStripMenuItem _redes = new("Rede usada pelo celular");
    private readonly ToolStripMenuItem _tempo = new() { Enabled = false };
    private readonly ToolStripMenuItem _quedas = new() { Enabled = false };
    private readonly ToolStripMenuItem _inicio = new("Abrir com o Windows") { Visible = Instalacao.EstaRodandoInstalado };

    public Bandeja(ServidorDoDeck servidor, IRedeDoComputador rede, bool semJanela)
    {
        _rede = rede;
        _servidor = servidor;
        _janela = new JanelaDoPc(servidor.Porta);
        _icone = new NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!),
            Text = "Deck",
            ContextMenuStrip = CriarMenu(),
            Visible = true,
        };
        _icone.DoubleClick += (_, _) => Abrir();
        _icone.BalloonTipClicked += (_, _) => _rede.AbrirConfiguracao();
        if (!semJanela && !servidor.Preferencias.TemCelularAutorizado) AbrirParaCelular(RotasDoPc.InstalarNoCelular);
    }

    public void Abrir() => _janela.Abrir(RotasDoPc.Botoes, TamanhoDosBotoes);

    protected override void Dispose(bool disposing)
    {
        if (disposing) _icone.Dispose(); // Sem isto, o ícone fica "fantasma" perto do relógio.
        base.Dispose(disposing);
    }

    private ContextMenuStrip CriarMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Abrir", null, (_, _) => Abrir());
        menu.Items.Add("Conectar celular", null, (_, _) => AbrirParaCelular(RotasDoPc.ConectarCelular));
        menu.Items.Add("Instalar no celular", null, (_, _) => AbrirParaCelular(RotasDoPc.InstalarNoCelular));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_redes);
        menu.Items.Add("Desconectar todos os celulares", null, (_, _) => _ = _servidor.Celulares.DesconectarTodos());
        menu.Items.Add(_tempo);
        menu.Items.Add(_quedas);
        menu.Items.Add(new ToolStripSeparator());
        _inicio.Click += (_, _) => MudarInicio();
        menu.Items.Add(_inicio);
        menu.Items.Add("Sair", null, (_, _) => ExitThread());
        menu.Opening += (_, _) => Atualizar();
        Atualizar();
        return menu;
    }

    private void Atualizar()
    {
        _tempo.Text = _servidor.Medidor.Resumo();
        _quedas.Text = _servidor.Medidor.ResumoDasQuedas();
        _inicio.Checked = InicioComWindows.Ligado;
        _redes.DropDownItems.Clear();
        foreach (var item in _servidor.Enderecos.Listar())
            _redes.DropDownItems.Add(new ToolStripMenuItem(
                $"{item.Rede} ({item.Endereco})", null, (_, _) => _servidor.Preferencias.PreferirEndereco(item.Endereco))
            {
                Checked = item.Endereco == _servidor.Enderecos.Principal(),
            });
        _redes.Enabled = _redes.HasDropDownItems;
    }

    private void AbrirParaCelular(string tela)
    {
        _janela.Abrir(tela, TamanhoDeConectar);
        if (_rede.EstaComoPublica(_servidor.Enderecos.Principal()))
            _icone.ShowBalloonTip(15_000, "O celular pode não conseguir entrar",
                "Este Wi-Fi está marcado como rede pública. Se for a sua rede de casa ou do trabalho, clique aqui, abra as propriedades do Wi-Fi e escolha \"Rede privada\".",
                ToolTipIcon.Warning);
    }

    private static void MudarInicio()
    {
        if (InicioComWindows.Ligado) InicioComWindows.Desligar();
        else InicioComWindows.Ligar(Environment.ProcessPath!);
    }
}

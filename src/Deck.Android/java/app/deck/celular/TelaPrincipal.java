package app.deck.celular;

import android.app.Activity;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.view.View;
import android.view.WindowInsets;
import android.view.WindowInsetsController;
import android.view.WindowManager;
import android.webkit.CookieManager;
import android.webkit.RenderProcessGoneDetail;
import android.webkit.WebResourceError;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import java.util.List;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.concurrent.Future;

/**
 * Mostra o deck em tela cheia, deitado e sem apagar a tela. As telas vêm do computador; daqui sai só a de procura.
 * A página conversa com o aplicativo por links deck://, para não expor nenhum código do Android a ela.
 */
public final class TelaPrincipal extends Activity {
    private static final String TELA_DE_PROCURA = "file:///android_asset/procurar.html";
    private static final String ULTIMO = "ultimo-computador";
    private static final int PAUSA_ENTRE_BUSCAS = 2000;

    private final ExecutorService tarefas = Executors.newSingleThreadExecutor();
    private Future<?> busca;
    private WebView tela;
    private Endereco computador;
    private Atualizador atualizador;
    private Chaveiro chaveiro;

    @Override
    protected void onCreate(Bundle estado) {
        super.onCreate(estado);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        if (Build.VERSION.SDK_INT >= 28) {
            WindowManager.LayoutParams janela = getWindow().getAttributes();
            janela.layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_NEVER;
            getWindow().setAttributes(janela);
        }
        tela = new WebView(this);
        tela.setOverScrollMode(View.OVER_SCROLL_NEVER);
        tela.setWebViewClient(new Navegacao());
        WebSettings ajustes = tela.getSettings();
        ajustes.setJavaScriptEnabled(true);
        ajustes.setTextZoom(100); // Letra grande do sistema não pode estourar os botões.
        ajustes.setUserAgentString(ajustes.getUserAgentString() + " DeckApp/1");
        setContentView(tela);
        atualizador = new Atualizador(this);
        chaveiro = new Chaveiro(getPreferences(MODE_PRIVATE));
        procurar(ultimo());
    }

    @Override
    public void onWindowFocusChanged(boolean comFoco) {
        super.onWindowFocusChanged(comFoco);
        if (comFoco) usarTelaCheia();
    }

    @Override
    protected void onPause() {
        super.onPause();
        chaveiro.guardarDe(computador);
        CookieManager.getInstance().flush(); // Guarda a chave mesmo se o Android fechar o aplicativo.
    }

    @Override
    protected void onDestroy() {
        tarefas.shutdownNow();
        atualizador.encerrar();
        tela.destroy();
        super.onDestroy();
    }

    private void usarTelaCheia() {
        if (Build.VERSION.SDK_INT >= 30) {
            WindowInsetsController barras = getWindow().getInsetsController();
            if (barras == null) return;
            barras.hide(WindowInsets.Type.systemBars());
            barras.setSystemBarsBehavior(WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE);
        } else {
            getWindow().getDecorView().setSystemUiVisibility(
                    View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY | View.SYSTEM_UI_FLAG_FULLSCREEN | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION
                    | View.SYSTEM_UI_FLAG_LAYOUT_STABLE | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION);
        }
    }

    /** Procura até achar: se o computador for ligado depois, o deck abre sozinho. */
    private void procurar(Endereco primeiro) {
        if (busca != null) busca.cancel(true);
        chaveiro.guardarDe(ultimo());
        List<String> chaves = chaveiro.chaves();
        computador = null;
        tela.loadUrl(TELA_DE_PROCURA);
        busca = tarefas.submit(() -> {
            while (!Thread.currentThread().isInterrupted()) {
                Achado achado = BuscaDoComputador.procurar(primeiro, chaves);
                if (Thread.currentThread().isInterrupted()) return;
                if (achado != null) {
                    runOnUiThread(() -> abrir(achado));
                    return;
                }
                runOnUiThread(() -> tela.evaluateJavascript("window.naoAchou && naoAchou()", null));
                try {
                    Thread.sleep(PAUSA_ENTRE_BUSCAS);
                } catch (InterruptedException parar) {
                    return;
                }
            }
        });
    }

    private void abrir(Achado achado) {
        if (isDestroyed()) return;
        chaveiro.entregar(achado, () -> {
            if (isDestroyed()) return;
            computador = achado.endereco;
            getPreferences(MODE_PRIVATE).edit().putString(ULTIMO, computador.toString()).apply();
            tela.loadUrl(computador.url());
        });
    }

    private Endereco ultimo() {
        return Endereco.ler(getPreferences(MODE_PRIVATE).getString(ULTIMO, null));
    }

    /** Quem digita um endereço escolheu aquele computador, mesmo que outro conhecido esteja na rede. */
    private void abrirDigitado(Endereco digitado) {
        if (busca != null) busca.cancel(true);
        List<String> chaves = chaveiro.chaves();
        busca = tarefas.submit(() -> {
            Achado achado = BuscaDoComputador.responde(digitado) ? BuscaDoComputador.reconhecer(digitado, chaves) : null;
            if (Thread.currentThread().isInterrupted()) return;
            runOnUiThread(() -> {
                if (achado != null) abrir(achado);
                else procurar(digitado);
            });
        });
    }

    private void atenderPedido(Uri pedido) {
        if ("procurar".equals(pedido.getHost())) {
            procurar(ultimo());
        } else if ("endereco".equals(pedido.getHost())) {
            Endereco digitado = Endereco.ler(pedido.getQueryParameter("valor"));
            if (digitado == null) tela.evaluateJavascript("window.enderecoErrado && enderecoErrado()", null);
            else abrirDigitado(digitado);
        }
    }

    private final class Navegacao extends WebViewClient {
        @Override
        public boolean shouldOverrideUrlLoading(WebView origem, WebResourceRequest pedido) {
            Uri destino = pedido.getUrl();
            if ("deck".equals(destino.getScheme())) {
                atenderPedido(destino);
                return true;
            }
            return computador == null || !computador.toString().equals(destino.getAuthority());
        }

        @Override
        public void onPageFinished(WebView origem, String endereco) {
            if (computador != null && endereco.startsWith(computador.url())) atualizador.verificar(computador);
        }

        @Override
        public void onReceivedError(WebView origem, WebResourceRequest pedido, WebResourceError erro) {
            if (pedido.isForMainFrame() && computador != null) procurar(computador);
        }

        @Override
        public void onReceivedHttpError(WebView origem, WebResourceRequest pedido, WebResourceResponse resposta) {
            if (pedido.isForMainFrame() && computador != null) procurar(null);
        }

        @Override
        public boolean onRenderProcessGone(WebView origem, RenderProcessGoneDetail detalhe) {
            recreate(); // O Android fechou o navegador interno para liberar memória.
            return true;
        }
    }
}

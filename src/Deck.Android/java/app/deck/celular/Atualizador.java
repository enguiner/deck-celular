package app.deck.celular;

import android.app.Activity;
import android.app.AlertDialog;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.content.pm.PackageInfo;
import android.content.pm.PackageInstaller;
import android.content.pm.PackageManager;
import android.os.Build;
import java.io.BufferedReader;
import java.io.IOException;
import java.io.InputStream;
import java.io.InputStreamReader;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/**
 * Atualiza o aplicativo com o que vem dentro do Deck do computador, sem QR Code. O Android só aceita um pacote com
 * a mesma assinatura do instalado, então ninguém na rede consegue trocar o aplicativo por outro.
 */
final class Atualizador {
    private static final String RESULTADO = "app.deck.celular.ATUALIZACAO";
    private static final int ESPERA = 5000;

    private final Activity tela;
    private final ExecutorService tarefas = Executors.newSingleThreadExecutor();
    private boolean ocupado;
    private String adiada;

    private final BroadcastReceiver resultado = new BroadcastReceiver() {
        @Override
        public void onReceive(Context contexto, Intent aviso) {
            tratar(aviso);
        }
    };

    Atualizador(Activity tela) {
        this.tela = tela;
        IntentFilter filtro = new IntentFilter(RESULTADO);
        if (Build.VERSION.SDK_INT >= 33) tela.registerReceiver(resultado, filtro, Context.RECEIVER_NOT_EXPORTED);
        else tela.registerReceiver(resultado, filtro);
    }

    void encerrar() {
        tarefas.shutdownNow();
        tela.unregisterReceiver(resultado);
    }

    /** Chamado cada vez que uma tela do computador abre, o que inclui a volta depois de o Deck do PC ser atualizado. */
    void verificar(Endereco computador) {
        if (ocupado) return;
        ocupado = true;
        tarefas.submit(() -> {
            String oferecida = perguntarVersao(computador);
            tela.runOnUiThread(() -> {
                ocupado = false;
                if (!tela.isFinishing() && !tela.isDestroyed() && !String.valueOf(oferecida).equals(adiada)
                        && Versao.maisNova(oferecida, versaoInstalada())) oferecer(computador, oferecida);
            });
        });
    }

    private void oferecer(Endereco computador, String oferecida) {
        ocupado = true;
        new AlertDialog.Builder(tela)
                .setTitle("Atualização do Deck")
                .setMessage("Seu computador enviou uma versão nova do aplicativo. Ele fecha por alguns segundos; depois, é só abrir de novo.")
                .setPositiveButton("Atualizar", (janela, botao) -> baixar(computador))
                .setNegativeButton("Depois", (janela, botao) -> adiar(oferecida))
                .setOnCancelListener(janela -> adiar(oferecida))
                .show();
    }

    /** Não insiste até o aplicativo ser aberto de novo. */
    private void adiar(String oferecida) {
        adiada = oferecida;
        ocupado = false;
    }

    private void baixar(Endereco computador) {
        tarefas.submit(() -> {
            try {
                instalar(computador);
            } catch (IOException | RuntimeException erro) {
                tela.runOnUiThread(() -> avisarFalha("Não deu para baixar do computador."));
            }
        });
    }

    private void instalar(Endereco computador) throws IOException {
        PackageInstaller instalador = tela.getPackageManager().getPackageInstaller();
        PackageInstaller.SessionParams pedido = new PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL);
        pedido.setAppPackageName(tela.getPackageName());
        // Do Android 12 em diante, um aplicativo pode atualizar a si mesmo sem outra pergunta.
        if (Build.VERSION.SDK_INT >= 31) pedido.setRequireUserAction(PackageInstaller.SessionParams.USER_ACTION_NOT_REQUIRED);

        int numero = instalador.createSession(pedido);
        try (PackageInstaller.Session sessao = instalador.openSession(numero)) {
            copiar(computador, sessao);
            Intent aviso = new Intent(RESULTADO).setPackage(tela.getPackageName());
            // O Android acrescenta o resultado ao aviso, por isso ele precisa ser mutável.
            int opcoes = PendingIntent.FLAG_UPDATE_CURRENT | (Build.VERSION.SDK_INT >= 31 ? PendingIntent.FLAG_MUTABLE : 0);
            sessao.commit(PendingIntent.getBroadcast(tela, numero, aviso, opcoes).getIntentSender());
        } catch (IOException | RuntimeException erro) {
            instalador.abandonSession(numero);
            throw erro;
        }
    }

    private static void copiar(Endereco computador, PackageInstaller.Session sessao) throws IOException {
        HttpURLConnection ligacao = ligar(computador, "aplicativo/Deck.apk");
        try (InputStream origem = ligacao.getInputStream();
             OutputStream destino = sessao.openWrite("Deck.apk", 0, ligacao.getContentLengthLong())) {
            byte[] parte = new byte[65536];
            for (int lidos = origem.read(parte); lidos >= 0; lidos = origem.read(parte)) destino.write(parte, 0, lidos);
            sessao.fsync(destino);
        } finally {
            ligacao.disconnect();
        }
    }

    private void tratar(Intent aviso) {
        int situacao = aviso.getIntExtra(PackageInstaller.EXTRA_STATUS, PackageInstaller.STATUS_FAILURE);
        if (situacao == PackageInstaller.STATUS_PENDING_USER_ACTION) {
            Intent confirmacao = aviso.getParcelableExtra(Intent.EXTRA_INTENT);
            if (confirmacao != null) tela.startActivity(confirmacao);
        } else if (situacao == PackageInstaller.STATUS_FAILURE_ABORTED) {
            ocupado = false; // A pessoa desistiu na pergunta do Android.
        } else if (situacao != PackageInstaller.STATUS_SUCCESS) {
            avisarFalha("O Android recusou a atualização (" + situacao + ").");
        }
    }

    private void avisarFalha(String motivo) {
        ocupado = false;
        if (tela.isFinishing() || tela.isDestroyed()) return;
        new AlertDialog.Builder(tela)
                .setTitle("A atualização não terminou")
                .setMessage(motivo + " O Deck continua funcionando na versão atual.")
                .setPositiveButton("Entendi", null)
                .show();
    }

    /** @return nulo quando o computador não respondeu ou não tem o aplicativo. */
    private static String perguntarVersao(Endereco computador) {
        try {
            HttpURLConnection ligacao = ligar(computador, "aplicativo/versao");
            try (BufferedReader resposta = new BufferedReader(new InputStreamReader(ligacao.getInputStream()))) {
                return resposta.readLine();
            } finally {
                ligacao.disconnect();
            }
        } catch (IOException erro) {
            return null;
        }
    }

    private static HttpURLConnection ligar(Endereco computador, String caminho) throws IOException {
        HttpURLConnection ligacao = (HttpURLConnection) new URL(computador.url() + caminho).openConnection();
        ligacao.setInstanceFollowRedirects(false); // Nunca sair do computador escolhido.
        ligacao.setConnectTimeout(ESPERA);
        ligacao.setReadTimeout(ESPERA);
        if (ligacao.getResponseCode() == HttpURLConnection.HTTP_OK) return ligacao;
        ligacao.disconnect();
        throw new IOException("resposta inesperada");
    }

    private long versaoInstalada() {
        try {
            PackageInfo pacote = tela.getPackageManager().getPackageInfo(tela.getPackageName(), 0);
            return Build.VERSION.SDK_INT >= 28 ? pacote.getLongVersionCode() : pacote.versionCode;
        } catch (PackageManager.NameNotFoundException impossivel) {
            return Long.MAX_VALUE;
        }
    }
}
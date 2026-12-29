package app.deck.celular;

import android.content.SharedPreferences;
import android.webkit.CookieManager;
import java.util.ArrayList;
import java.util.List;

/**
 * Chaves dos computadores que já autorizaram este celular. O navegador prende cada chave a um endereço; aqui elas
 * ficam soltas, para valer quando o computador muda de endereço. Só saem depois da prova. Use na tela principal.
 */
final class Chaveiro {
    private static final String GUARDADAS = "chaves";
    private static final String COOKIE = "deck_chave";
    private static final int MAXIMO = 5;
    private static final int VALIDADE = 400 * 24 * 60 * 60;

    private final SharedPreferences guardados;
    private final CookieManager navegador = CookieManager.getInstance();

    Chaveiro(SharedPreferences guardados) {
        this.guardados = guardados;
    }

    /** Da usada por último para a mais antiga. */
    List<String> chaves() {
        List<String> chaves = new ArrayList<>();
        for (String chave : guardados.getString(GUARDADAS, "").split(","))
            if (Prova.chaveValida(chave)) chaves.add(chave);
        return chaves;
    }

    /** Copia a chave que o navegador recebeu deste endereço, se houver. */
    void guardarDe(Endereco computador) {
        String cookies = computador == null ? null : navegador.getCookie(computador.url());
        if (cookies == null) return;
        for (String cookie : cookies.split(";")) {
            String[] partes = cookie.trim().split("=", 2);
            if (partes.length == 2 && partes[0].equals(COOKIE) && Prova.chaveValida(partes[1])) guardar(partes[1]);
        }
    }

    /** Deixa no navegador a chave deste computador, ou nenhuma se ele não provou quem é, e só então continua. */
    void entregar(Achado achado, Runnable depois) {
        if (achado.chave != null) guardar(achado.chave);
        String cookie = achado.chave == null ? COOKIE + "=; Max-Age=0" : COOKIE + "=" + achado.chave + "; Max-Age=" + VALIDADE;
        navegador.setCookie(achado.endereco.url(), cookie + "; Path=/; HttpOnly; SameSite=Strict", pronto -> depois.run());
    }

    private void guardar(String chave) {
        List<String> chaves = chaves();
        chaves.remove(chave);
        chaves.add(0, chave);
        guardados.edit().putString(GUARDADAS, String.join(",", chaves.subList(0, Math.min(MAXIMO, chaves.size())))).apply();
    }
}

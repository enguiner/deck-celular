package app.deck.celular;

import java.nio.charset.StandardCharsets;
import java.security.GeneralSecurityException;
import java.security.MessageDigest;
import java.security.SecureRandom;
import javax.crypto.Mac;
import javax.crypto.spec.SecretKeySpec;

/**
 * Confere se quem respondeu é o computador que autorizou este celular, sem mostrar a chave a ele.
 * O computador faz a mesma conta em ProvaDoComputador.cs.
 */
final class Prova {
    private static final int TAMANHO_DO_ID = 16;

    private Prova() { }

    static boolean chaveValida(String chave) {
        return chave != null && chave.matches("[0-9A-F]{64}");
    }

    static String novoDesafio() {
        byte[] sorteio = new byte[16];
        new SecureRandom().nextBytes(sorteio);
        return emTexto(sorteio);
    }

    static String idDoCelular(String chave) {
        return assinar(chave, "deck-celular").substring(0, TAMANHO_DO_ID);
    }

    /** O endereço é o que o celular discou: uma resposta repassada por outro aparelho não confere. */
    static boolean confere(String chave, Endereco endereco, String desafio, String resposta) {
        String esperada = assinar(chave, "deck-computador|" + endereco + "|" + desafio);
        return resposta != null && MessageDigest.isEqual(bytes(esperada), bytes(resposta.trim()));
    }

    private static String assinar(String chave, String texto) {
        try {
            String resumo = emTexto(MessageDigest.getInstance("SHA-256").digest(bytes(chave)));
            Mac conta = Mac.getInstance("HmacSHA256");
            conta.init(new SecretKeySpec(bytes(resumo), "HmacSHA256"));
            return emTexto(conta.doFinal(bytes(texto)));
        } catch (GeneralSecurityException impossivel) {
            throw new IllegalStateException(impossivel); // Todo Android tem estas duas contas.
        }
    }

    private static byte[] bytes(String texto) {
        return texto.getBytes(StandardCharsets.UTF_8);
    }

    private static String emTexto(byte[] dados) {
        StringBuilder texto = new StringBuilder();
        for (byte dado : dados) texto.append(Character.forDigit((dado >> 4) & 15, 16)).append(Character.forDigit(dado & 15, 16));
        return texto.toString().toUpperCase(java.util.Locale.ROOT);
    }
}

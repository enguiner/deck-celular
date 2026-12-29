package app.deck.celular;

import java.util.regex.Matcher;
import java.util.regex.Pattern;

/** Endereço do computador. Só aceita endereços de rede local: o Deck nunca abre nada da internet. */
final class Endereco {
    static final int PORTA_PADRAO = 47470;

    private static final Pattern FORMATO =
            Pattern.compile("(\\d{1,3})\\.(\\d{1,3})\\.(\\d{1,3})\\.(\\d{1,3})(?::(\\d{1,5}))?");

    final String maquina;
    final int porta;

    private Endereco(String maquina, int porta) {
        this.maquina = maquina;
        this.porta = porta;
    }

    /** @return nulo quando o texto não é um endereço de rede local. */
    static Endereco ler(String texto) {
        if (texto == null) return null;
        Matcher partes = FORMATO.matcher(texto.trim().replaceFirst("^http://", "").replaceFirst("/$", ""));
        if (!partes.matches()) return null;
        int[] numeros = new int[4];
        for (int i = 0; i < 4; i++) {
            numeros[i] = Integer.parseInt(partes.group(i + 1));
            if (numeros[i] > 255) return null;
        }
        int porta = partes.group(5) == null ? PORTA_PADRAO : Integer.parseInt(partes.group(5));
        if (porta < 1 || porta > 65535 || !redeLocal(numeros[0], numeros[1])) return null;
        return new Endereco(numeros[0] + "." + numeros[1] + "." + numeros[2] + "." + numeros[3], porta);
    }

    String url() {
        return "http://" + this + "/";
    }

    @Override
    public String toString() {
        return maquina + ":" + porta;
    }

    private static boolean redeLocal(int a, int b) {
        return a == 10 || a == 127 || (a == 172 && b >= 16 && b <= 31) || (a == 192 && b == 168) || (a == 169 && b == 254);
    }
}

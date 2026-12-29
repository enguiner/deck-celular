package app.deck.celular;

/** Testes sem biblioteca: o montar.ps1 roda este programa antes de gerar o aplicativo. */
public final class EnderecoTestes {
    public static void main(String[] argumentos) {
        aceita("192.168.0.115", "192.168.0.115:47470");
        aceita(" http://192.168.0.115:47471/ ", "192.168.0.115:47471");
        aceita("10.0.0.5", "10.0.0.5:47470");
        aceita("172.16.0.1", "172.16.0.1:47470");
        aceita("172.31.255.255", "172.31.255.255:47470");
        recusa("172.15.0.1");
        recusa("172.32.0.1");
        recusa("8.8.8.8");
        recusa("192.168.0.256");
        recusa("192.168.0.1:0");
        recusa("192.168.0.1:65536");
        recusa("site.com");
        recusa("192.168.0.1@site.com");
        recusa("192.168.0.1/outra-pagina");
        recusa("");
        recusa(null);
        System.out.println("Endereco: 16 testes passaram");
    }

    private static void aceita(String texto, String esperado) {
        Endereco lido = Endereco.ler(texto);
        if (lido == null || !lido.toString().equals(esperado)) throw new AssertionError(texto + " -> " + lido);
    }

    private static void recusa(String texto) {
        if (Endereco.ler(texto) != null) throw new AssertionError("Deveria recusar: " + texto);
    }
}

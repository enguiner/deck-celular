package app.deck.celular;

/** Os mesmos valores estão em ProvaDoComputadorTestes.cs: se um lado mudar a conta, o teste dele falha. */
public final class ProvaTestes {
    private static final String CHAVE = "A".repeat(64);
    private static final String DESAFIO = "0123456789ABCDEF0123456789ABCDEF";
    private static final String RESPOSTA = "AA6E130F0A3D46AE66C6A8F1526E7383108A3D2D872CE6A0FEBE628B339BCDD6";
    private static final Endereco PC = Endereco.ler("192.168.0.7:47470");

    public static void main(String[] argumentos) {
        conferir(Prova.idDoCelular(CHAVE).equals("76876A999C04A949"), "id do celular");
        conferir(Prova.confere(CHAVE, PC, DESAFIO, RESPOSTA + "\n"), "resposta certa");
        conferir(!Prova.confere(CHAVE, Endereco.ler("192.168.0.8:47470"), DESAFIO, RESPOSTA), "resposta repassada por outro aparelho");
        conferir(!Prova.confere(CHAVE, Endereco.ler("192.168.0.7:47471"), DESAFIO, RESPOSTA), "resposta de outra porta");
        conferir(!Prova.confere("B".repeat(64), PC, DESAFIO, RESPOSTA), "outra chave");
        conferir(!Prova.confere(CHAVE, PC, Prova.novoDesafio(), RESPOSTA), "resposta antiga");
        conferir(!Prova.confere(CHAVE, PC, DESAFIO, ""), "resposta vazia");
        conferir(!Prova.confere(CHAVE, PC, DESAFIO, null), "sem resposta");
        conferir(Prova.novoDesafio().matches("[0-9A-F]{32}") && !Prova.novoDesafio().equals(Prova.novoDesafio()), "desafio sorteado");
        conferir(Prova.chaveValida(CHAVE) && !Prova.chaveValida("a; Path=/") && !Prova.chaveValida(null), "formato da chave");
        System.out.println("Prova: 10 casos certos");
    }

    private static void conferir(boolean certo, String caso) {
        if (!certo) throw new AssertionError(caso);
    }
}

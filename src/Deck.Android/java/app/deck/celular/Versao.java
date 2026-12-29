package app.deck.celular;

/** Compara a versão do aplicativo com a que o computador oferece. */
final class Versao {
    private Versao() { }

    /** @param oferecida número enviado pelo computador; qualquer outro texto não vale como versão. */
    static boolean maisNova(String oferecida, long instalada) {
        return oferecida != null && oferecida.trim().matches("\\d{1,9}") && Long.parseLong(oferecida.trim()) > instalada;
    }
}
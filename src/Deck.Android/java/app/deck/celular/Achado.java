package app.deck.celular;

/** Um computador com o Deck aberto. */
final class Achado {
    final Endereco endereco;
    /** Nula quando este computador ainda não autorizou o celular, ou não provou que autorizou. */
    final String chave;

    Achado(Endereco endereco, String chave) {
        this.endereco = endereco;
        this.chave = chave;
    }
}

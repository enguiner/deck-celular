package app.deck.celular;

public final class VersaoTestes {
    public static void main(String[] argumentos) {
        conferir(true, "401", 400);
        conferir(true, " 10000\n", 9999);
        conferir(false, "400", 400);
        conferir(false, "399", 400);
        conferir(false, "", 1);
        conferir(false, null, 1);
        conferir(false, "-5", -9);
        conferir(false, "<html>", 1);
        conferir(false, "99999999999999999999", 1);
        System.out.println("Versao: 9 casos certos");
    }

    private static void conferir(boolean esperado, String oferecida, long instalada) {
        if (Versao.maisNova(oferecida, instalada) != esperado) throw new AssertionError(oferecida + " contra " + instalada);
    }
}
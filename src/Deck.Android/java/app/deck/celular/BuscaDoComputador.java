package app.deck.celular;

import java.io.IOException;
import java.io.InputStream;
import java.net.DatagramPacket;
import java.net.DatagramSocket;
import java.net.HttpURLConnection;
import java.net.InetAddress;
import java.net.InterfaceAddress;
import java.net.NetworkInterface;
import java.net.SocketTimeoutException;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.Collections;
import java.util.List;

/** Acha o computador no Wi-Fi: pergunta para a rede e espera o Deck responder. Use fora da tela principal. */
final class BuscaDoComputador {
    private static final byte[] PERGUNTA = "DECK-PROCURA".getBytes(StandardCharsets.US_ASCII);
    private static final int PORTAS = 5;
    private static final int ESPERA = 1500;

    private BuscaDoComputador() { }

    /**
     * Tenta primeiro o endereço indicado. Prefere um computador que já autorizou este celular; outro só serve
     * se nenhum conhecido responder. @return nulo quando ninguém respondeu.
     */
    static Achado procurar(Endereco primeiro, List<String> chaves) {
        Achado reserva = primeiro != null && responde(primeiro) ? reconhecer(primeiro, chaves) : null;
        if (serve(reserva, chaves)) return reserva;
        try (DatagramSocket canal = new DatagramSocket()) {
            canal.setBroadcast(true);
            perguntar(canal);
            return ouvir(canal, chaves, reserva);
        } catch (IOException semRede) {
            return reserva;
        }
    }

    private static boolean serve(Achado achado, List<String> chaves) {
        return achado != null && (achado.chave != null || chaves.isEmpty());
    }

    /** Descobre qual chave é deste computador, sem mostrar nenhuma a ele. */
    static Achado reconhecer(Endereco endereco, List<String> chaves) {
        for (String chave : chaves) {
            String desafio = Prova.novoDesafio();
            String resposta = ler(endereco, "api/prova?celular=" + Prova.idDoCelular(chave) + "&desafio=" + desafio);
            if (Prova.confere(chave, endereco, desafio, resposta)) return new Achado(endereco, chave);
        }
        return new Achado(endereco, null);
    }

    /** Confere se quem está no endereço é mesmo o Deck, e não outro aparelho da casa. */
    static boolean responde(Endereco endereco) {
        String resposta = ler(endereco, "api/situacao");
        return resposta != null && resposta.contains("\"autorizado\"");
    }

    /** @return o começo da resposta, ou nulo quando ela não veio ou não é a esperada. */
    private static String ler(Endereco endereco, String caminho) {
        HttpURLConnection pedido = null;
        try {
            pedido = (HttpURLConnection) new URL(endereco.url() + caminho).openConnection();
            pedido.setConnectTimeout(ESPERA);
            pedido.setReadTimeout(ESPERA);
            pedido.setInstanceFollowRedirects(false);
            if (pedido.getResponseCode() != 200) return null;
            byte[] inicio = new byte[256];
            try (InputStream resposta = pedido.getInputStream()) {
                int lidos = resposta.read(inicio);
                return lidos > 0 ? new String(inicio, 0, lidos, StandardCharsets.UTF_8) : null;
            }
        } catch (IOException semResposta) {
            return null;
        } finally {
            if (pedido != null) pedido.disconnect();
        }
    }

    private static void perguntar(DatagramSocket canal) throws IOException {
        for (InetAddress rede : redes()) {
            for (int i = 0; i < PORTAS; i++) {
                try {
                    canal.send(new DatagramPacket(PERGUNTA, PERGUNTA.length, rede, Endereco.PORTA_PADRAO + i));
                } catch (IOException redeFechada) {
                    break; // Uma rede que recusa a pergunta não impede de perguntar nas outras.
                }
            }
        }
    }

    private static Achado ouvir(DatagramSocket canal, List<String> chaves, Achado reserva) throws IOException {
        long fim = System.nanoTime() + ESPERA * 1_000_000L;
        byte[] espaco = new byte[32];
        while (true) {
            int resta = (int) ((fim - System.nanoTime()) / 1_000_000L);
            if (resta <= 0) return reserva;
            canal.setSoTimeout(resta);
            DatagramPacket resposta = new DatagramPacket(espaco, espaco.length);
            try {
                canal.receive(resposta);
            } catch (SocketTimeoutException ninguem) {
                return reserva;
            }
            String texto = new String(espaco, 0, resposta.getLength(), StandardCharsets.US_ASCII);
            if (!texto.startsWith("DECK ")) continue;
            Endereco endereco = Endereco.ler(resposta.getAddress().getHostAddress() + ":" + texto.substring(5));
            if (endereco == null || !responde(endereco)) continue;
            Achado achado = reconhecer(endereco, chaves);
            if (serve(achado, chaves)) return achado;
            if (reserva == null) reserva = achado;
        }
    }

    private static List<InetAddress> redes() throws IOException {
        List<InetAddress> redes = new ArrayList<>();
        for (NetworkInterface placa : Collections.list(NetworkInterface.getNetworkInterfaces())) {
            if (!placa.isUp() || placa.isLoopback()) continue;
            for (InterfaceAddress endereco : placa.getInterfaceAddresses())
                if (endereco.getBroadcast() != null) redes.add(endereco.getBroadcast());
        }
        return redes;
    }
}

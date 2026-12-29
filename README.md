![Celular deitado mostrando o painel do Deck, com teclas de atalho e um botão giratório](design/divulgacao/capa-deck.jpg)

# Deck Celular: use o celular como painel de botões do PC

**Seu celular parado na mesa pode virar o melhor atalho do seu PC.**

Corte no Premiere, troque de cena no OBS e ajuste o zoom com o dedo. O Deck Celular é um painel de atalhos para Windows, no estilo do Stream Deck, que muda sozinho conforme o programa que você está usando. Sem comprar aparelho, sem nuvem e sem criar conta.

**[Teste o painel no site do Deck Celular](https://enguiner.github.io/deck-celular/)**

![Situação: em testes](https://img.shields.io/badge/situação-em_testes-FC773C)
![Sistema: Windows](https://img.shields.io/badge/PC-Windows-3A3F4A)
[![Licença: MIT](https://img.shields.io/badge/licença-MIT-3A3F4A)](LICENSE)

## Baixar

Escolha o que você quer:

| Quero... | Baixe | Para quem é |
|---|---|---|
| **Usar o Deck** | **[Instalador para Windows](https://github.com/enguiner/deck-celular/releases/latest/download/Deck.exe)** (64 bits, cerca de 60 MB) | Quem quer testar, sem programar |
| **Fazer a minha versão** | **[Código em ZIP](https://github.com/enguiner/deck-celular/archive/refs/heads/main.zip)** | Quem quer mudar o programa |

### Instalador

1. Abra o `Deck.exe` e clique em **Instalar**.
2. Quando o Windows perguntar sobre a rede, permita somente em **redes privadas**.
3. Aponte a câmera do celular para o QR Code que aparece no PC.

> **É uma versão de testes.** O Windows pode mostrar uma tela azul, porque o Deck não tem assinatura digital paga: clique em **Mais informações** e em **Executar assim mesmo**. Achou um problema? [Conte aqui](https://github.com/enguiner/deck-celular/issues/new).

O passo a passo completo está no [guia](GUIA.md). Todas as versões ficam na [página de versões](https://github.com/enguiner/deck-celular/releases).

### Código

O código é aberto. Baixe o ZIP ou clique em **Fork**, mude o que quiser e gere o seu próprio Deck. O [guia](GUIA.md#fazer-a-sua-versão) mostra como compilar e onde fica cada parte.

## Veja o painel em ação

![Demonstração: uma tecla é tocada e depois segurada, o painel troca para o OBS e para o Windows, e o botão giratório muda o volume](design/divulgacao/demo.gif)

<sub>Animação feita com o protótipo do design. No aplicativo, cada tecla de programa vai mostrar o logo instalado no seu PC.</sub>

## O que ele faz

- **Mudar sozinho.** Abriu o Premiere, aparecem os botões do Premiere. Abriu um programa sem perfil, aparecem copiar, colar e desfazer.
- **Mais de uma ação por tecla.** Toque, toque duas vezes ou segure. Tocar em "Cortar" corta o clipe; segurar corta todas as faixas.
- **Botão giratório.** Gire com o dedo para mover a agulha, dar zoom ou mudar o volume.
- **Abrir aplicativos.** Uma área só com os seus programas: toque no logo para abrir ou trazer para a frente.
- **Abrir no navegador.** Aponte a câmera para o QR Code e pronto: nada para instalar no celular. Se preferir, há um aplicativo para Android, que recebe as novidades pelo próprio Wi-Fi.
- **Ficar na sua rede.** Funciona pelo Wi-Fi local; o cabo USB no Android vem depois. Só entra o celular que digitar o código mostrado no PC.

## Botões que já vêm prontos

| Programa | Alguns botões | Giratório |
|---|---|---|
| **Premiere** | Cortar, Apagar e juntar, Marcador, Velocidade, Exportar | Agulha, Zoom, Áudio |
| **OBS** | Câmera, Tela do PC, Microfone mudo, Gravar, Entrar ao vivo | Mic, PC, Música |
| **Illustrator** | Caneta, Formas, Agrupar, Criar contornos, Exportar telas | Zoom, Pincel, Mover |
| **Affinity** | Caneta, Formas, Agrupar, Converter em curvas, Exportar | Zoom, Pincel, Mover |
| **Windows** | Downloads, Navegador, Tocar e pausar, Sem som, Bloquear PC | Volume, Rolar, Zoom |

A lista completa está em [`dados/perfis-iniciais.json`](dados/perfis-iniciais.json). Alguns atalhos ainda estão sendo conferidos.

## Monte do seu jeito

No PC, arraste uma ação até a tecla, troque o nome e escolha o que acontece em cada gesto. Depois, guarde as suas teclas em um arquivo para usar em outro computador.

![Editor do Deck no PC, com o painel no centro e a lista de ações à direita](design/divulgacao/editor.png)

## Em que pé está

- [x] Design do celular e do PC
- [x] Botões iniciais dos programas
- [x] Especificação técnica e regras de segurança
- [x] Ligar o celular ao PC por QR Code e Wi-Fi
- [x] Enviar atalhos e trocar de botões sozinho
- [x] Editor de botões no PC
- [x] Botão giratório
- [x] Aplicativo para Android, com atualização pelo Wi-Fi
- [x] Área para abrir aplicativos
- [x] Exportar e importar as teclas
- [x] Abrir junto com o Windows
- [ ] Tempo real da agulha do Premiere (em teste)
- [ ] Ligação por cabo USB no Android
- [x] Publicar o código e o instalador
- [x] Controle do OBS (testado só com um OBS simulado)
- [ ] Montar botões com ajuda de IA

## Quer participar?

- **Usa outro programa?** [Conte quais botões fariam falta](../../issues/new).
- **Programa em C# ou JavaScript?** Comece pelo [`INSTRUCOES.md`](INSTRUCOES.md), que explica a tecnologia e as regras de segurança, e pelo [guia](GUIA.md#fazer-a-sua-versão).
- **Quer acompanhar?** Clique em **Star** no alto da página para achar o projeto depois.

<details>
<summary><strong>Tecnologia e limites conhecidos</strong></summary>

- **No PC:** C# com .NET 10 e ASP.NET Core, em um único `.exe`.
- **No celular:** HTML, CSS e JavaScript, direto no navegador ou no aplicativo para Android.
- **Conexão:** HTTP local, sem criptografia. Use somente em redes de confiança, nunca em Wi-Fi público.
- **iPhone:** só pelo navegador, no Wi-Fi.

| Pasta | Conteúdo |
|---|---|
| `src/` | Código do programa do PC, do aplicativo Android e do plugin do Premiere |
| `testes/` | Testes automáticos |
| `design/` | Telas, protótipo, texturas e imagens de divulgação |
| `dados/` | Botões, atalhos, ícones e cores |

</details>

## Licença

Criado por Enguiner, com licença [MIT](LICENSE): use, mude e compartilhe, mantendo o crédito. As peças de outros autores estão em [licenças de terceiros](LICENCAS-DE-TERCEIROS.md).

<sub>Premiere, Illustrator, Affinity, OBS, Stream Deck e Windows são marcas de seus donos. Este projeto não tem vínculo com eles.</sub>

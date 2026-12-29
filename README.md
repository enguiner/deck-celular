# Deck

**Seu celular parado na mesa pode virar o melhor atalho do seu PC.**

Corte no Premiere, troque de cena no OBS e gire o zoom com o dedo. O Deck é um projeto aberto de painel de botões para Windows que muda sozinho conforme o programa que você está usando. Sem comprar aparelho, sem nuvem e sem criar conta.

> **Situação: em projeto.** O design, os perfis de botões e as instruções de construção estão prontos. O aplicativo ainda não foi programado, então não há nada para instalar.

![Tela do celular com as teclas](design/telas/celular-teclas.png)

## A ideia

- O celular fica deitado na mesa e abre o painel no navegador, sem instalar nada nele.
- O PC roda um programa leve, com ícone perto do relógio.
- Os botões mudam conforme o programa aberto: Premiere, Affinity, Illustrator, Windows, OBS e outros.
- Cada tecla aceita tocar, tocar duas vezes ou segurar, e há um botão giratório.
- Tudo funciona no Wi-Fi local ou por cabo USB no Android, sem nuvem nem conta.

![Editor de botões no PC](design/telas/pc-botao-giratorio.png)

## O que há aqui

| Caminho | Conteúdo |
|---|---|
| [`INSTRUCOES.md`](INSTRUCOES.md) | Especificação completa: etapas, tecnologia, segurança e testes |
| [`PASSAGEM.md`](PASSAGEM.md) | Onde o trabalho parou e as decisões tomadas |
| `design/` | Telas, código do protótipo e texturas |
| `dados/` | Perfis, atalhos, ícones e cores |

## Próximos passos

1. Ligar o celular ao PC por QR Code e código de 4 números.
2. Enviar atalhos e trocar de perfil conforme o programa aberto.
3. Editor de botões no PC, giratório e OBS.

A tecnologia prevista é C# com .NET 10, ASP.NET Core e páginas em HTML, CSS e JavaScript.

## Limites conhecidos

- Os atalhos dos perfis ainda não foram testados nos programas.
- A conexão local prevista é HTTP, sem criptografia. Use somente em redes de confiança.

## Licença

Criado por Enguiner. Licença [MIT](LICENSE). Premiere, Illustrator, Affinity, OBS, Windows e Stream Deck são marcas de seus donos. Este projeto não tem vínculo com eles.

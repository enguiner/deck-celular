# Guia do Deck

Como instalar, usar e modificar. Transforma o celular em um painel de botões para controlar o computador com Windows, pelo Wi-Fi. Tem um programa para o computador e um aplicativo para Android. Em outros aparelhos, o deck abre no navegador.

## Instalar

1. Baixe o `Deck.exe` na [página de versões](https://github.com/enguiner/deck-celular/releases/latest). Precisa ser Windows de 64 bits.
2. **Computador:** dê dois cliques no `Deck.exe` e clique em **Instalar**. Quando o Windows perguntar sobre o firewall, marque **somente redes privadas** e clique em **Permitir**.
3. **Celular Android:** na tela "Instalar no celular", aponte a câmera para o QR Code e siga os passos.
4. Abra o Deck no celular, digite o código que aparece em "Conectar celular" e pronto.

O Windows pode mostrar uma tela azul dizendo que protegeu o computador, porque o Deck não tem assinatura digital paga. Se você baixou da página oficial, clique em **Mais informações** e em **Executar assim mesmo**.

Para usar sem instalar, aponte a câmera para o QR Code da tela "Conectar celular".

Clique com o botão direito no ícone do Deck, perto do relógio (talvez dentro da setinha `^`), para: abrir, conectar ou instalar no celular, trocar a rede do QR Code, desconectar todos os celulares, ver o tempo de resposta e as quedas da conexão, ligar ou desligar **Abrir com o Windows** e sair.

**Área de aplicativos:** a tecla **Aplicativos** só abre programas ou traz para a frente os que já estão abertos. No editor, escolha uma tecla dela e clique em um programa na coluna Ações, em Aplicativos.

**Abrir com o Windows** já vem ligado depois de instalar: o Deck abre só com o ícone, sem janela. As medidas de tempo e de quedas ficam só neste PC, em `%APPDATA%\Deck\resposta.json`.

**Atualizar:** abra o `Deck.exe` novo e clique em **Atualizar**. **Remover:** Configurações > Aplicativos > Aplicativos instalados > Deck. Os botões e escolhas ficam guardados em `%APPDATA%\Deck`.

**Atualizar o aplicativo do celular:** atualize o `Deck.exe` no computador. Ao conectar, o aplicativo mostra "Atualização do Deck"; toque em **Atualizar**. Não precisa de QR Code. Na primeira vez, o Android pede para permitir que o Deck instale aplicativos.

## Montar as teclas

Dê dois cliques no ícone do Deck, perto do relógio. Clique em uma tecla e mude embaixo. Tudo é salvo na hora e aparece no celular.

- **Arraste uma ação** da coluna da direita até a tecla, ou escolha a tecla e clique na ação. Arrastar uma tecla até outra troca as duas de lugar.
- **Tocar, Tocar duas vezes e Segurar:** cada tecla pode fazer até três coisas. Com "Tocar duas vezes", o toque simples espera um instante.
- **Atalho ou comando:** clique em **Gravar atalho** e aperte as teclas, ou escreva. Exemplos: `Ctrl + Shift + S`; vários passos: `Ctrl + S, Pausa 0,3 s, Ctrl + M`; site: `https://www.youtube.com`.
- **Botão giratório:** clique nele para mudar as três funções, o que cada lado faz e a sensibilidade.
- **1, 2 e +:** páginas de teclas. No celular, deslize para o lado.
- **Testar no PC** faz a ação de verdade, no programa da tecla.
- **Exportar teclas** guarda todas em um arquivo, e **Importar teclas** troca as atuais pelas do arquivo. Dá para desfazer. O arquivo não leva celulares autorizados, logos trocados nem pastas escolhidas em uma janela. Use só arquivos de quem você confia. As cópias de `%APPDATA%\Deck\copias` também podem ser importadas.
- **Ver celulares**, no alto, mostra os celulares autorizados e remove um só. O removido precisa de um código novo para voltar.
- **Desfazer** volta uma mudança por vez, até fechar o Deck. Além disso, a primeira mudança de cada dia guarda uma cópia do arquivo em `%APPDATA%\Deck\copias` (as 10 últimas).

### Tempo da agulha no Premiere

Precisa do Premiere 2027 ou mais novo. Baixe e abra o arquivo `Deck-para-Premiere.ccx`, da página de versões, e clique em **Instalar** no Creative Cloud, que avisa que o plugin não vem da loja. No Premiere, abra **Janela > Plugins UXP > Deck**: o painel deve mostrar "Ligado ao Deck". Com ele, girar em **Agulha** move a agulha mesmo com outro programa na frente. Para remover: Creative Cloud > Plugins > Gerenciar plugins.

### OBS

O Deck e o OBS precisam estar no mesmo computador. A tecla **OBS** aparece no celular depois que o OBS for aberto pela primeira vez.

1. No OBS, abra **Ferramentas > Configurações do servidor WebSocket**, marque **Ativar servidor WebSocket** e clique em **OK**. O Deck lê a senha do arquivo do próprio OBS, então não é preciso digitar nada.
2. Dê às cenas os nomes que estão nas teclas: **Câmera**, **Tela do PC**, **Câmera e tela** e **Intervalo**. Se preferir os seus nomes, mude o comando da tecla no editor, por exemplo `Cena: Sala`.
3. Para as teclas e o giratório de som e a **Legenda**: o microfone e o som do PC vêm de **Configurações > Áudio**; a música é uma fonte chamada **Música**; a legenda é uma fonte chamada **Legenda**, na cena que está no ar.

**Transição** exige o modo estúdio. **Marcador** exige uma gravação em MP4 híbrido. **Capturar tela** guarda a imagem na pasta das gravações. **Entrar ao vivo** pede um segundo toque para confirmar.

### Se o celular não achar o computador

- **O Wi-Fi do PC precisa estar como rede privada.** Configurações > Rede e Internet > Wi-Fi > Propriedades da rede > **Rede privada**. Faça isso só na sua rede de casa ou do trabalho.
- O celular precisa estar no mesmo Wi-Fi do PC, não na rede de visitantes nem nos dados móveis.
- No aplicativo, toque em **Digitar o endereço**. Ele aparece no PC, na tela "Instalar no celular".
- Se o PC tiver mais de uma rede, clique com o botão direito no ícone e escolha outra em **Rede usada pelo celular**.

### Se a tela apagar ao usar pelo navegador

O aplicativo mantém a tela acesa. O navegador nem sempre consegue:

- **Android:** Configurações > Tela > Tempo limite da tela (em alguns, "Suspensão") > escolha o maior tempo.
- **iPhone:** Ajustes > Tela e Brilho > Bloqueio Automático > **Nunca**. Volte ao normal depois.

## Limites conhecidos

- **A conexão local é HTTP, sem criptografia.** Alguém no mesmo Wi-Fi, com conhecimento técnico, pode ver a conversa entre o celular e o PC, copiar a chave de acesso ou se passar pelo computador. Use em redes de confiança, não em Wi-Fi público.
- O Windows ignora teclas enviadas a um programa aberto como administrador. O celular avisa quando isso acontece.
- Se o endereço do PC mudar no Wi-Fi, o aplicativo acha o novo sozinho e não pede código: antes de entregar a chave, ele confere se é o mesmo PC. Pelo navegador, o código é pedido outra vez.
- Essa conferência não protege contra quem consegue ler ou desviar a conversa na rede, porque ela não é criptografada.
- O celular mostra o tempo da agulha só com o plugin do Premiere ligado e uma sequência aberta. Sem isso, mostra os passos do giro, como +3. O volume é o valor verdadeiro do Windows.
- "Rolar" age no programa que está na frente. Se o ponteiro estiver fora dele, o Deck leva o ponteiro até lá.
- A conexão por cabo USB ainda não existe: depende do `adb`, do Google.
- Um botão de programa (Premiere, Affinity, Illustrator) traz esse programa para a frente antes de agir. Se ele estiver fechado, o celular pede para abrir. Os botões do Geral agem no programa que estiver na frente.
- Atalhos que fecham ou trocam a janela, como `Ctrl + W`, não dá para gravar: precisam ser escritos.
- Alguns sinais mudam de tecla conforme o teclado. Em teclado brasileiro, `Ctrl + `` pode não ser o mesmo do Premiere.
- Aplicativos no formato antigo da Microsoft Store (Calculadora, Configurações) não aparecem na lista de programas.
- O controle do OBS foi testado só com um OBS simulado.

## Fazer a sua versão

A licença MIT permite usar, mudar e distribuir, mantendo o aviso de copyright do arquivo `LICENSE`. Precisa do Windows e do SDK do .NET 10.

1. Clique em **Fork** no GitHub, ou baixe o código em **Code > Download ZIP**.
2. Mude o que quiser. Os botões prontos ficam em `dados/perfis-iniciais.json`; as telas, em `src/Deck.Servidor/web`.
3. Compile e teste:

```powershell
dotnet build Deck.slnx
dotnet test Deck.slnx
```

Para rodar sem abrir a porta para a rede e sem mexer na configuração de verdade:

```powershell
dotnet run --project src/Deck.Windows -- --so-neste-pc --dados C:\Temp\deck-teste
```

### Gerar os instaladores

1. Aplicativo Android. Precisa, em `%USERPROFILE%\Android`, do JDK 17 ou mais novo e dos pacotes `build-tools` e `platforms;android-35` do SDK do Android:

```powershell
powershell -ExecutionPolicy Bypass -File src/Deck.Android/montar.ps1
```

2. `Deck.exe`, já com o aplicativo dentro (fica em `publicado/`):

```powershell
dotnet publish src/Deck.Windows -c Release -o publicado
```

**O seu aplicativo Android tem a sua própria chave,** criada na primeira montagem. Por isso, desinstale o Deck oficial do celular antes de instalar o seu.

**Guarde uma cópia da pasta `src/Deck.Android/chave`.** Ela assina o aplicativo e fica fora do Git, porque é secreta. Sem ela, o Android não aceita atualizar o aplicativo: seria preciso desinstalar e instalar de novo.

Para lançar uma versão nova, mude `Version` em `Directory.Build.props`. Se o aplicativo do celular mudou, rode os dois passos acima, nesta ordem: o celular só se atualiza quando o número do aplicativo embutido aumenta.

Se a pasta do projeto tiver um caminho muito longo, o Windows pode recusar a compilação (limite de 260 caracteres). Use uma pasta curta ou acrescente `--artifacts-path C:\Temp\deck`.

3. Plugin do Premiere (fica em `publicado/`). Ao mudar o plugin, aumente `version` em `manifest.json`:

```powershell
powershell -ExecutionPolicy Bypass -File src/Deck.Premiere/montar.ps1
```

### Organização

| Pasta | O que tem |
|---|---|
| `src/Deck.Dominio` | Regras: atalhos, edição e escolha do perfil, código de conexão, toque repetido ou atrasado |
| `src/Deck.Servidor` | Páginas, WebSocket, segurança e `perfis.json` |
| `src/Deck.Windows` | Teclas, programa em primeiro plano, bandeja e instalação. Gera o `Deck.exe` |
| `src/Deck.Android` | Aplicativo do celular: acha o computador e mostra as telas dele em tela cheia |
| `src/Deck.Premiere` | Plugin que lê e move a agulha. É ele que procura o Deck |
| `testes/` | Testes automáticos, sem apertar teclas de verdade |

A configuração fica em `%APPDATA%\Deck\perfis.json`, e os erros em `%APPDATA%\Deck\erros.log`.

### Licenças de terceiros

Veja [`LICENCAS-DE-TERCEIROS.md`](LICENCAS-DE-TERCEIROS.md).

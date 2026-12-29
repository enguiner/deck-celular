# Deck: instruções para a IA que vai programar

Você vai construir um app para o Enguiner. Leia este arquivo inteiro antes de escrever código. Fale com ele em português do Brasil, em linguagem simples: ele é designer e editor de vídeo, não programador.

## 1. O que é

Um app que transforma o celular em um painel de botões (como um Stream Deck) para controlar o computador com Windows.

- No PC roda um programa leve, com ícone perto do relógio.
- No celular não se instala nada: a tela abre no navegador, pelo Wi-Fi, lendo um QR Code.
- O celular fica **deitado** na mesa.
- Tem de funcionar com **qualquer programa** do Windows. Quando o programa aberto não tem botões próprios, aparecem os botões gerais (copiar, colar, desfazer...).

## 2. O que fazer agora

**Esta é a versão 6 destas instruções.** O visual mudou: teclas todas em grafite azulado, com textura, e um só destaque laranja (seção 3). As teclas coloridas da versão 5 foram descartadas. Se você já começou por uma versão anterior, aproveite o que está pronto: compare com o código atual, liste as diferenças no `PASSAGEM.md` e adapte. O formato dos dados é o mesmo da versão 5 (seção 8).

Construa **somente as etapas 1 e 2** e pare. Mostre o resultado, diga ao Enguiner como testar e espere o "ok" dele.

### Etapa 1: ligar o celular ao PC
1. Programa no Windows com servidor local e ícone na bandeja (abrir, conectar celular, sair).
2. Tela "Conectar celular" no PC, com QR Code real e código de 4 números.
3. Tela do celular para digitar o código e, depois, o deck.
4. Conexão por **Wi-Fi** e por **cabo USB** no Android (seção 6).
5. Reconexão automática e silenciosa. A tela "O computador não respondeu" só aparece depois de 3 segundos sem conexão.
6. Vibração curta a cada toque, onde o navegador permitir.

**Pronto quando:** com o Premiere aberto e um clipe na linha do tempo, tocar em "Cortar" corta no Premiere, por Wi-Fi e por cabo.

### Etapa 2: funcionar em todos os programas
1. Os botões gerais e os perfis Premiere, Affinity, Illustrator e Windows.
2. **Troca automática:** o celular muda de perfil quando o programa em primeiro plano muda. Sem perfil próprio, mostra "Geral".
3. Tocar no logo de um programa mostra as opções dele e fixa esse perfil até o programa em primeiro plano mudar.
4. **Segurar** (450 ms) executa a segunda ação. A tecla mostra um ponto quando ela existe e troca o nome enquanto está segurada. Depois de segurar, soltar não executa o toque.
5. **Páginas:** deslizar para o lado troca de página. Deslizar nunca executa um botão.
6. Só visual escuro. O modo claro ficou no estilo anterior.

**Pronto quando:** Copiar e Colar funcionam em um programa que nunca foi configurado, e o celular troca sozinho entre "Premiere" e "Geral".

### Depois (não faça agora, mas deixe o código preparado para receber)
- **Etapa 3, editor no PC:** toque, duplo e segurar por botão; **gravar o atalho** apertando as teclas; sequências com pausas; páginas; adicionar programa; **desfazer**; cópia de segurança automática, exportar e importar.
- **Etapa 4, giratório e Premiere:** botão giratório com − e + (três funções por programa) e um plugin UXP no Premiere (25.6 ou mais novo) que lê e move a agulha. O plugin só faz conexões de saída, então o Deck escuta e o plugin se conecta. Sem o plugin, use atalhos e não mostre tempo inventado.
- **Etapa 5, OBS:** cenas, gravação e ao vivo pelo obs-websocket, com a luz do botão seguindo o estado real.
- **Etapa 6, IA monta botões:** servidor MCP local para Claude e ChatGPT. A IA só **propõe**; o Enguiner aprova na tela. Antes de aplicar, salve uma cópia. Por padrão a IA não executa botões.

Até a etapa 4, a parte do botão giratório aparece inteira, mas mostra "Em breve". Até a etapa 5, o OBS fica escondido. O toque duplo só existe quando estiver configurado: sem ele, o toque simples executa **sem espera**.

### Por que estas escolhas
Pesquisa feita em 28/12/2026. O Stream Deck da Elgato já tem três ações por tecla e, na versão 8, IA que monta botões. Nas avaliações do aplicativo de celular dele aparecem quedas de conexão e atraso. Por isso, **conexão estável e resposta rápida vêm antes de qualquer função nova**.

## 3. O que vem nesta pasta

| Caminho | O que é |
|---|---|
| `design/telas/` | Imagens do estilo novo: três do celular (`celular-*.png`) e três do PC (`pc-*.png`) |
| `design/fonte/` | Código do protótipo aprovado: medidas, cores, textos e comportamento exatos |
| `dados/perfis-iniciais.json` | Perfis, botões e atalhos. `perfis` entra no app; `modelos` é para a etapa 3 |
| `dados/icones.json` | Desenho (atributo `d` de SVG, área 24 × 24) de cada ícone |
| `dados/cores-estilo-novo.json` | Cores, fundos e sombras do estilo novo |
| `design/texturas/` | `grao.png` (plástico fosco das teclas) e `metal.png` (metal escovado da carcaça) |
| `dados/cores.json` | Cores do estilo anterior, só para consulta |

### Qual estilo seguir

- **Deck e editor:** `Teclas.dc.html` e `EditorTeclas.dc.html`. Corpo de metal escovado escuro, dividido em três partes: programas (2 × 3, com a sexta posição livre para outro programa), opções (4 × 3) e uma **parte só para o botão giratório**, à direita.
- **Uma cor só:** todas as teclas são grafite azulado com ícone e texto claros. Não use cor por função. O laranja `#FC773C` marca somente o que está ativo: programa aberto, página, função do giratório, tecla ligada e tecla segurada.
- **Teclas que ligam e desligam** (OBS, mudo): grafite quando desligadas, laranja quando ligadas. Vermelho só para gravando e ao vivo.
- **Textura:** grão bem fino nas teclas e metal escovado na carcaça, com as imagens de `design/texturas`. O laranja e os fundos do PC são lisos. O giratório é um disco de metal com borda serrilhada.
- **Letra sempre dentro da tecla (o Enguiner pediu):** nome da tecla em Inter 500, 12 px na largura do desenho, no máximo duas linhas, com folga dos dois lados. Letra e ícone acompanham o tamanho da tecla: veja `.tecla` e `@container` em `EditorTeclas.dc.html`. Faça o mesmo no celular. No editor, abaixo de 700 px o giratório desce para baixo das teclas (`pc-janela-estreita.png`).
- **Apertar:** a tecla afunda 2 px. O programa escolhido tem contorno laranja.
- **Giratório:** arrastar em círculo, um passo a cada 15 graus, com vibração curta. − e + dão um passo. As três funções ficam em botões abaixo dele. No PC, clicar no giratório abre os ajustes: nome da função, ação ao girar para cada lado e sensibilidade de 1 a 5.
- **Conexão:** `Conectar`, `ConectarPC` e `SemConexao` mantêm textos e disposição, mas com as cores do estilo novo.
- A tecla **Windows** junta dois perfis dos dados: página 1 = `Geral`, página 2 = `Windows`. É ela que fica marcada quando o programa aberto não tem perfil próprio.
- Com mais de 6 programas, a área dos logos rola para cima e para baixo. O programa aberto aparece sempre visível.
- Os arquivos `Conectar`, `ConectarPC` e `SemConexao` ainda estão com as cores antigas. Troque pelas de `dados/cores-estilo-novo.json`.
- As pastas `estilo-anterior` são só consulta.

### Logos oficiais dos programas (obrigatório)

O Enguiner quer ver o **logo oficial** de cada programa na tecla. Não desenhe, não baixe da internet e não inclua logos de terceiros no projeto. Pegue do próprio Windows:

1. Leia o ícone do programa instalado, a partir do `.exe` ou do atalho do Menu Iniciar, no maior tamanho disponível (256 px). Sugestão: `IShellItemImageFactory` ou `SHGetImageList` com `SHIL_JUMBO`.
2. Para aplicativos da Microsoft Store, use o logo do pacote instalado.
3. Guarde em `%APPDATA%\Deck\icones` e atualize quando o programa mudar de versão.
4. Mostre com fundo transparente e proporção original, sem recortar, esticar ou trocar a cor.
5. No editor, permita trocar por uma imagem do computador (PNG, ICO ou SVG).
6. Se não achar o ícone, mostre a primeira letra do nome em uma tecla neutra.

As imagens em `design/telas` mostram desenhos provisórios no lugar dos logos.

**O design é a lei.** O Enguiner desenhou cada tela com um motivo. Reproduza igual: posições, textos, cores, cantos e sombras. Não simplifique nem "melhore". Se algo não puder ficar igual, pergunte antes.

Os arquivos `.dc.html` são só referência. Não reaproveite o `support.js` nem a estrutura deles: escreva HTML, CSS e JavaScript normais.

- Letra: **Inter** em tudo. Guarde os arquivos das fontes no projeto (licença OFL), sem buscar na internet.
- O celular do desenho tem 844 × 390. Adapte a outros tamanhos deitados sem cortar nada. Com o celular em pé, mostre um aviso para girar.

## 4. Tecnologia

- **C# com .NET 10** (versão com suporte longo), gerando um único `.exe` que não exige instalar nada no PC do usuário.
- **ASP.NET Core (Kestrel)** para servir as páginas e **WebSocket** para os toques.
- **SendInput** (Windows) para enviar os atalhos.
- **SetWinEventHook** com `EVENT_SYSTEM_FOREGROUND` para saber qual programa está em primeiro plano.
- Páginas em HTML, CSS e JavaScript puros, embutidas no `.exe`.
- **QRCoder** (licença MIT) para o QR Code. Evite outras bibliotecas sem necessidade real.
- Configuração em `%APPDATA%\Deck\perfis.json`, gravada de forma segura (arquivo temporário e depois troca). Se o arquivo estiver corrompido, guarde uma cópia e volte aos perfis iniciais.

Se preferir outra tecnologia, explique o motivo ao Enguiner e espere a resposta.

## 5. Organização do código

```
src/
  Deck.Dominio/      regras: perfis, botões, atalhos, escolha do perfil, código de conexão
  Deck.Windows/      SendInput, programa em primeiro plano, bandeja, abrir pasta e programa
  Deck.Servidor/     Kestrel, WebSocket, páginas, arquivo de configuração
    web/celular/  web/pc/  web/comum/
testes/
  Deck.Dominio.Testes/  Deck.Servidor.Testes/
```

- `Deck.Dominio` não conhece Windows, rede nem tela. O acesso ao teclado e ao programa ativo passa por interfaces, para poder testar sem apertar teclas de verdade.
- Siga *Engenharia de Software Moderna* (Marco Tulio Valente): responsabilidade única, funções curtas, dependências explícitas, sem código duplicado e sem exagero de arquitetura.
- Nomes do código em português, iguais aos termos da tela: perfil, botão, atalho, ação.

## 6. Conexão por cabo (Android)

- Use `adb reverse tcp:PORTA tcp:PORTA`: o celular abre `http://localhost:PORTA` pelo cabo.
- `localhost` é tratado como endereço seguro pelo navegador. Assim o bloqueio de descanso de tela (`navigator.wakeLock`) deve funcionar pelo cabo, o que não acontece no Wi-Fi com HTTP. Teste e confirme.
- Exige a Depuração USB ligada no celular. Mostre o passo a passo na primeira vez e explique que pode ser desligada depois.
- Confira a licença do `adb` antes de incluir no programa. Se não puder incluir, oriente a instalação oficial.
- O código de 4 números continua obrigatório pelo cabo.
- Se o cabo sair, volte para o Wi-Fi sozinho quando o celular já estiver autorizado.
- iPhone: só Wi-Fi nesta versão. Não conte com vibração pelo navegador nele.

## 7. Segurança (obrigatório)

Este programa aperta teclas no computador. Quem estiver no mesmo Wi-Fi não pode conseguir usá-lo sem autorização.

1. O celular envia **somente o `id` do botão e o gesto** (`toque`, `duplo` ou `segurar`). Nunca aceite teclas, caminhos ou comandos vindos do celular.
2. O código de 4 números vale por 2 minutos e para uma conexão. Depois de 5 erros, gere outro código e bloqueie novas tentativas por 30 segundos.
3. Código certo gera uma chave aleatória longa, guardada no celular. Toda conexão sem chave válida é recusada. O PC pode desconectar todos os celulares.
4. As telas do PC só abrem no próprio computador (`localhost`). Confira os cabeçalhos `Host` e `Origin`, inclusive no WebSocket.
5. Nada de nuvem, conta, telemetria ou acesso pela internet.
6. Não desligue o firewall nem crie regra escondida. Oriente o Enguiner a permitir somente em **redes privadas** quando o Windows perguntar.
7. A conexão local é HTTP, sem criptografia. Registre isso no README como limite conhecido.

## 8. Cuidados e formato dos dados

- **Soltar as teclas:** sempre solte Ctrl, Shift, Alt e Win, mesmo se houver erro no meio. Tecla presa é o pior defeito possível aqui.
- **Toque duplo:** um toque executa uma vez. Comando que chegar depois de a conexão cair é descartado, nunca executado atrasado.
- **Bloquear PC:** `Win + L` não funciona por SendInput. Use `LockWorkStation`.
- **Programa aberto como administrador:** o Windows ignora as teclas enviadas. Detecte e avise no celular: "Este programa está aberto como administrador".
- **Word em português:** os atalhos são outros (salvar é `Ctrl + B`). Por isso existe um modelo próprio.
- **Tela do celular apagando no Wi-Fi:** o bloqueio de descanso de tela do navegador exige endereço seguro. Pelo cabo, veja a seção 6. No Wi-Fi, teste uma alternativa e, se não funcionar, mostre como aumentar o tempo de tela do aparelho.
- **Tela cheia:** ofereça um botão no Android. No iPhone, pode não estar disponível no navegador.
- **Mais de uma rede no PC:** escolha o endereço da rede ativa e deixe trocar se o QR Code não abrir.
- **"Pasta Criativos":** na primeira vez, o PC pede para escolher a pasta. Não invente o caminho.

### Formato dos dados (versão 2)

- Cada perfil tem `paginas`, com até 12 botões cada.
- Cada botão tem `gestos`: `toque`, `duplo` e `segurar`. `null` quer dizer que o gesto não faz nada.
- `giratorio` lista as três funções do botão giratório, com a ação de cada lado (`esquerda`, `direita`) e a `sensibilidade`: 1 = passo a cada 45 graus, 2 = 30, 3 = 15, 4 = 10, 5 = 6. `medida`: `tempo` (só com o plugin do Premiere), `porcentagem` (valor real, como o volume) ou `passos` (mostra +3 ou −2; não invente um valor que o programa não informa).
- Guarde o número da `versao` e converta arquivos antigos ao abrir.

### Como ler `tipo` e `valor`

| `tipo` | `valor` | O que fazer |
|---|---|---|
| `atalho` | `Ctrl + Shift + S` | Apertar juntas, soltar na ordem inversa |
| `atalho` | `Tecla de mídia: tocar` | Tecla de mídia do Windows |
| `sequencia` | `Ctrl + S, Pausa 0,3 s, Ctrl + M` | Um passo depois do outro. Separador: vírgula com espaço |
| `programa` | `Chrome` | Abrir o programa instalado. Se não achar, pedir o local no PC |
| `pasta` | `Downloads` | Abrir a pasta no Explorador |
| `obs` | texto | Só na etapa 5 |

Os atalhos e os nomes em `processos` foram preenchidos sem teste nos programas instalados. **Confira cada um** e liste para o Enguiner os que mudaram.

## 9. Testes

- Escreva os testes junto com o código. Cubra ao menos: leitura dos atalhos, teclas soltas em caso de erro, segurar sem repetir o toque, deslizar sem executar, conversão dos dados da versão 1, escolha do perfil pelo programa ativo, validade e bloqueio do código, recusa de conexão sem chave, nome mais longo cabendo na tecla em telas de 360 a 1360 px de largura e arquivo de configuração corrompido.
- Meta de resposta: do toque no celular à tecla no PC em menos de 100 ms na maioria dos toques, no Wi-Fi local. Meça e informe o resultado.
- Diga com clareza o que você testou de verdade e o que só o Enguiner pode testar (celular, Premiere, Affinity). Nunca diga que funciona sem ter testado.

## 10. Como trabalhar

1. Confira se o PC tem Git e o SDK do .NET 10. Se faltar, peça autorização ao Enguiner antes de instalar.
2. Inicie o Git e faça commits pequenos, com mensagem clara em português.
3. Comece pelo caminho mais curto de ponta a ponta: um botão no celular que copia um texto no Bloco de Notas. Depois complete o resto.
4. Mantenha o `PASSAGEM.md` atualizado: o que está pronto, o que está em andamento, o que falta e as decisões tomadas. Outra IA pode continuar o trabalho a partir dele.
5. Crie um `README.md` com como abrir, testar e gerar o `.exe`.
6. Só pergunte quando a resposta mudar o resultado. Quando o Enguiner precisar fazer algo, diga exatamente onde clicar.

## 11. O que entregar no fim das etapas 1 e 2

- O `Deck.exe` funcionando.
- O código com os testes passando.
- `README.md` e `PASSAGEM.md` atualizados.
- Um roteiro curto de teste para o Enguiner, passo a passo.
- A lista do que ficou pendente e dos atalhos que precisaram mudar.

# Gera o Deck.apk sem Gradle: só com as ferramentas oficiais do Android e o Java.
# Uso: powershell -ExecutionPolicy Bypass -File src/Deck.Android/montar.ps1
param(
  [string]$Ferramentas = "$env:USERPROFILE\Android",
  [string]$Trabalho = (Join-Path $env:TEMP 'deck-android')
)
$ErrorActionPreference = 'Stop'
$projeto = $PSScriptRoot
$raiz = Split-Path (Split-Path $projeto)
$web = Join-Path $raiz 'src\Deck.Servidor\web'
$destino = Join-Path $raiz 'src\Deck.Servidor\aplicativo\Deck.apk'
$versao = ([xml](Get-Content -Raw "$raiz\Directory.Build.props")).SelectSingleNode('//Version').InnerText
$numeros = [version]$versao
$codigo = $numeros.Major * 10000 + $numeros.Minor * 100 + $numeros.Build

function Find-Tool([string]$Nome) {
  $achado = Get-ChildItem $Ferramentas -Recurse -Filter $Nome -File | Select-Object -First 1
  if (-not $achado) { throw "Não achei $Nome em $Ferramentas. Veja no README como baixar as ferramentas do Android." }
  $achado.FullName
}
function Invoke-Tool([string]$Programa, [string[]]$Opcoes) {
  & $Programa @Opcoes
  if ($LASTEXITCODE -ne 0) { throw "$(Split-Path $Programa -Leaf) falhou ($LASTEXITCODE)" }
}

$javac = Find-Tool 'javac.exe'; $java = Join-Path (Split-Path $javac) 'java.exe'
$aapt = Find-Tool 'aapt2.exe'; $android = Find-Tool 'android.jar'
$libs = Join-Path (Split-Path $aapt) 'lib'

if (Test-Path $Trabalho) { Remove-Item -Recurse -Force $Trabalho }
New-Item -ItemType Directory -Force "$Trabalho\testes", "$Trabalho\classes", "$Trabalho\dex", "$Trabalho\assets\comum\fontes", "$Trabalho\assets\comum\texturas", (Split-Path $destino) | Out-Null

# Testes
$fontes = "$projeto\java\app\deck\celular"
Invoke-Tool $javac @('-encoding', 'UTF-8', '-d', "$Trabalho\testes", "$fontes\Endereco.java", "$fontes\Versao.java", "$fontes\Prova.java",
  "$projeto\testes\app\deck\celular\EnderecoTestes.java", "$projeto\testes\app\deck\celular\VersaoTestes.java", "$projeto\testes\app\deck\celular\ProvaTestes.java")
Invoke-Tool $java @('-cp', "$Trabalho\testes", 'app.deck.celular.EnderecoTestes')
Invoke-Tool $java @('-cp', "$Trabalho\testes", 'app.deck.celular.VersaoTestes')
Invoke-Tool $java @('-cp', "$Trabalho\testes", 'app.deck.celular.ProvaTestes')

# Telas: as mesmas cores, letras e medidas do deck
Copy-Item "$projeto\assets\procurar.html" "$Trabalho\assets"
Copy-Item "$web\celular\celular.css" "$Trabalho\assets\comum"
$base = [IO.File]::ReadAllText("$web\comum\base.css").Replace('/comum/texturas/', 'texturas/') # No aplicativo não há servidor: o caminho parte da pasta.
[IO.File]::WriteAllText("$Trabalho\assets\comum\base.css", $base)
Copy-Item "$web\comum\texturas\*" "$Trabalho\assets\comum\texturas"
Copy-Item "$web\comum\fontes\*" "$Trabalho\assets\comum\fontes"
$cores = Get-Content -Raw -Encoding UTF8 "$raiz\dados\cores-estilo-novo.json" | ConvertFrom-Json
$lista = $cores.PSObject.Properties | Where-Object Name -ne '_leia' | ForEach-Object { "--$($_.Name.Replace('_', '-')):$($_.Value);" }
[IO.File]::WriteAllText("$Trabalho\assets\comum\cores.css", ":root{color-scheme:dark;$($lista -join '')}")

# Aplicativo
Invoke-Tool $aapt @('compile', '--dir', "$projeto\res", '-o', "$Trabalho\res.zip")
Invoke-Tool $aapt @('link', '-o', "$Trabalho\base.apk", '-I', $android, '--manifest', "$projeto\AndroidManifest.xml",
  '--min-sdk-version', '26', '--target-sdk-version', '35', '--version-code', "$codigo", '--version-name', $versao, "$Trabalho\res.zip")
$classes = @('-encoding', 'UTF-8', '-source', '17', '-target', '17', '-Xlint:-options', '-classpath', $android, '-d', "$Trabalho\classes")
Invoke-Tool $javac ($classes + (Get-ChildItem $fontes -Filter *.java).FullName)
$compiladas = (Get-ChildItem "$Trabalho\classes" -Recurse -Filter *.class).FullName
Invoke-Tool $java (@('-cp', "$libs\d8.jar", 'com.android.tools.r8.D8', '--release', '--min-api', '26', '--lib', $android, '--output', "$Trabalho\dex") + $compiladas)
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$pacote = [IO.Compression.ZipFile]::Open("$Trabalho\base.apk", 'Update')
[void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($pacote, "$Trabalho\dex\classes.dex", 'classes.dex')
# O aapt2 no Windows grava pastas com barra invertida, que o Android não acha. Por isso as telas entram por aqui.
foreach ($arquivo in Get-ChildItem "$Trabalho\assets" -Recurse -File) {
  $nome = 'assets' + $arquivo.FullName.Substring("$Trabalho\assets".Length).Replace('\', '/')
  [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($pacote, $arquivo.FullName, $nome)
}
if ($pacote.Entries | Where-Object { $_.FullName.Contains('\') }) { throw 'O pacote tem caminhos do Windows.' }
$pacote.Dispose()
Invoke-Tool (Join-Path (Split-Path $aapt) 'zipalign.exe') @('-f', '4', "$Trabalho\base.apk", "$Trabalho\alinhado.apk")

# Assinatura. Sem a mesma chave, o Android recusa atualizar o aplicativo já instalado: guarde uma cópia da pasta "chave".
$pasta = Join-Path $projeto 'chave'; $chave = "$pasta\deck.p12"; $senha = "$pasta\senha.txt"
if (-not (Test-Path $chave)) {
  New-Item -ItemType Directory -Force $pasta | Out-Null
  $bytes = New-Object byte[] 24; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
  [IO.File]::WriteAllText($senha, [BitConverter]::ToString($bytes).Replace('-', ''))
  Invoke-Tool (Join-Path (Split-Path $javac) 'keytool.exe') @('-genkeypair', '-keystore', $chave, '-storetype', 'PKCS12', '-storepass:file', $senha,
    '-alias', 'deck', '-keyalg', 'RSA', '-keysize', '3072', '-validity', '10950', '-dname', 'CN=Deck')
}
$assinador = "$libs\apksigner.jar"
Invoke-Tool $java @('-jar', $assinador, 'sign', '--ks', $chave, '--ks-pass', "file:$senha", '--out', $destino, "$Trabalho\alinhado.apk")
Invoke-Tool $java @('-jar', $assinador, 'verify', '--min-sdk-version', '26', $destino)
Remove-Item "$destino.idsig" -ErrorAction SilentlyContinue
# O Deck do computador informa este número, e o aplicativo instalado compara com o dele.
[IO.File]::WriteAllText((Join-Path (Split-Path $destino) 'versao.txt'), "$codigo")
'Deck.apk {0} pronto: {1:N1} MB' -f $versao, ((Get-Item $destino).Length / 1MB)

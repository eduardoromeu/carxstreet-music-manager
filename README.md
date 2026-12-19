# CarX Street Music Manager

Gerenciador de músicas customizadas do CarX Street para PC. Os arquivos de áudio ficam numa biblioteca e o app cria ou remove links simbólicos absolutos nas pastas `CustomMusic`.

## Requisitos

- Windows 10 (1809 ou posterior) ou 11, x64.
- Modo de Desenvolvedor para criar links simbólicos sem administrador e implantar pelo Visual Studio. O MSIX não concede permissões extras sobre as pastas do jogo.
- Para compilar: .NET SDK 10 ou superior e Visual Studio 2026 com a carga **WinUI application development** e as ferramentas de empacotamento MSIX.

## Pastas do jogo

O CarX Street lê `.mp3` e `.wav` em:

- `CustomMusic/race_music`
- `CustomMusic/radio_streetbeat`
- `CustomMusic/radio_styling`
- `CustomMusic/radio_tuning`
- `CustomMusic/radio_showroom`

O HUD usa os metadados do arquivo de origem: título, artista e capa.

## Executar no Visual Studio

Abra ou recarregue `CarXStreetMusicManager.slnx`, selecione **Debug | x64** e pressione **F5**. Se o VS tiver memorizado a escolha anterior, selecione o perfil ao lado do botão de iniciar:

- **CarXStreetMusicManager (MSIX)** (padrão): implanta e inicia o app com identidade de pacote.
- **CarXStreetMusicManager (Unpackaged)**: abre o EXE diretamente. Requer o Windows App Runtime 2.7.2 x64 e, em Debug, o runtime do .NET 10.

## Gerar e instalar um MSIX local

Na raiz do repositório, execute no PowerShell:

```powershell
.\scripts\Enable-LocalSigning.ps1
dotnet build CarXStreetMusicManager.slnx -c Release -p:Platform=x64
```

O script cria ou reutiliza um certificado de desenvolvimento em `Cert:\CurrentUser\My` e grava a impressão digital em `src\CarXStreetMusicManager\Signing.props.user`, ignorado pelo Git. A chave privada não é exportada. O script não instala o pacote nem torna o certificado confiável. Execute-o uma vez por usuário e novamente quando o certificado expirar. Sem assinatura configurada, Release gera um pacote não assinado.

A compilação **Release | x64** também funciona pelo Visual Studio. Em `src\CarXStreetMusicManager\AppPackages\`, abra a pasta da versão terminada em `_x64_Test`:

1. Confira se a impressão digital do `.cer` corresponde à exibida pelo script. Somente para sua própria compilação, use **Instalar Certificado → Computador Local → Colocar todos os certificados no repositório a seguir → Pessoas Confiáveis** (`Trusted People`). Essa etapa exige administrador. Não use o repositório de autoridades raiz.
2. Abra o `.msix` e selecione **Instalar**. Se faltar o Windows App Runtime, instale a dependência de `Dependencies\x64` e tente novamente. O .NET já está incluído no pacote Release.

Para distribuir publicamente, use a Microsoft Store ou uma assinatura de distribuição compatível com o `Publisher` do manifesto. Aumente a versão em `Package.appxmanifest` antes de publicar uma atualização.

## Gerar a versão portátil

```powershell
dotnet publish src\CarXStreetMusicManager\CarXStreetMusicManager.csproj -c Release -r win-x64 --self-contained true -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true -o artifacts\portable
```

Abra `artifacts\portable\CarXStreetMusicManager.exe`. Copie a pasta inteira, pois ela inclui o .NET, o Windows App SDK e os recursos do aplicativo. Não é preciso instalar o MSIX nem confiar no certificado.

## Traduções

Reinicie o app após trocar o idioma nas configurações. Os textos ficam em:

- `src/CarXStreetMusicManager/Strings/en-US/Resources.resw`
- `src/CarXStreetMusicManager/Strings/pt-BR/Resources.resw`

Para adicionar outro idioma, crie `Strings/<código>/Resources.resw` com as mesmas chaves.

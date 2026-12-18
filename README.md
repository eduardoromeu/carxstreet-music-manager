# CarX Street Music Manager

Gerenciador de músicas customizadas do CarX Street para PC. Os arquivos de áudio ficam numa biblioteca e o app cria ou remove links simbólicos absolutos nas pastas `CustomMusic`.

## Requisitos

- Windows 10/11
- Modo de Desenvolvedor ativado, para criar links simbólicos sem administrador
- .NET SDK 10 ou superior
- Visual Studio 2026 com a carga **WinUI application development**

## Pastas do jogo

O CarX Street lê `.mp3` e `.wav` em:

- `CustomMusic/race_music`
- `CustomMusic/radio_streetbeat`
- `CustomMusic/radio_styling`
- `CustomMusic/radio_tuning`
- `CustomMusic/radio_showroom`

O HUD usa os metadados do arquivo de origem: título, artista e capa.

## Como abrir

```powershell
dotnet build CarXStreetMusicManager.slnx -c Debug
dotnet run --project src/CarXStreetMusicManager/CarXStreetMusicManager.csproj -c Debug
```

No Visual Studio, abra `CarXStreetMusicManager.slnx` e use o perfil unpackaged.

## Traduções

Os textos ficam em:

- `src/CarXStreetMusicManager/Strings/en-US/Resources.resw`
- `src/CarXStreetMusicManager/Strings/pt-BR/Resources.resw`

Para adicionar outro idioma, crie `Strings/<código>/Resources.resw` com as mesmas chaves.

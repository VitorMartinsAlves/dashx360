# DashX360 no Linux

O port usa .NET 8, Avalonia e SDL2. No KDE Plasma Wayland, a janela usa o
XWayland; o programa e os controles rodam como processos Linux nativos.
Wine e Proton não são dependências do DashX360. Jogos adicionados ao Steam
usam a configuração de execução do próprio Steam.

## CachyOS / Arch

No checkout, rode `cd DashX360.Linux/packaging` e depois `makepkg -si`.
O PKGBUILD local instala o executável `dashx360` e a entrada no menu do Plasma.
Em sessões Wayland, instale também `xorg-xwayland` se ainda não estiver presente.

O PKGBUILD é a primeira opção para CachyOS: o pacman resolve SDL2, FFmpeg,
.NET e bibliotecas gráficas, além de gerenciar os arquivos instalados.
Um AppImage seria útil fora do Arch, mas exigiria um build autocontido de .NET,
testes em outras distribuições e uma decisão sobre FUSE ou modo extraído.
Não há AppImage publicado.

## Editor de avatares

Abra **Social → Customize Avatar** ou **Edit Profile → Avatar**. No CachyOS e
no Arch, o editor usa `webkit2gtk-4.1` com WebGL 2. Ele abre em uma janela do
DashX360, sem depender do Chrome. A conexão com o [360sona](https://360sona.com/)
carrega o catálogo, as animações e os modelos, sem exigir conta ou chave.

Use **A** para selecionar e **B** para voltar. **X** troca as sugestões iniciais
ou abre as cores disponíveis; em **Take Gamerpic**, **X** troca a pose, **Y**
troca o fundo e **LB/RB** ajustam o enquadramento. No teclado, use as setas,
Enter, Esc, X, Y e Page Up/Down. **Save and Exit** grava o avatar no perfil
local e aplica a foto, se você tirou uma. O backup do dashboard leva o avatar
e a foto do perfil.

## Desenvolvimento

```sh
dotnet run --project DashX360.Linux -- --windowed --no-boot
```

O pacote usa elementos desenhados no próprio port e efeitos sonoros próprios.
As artes, os vídeos, o áudio e a biblioteca de demonstração do projeto Windows
não são incluídos. Para usar
arquivos locais que você tem autorização para usar, organize-os em `Assets/`
e defina `DASHX360_APP_DIR` para o diretório que contém essa pasta.
`-p:UseLocalDashboardAssets=true` também permite copiar os assets e a biblioteca
de demonstração para um build local.

Para comparar com o [projeto original](https://github.com/ZivvoZ/dashx360), a
partir da raiz do checkout:

```sh
DASHX360_APP_DIR="$PWD" dotnet run --project DashX360.Linux -- --no-boot
```

O arquivo `metropreview.png` mostra um tema personalizado. O wallpaper da
captura não está disponível como arte separada no repositório; o modo padrão
usa o gradiente de `themes/MetroTheme.xaml`.

Use direcional ou analógico esquerdo para navegar, **A** para selecionar,
**B** para voltar, **LB/RB** para alternar abas, **Y** para buscar
e **View + Menu** para abrir o guia. No teclado: setas, Enter, Esc,
Page Up/Down, Y, F1 (guia) e F11 (tela cheia).

Os dados e logs ficam em `${XDG_DATA_HOME:-$HOME/.local/share}/DashX360`.
Para testes isolados, use `--userdata /caminho/temporario`. As integrações
Xbox LIVE são locais/ilustrativas; o dashboard não autentica na rede Xbox.

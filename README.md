# Super Battle Golf: Local 8

Unofficial fan mod for **Super Battle Golf** (PC, Steam). It adds **local split screen for up to 8 players** on the same PC, with a join screen, map voting and bots.

*[Português abaixo](#português)*

> **You need an original Steam copy of Super Battle Golf.** This is not the game: it is a Windows installer (`.exe`) that adds the mod to the Steam game already on your PC.
>
> Free, and it must stay free. Not affiliated with or endorsed by the developers of Super Battle Golf.

> **Early version: this mod has had very little testing.** Expect bugs. Found one, or have an idea? [Open an issue](../../issues/new). Suggestions are very welcome, in English or Portuguese.

## Install

1. Install Super Battle Golf from Steam and close the game.
2. Download `SuperBattleGolf-Local8-Installer.exe` from **[Releases](../../releases/latest)** and run it.
3. Check the game folder and click **Install**.
4. Start the game and click **LOCAL GAME** in the main menu.

No game file is changed: the mod patches the code in memory when the game starts. To remove it, run the installer again and click **Uninstall**. It uses [BepInEx](https://github.com/BepInEx/BepInEx); if you already have BepInEx 5, your copy and your other mods are kept.

Windows may show a blue "unknown publisher" warning because the file is not signed: *More info > Run anyway*. The source code is in this repository.

## What's in it

- **Up to 8 players in split screen**, with controllers. One player can use keyboard and mouse.
- **Same rules for everyone.** Each player has their own camera, HUD, items, physics and score, like player 1.
- **Join screen:** press A to join, LB/RB to add bots.
- **Map voting:** vote for the area, then for the difficulty (easy, medium, hard or mixed). The maps are drawn at random. Choose 1, 3, 5 or 9 maps.
- **Bots** that follow the course, pick up item boxes, use items and finish the hole. They fill empty seats and don't take up a screen.
- **Match details:** player colours, race position and standings on screen.
- **English and Portuguese.** Portuguese if the game is in Portuguese, English for any other language.

## Controls on the join screen

| Action | Controller | Keyboard |
|---|---|---|
| Join | A | Enter |
| Leave | B | Esc |
| Fewer / more bots | LB / RB | - / + |
| Vote for maps or start in the driving range | Y | Tab |
| Play | START | F5 |

## Good to know

- **Local play only.** The mod refuses online rooms. Uninstall it before playing online.
- Achievements and credits only count for player 1.
- Splitting the screen is heavy. With 2 or more screens the mod lowers the render resolution, and with 3 or more it turns shadows off.
- Tested so far with 2 controllers and 6 bots, at around 26 to 31 FPS on the test PC. More people at once still needs testing, so reports are welcome.
- A game update can break the mod until it is updated.
- If something breaks, open an issue and attach `BepInEx/Local8.log` from the game folder.

## Contributing

The code is open and changes are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md).

---

# Português

Mod de fã, não oficial, para o **Super Battle Golf** (PC, Steam): **tela dividida para até 8 jogadores** no mesmo PC, com tela de entrada, votação de mapas e bots.

> **É preciso ter uma cópia original do Super Battle Golf na Steam.** Isto não é o jogo: é um executável do Windows (`.exe`) que instala o mod no jogo da Steam que já está no seu PC.

> **Versão inicial: este mod foi pouco testado.** Pode ter erros. Achou um problema ou tem uma ideia? [Abra uma sugestão aqui](../../issues/new). Pode escrever em português.

## Instalar

1. Instale o Super Battle Golf pela Steam e feche o jogo.
2. Baixe `SuperBattleGolf-Local8-Installer.exe` em **[Releases](../../releases/latest)** e abra.
3. Confira a pasta do jogo e clique em **Instalar**.
4. Abra o jogo e clique em **JOGO LOCAL** no menu.

Nenhum arquivo do jogo é alterado. Para tirar, abra o instalador de novo e clique em **Remover o mod**. Se o Windows avisar que o editor é desconhecido: *Mais informações > Executar assim mesmo*.

## O que tem

- **Até 8 jogadores em tela dividida**, com controles. Um deles pode usar teclado e mouse.
- **Mesmas regras para todos:** cada um com câmera, HUD, itens, física e pontuação como os do jogador 1.
- **Votação de mapas:** primeiro a área, depois a dificuldade. Os mapas são sorteados. Dá para jogar 1, 3, 5 ou 9.
- **Bots** que seguem o mapa, pegam caixas, usam itens e terminam o buraco, sem ocupar uma tela.

## Bom saber

- **Só para jogo local.** Remova o mod antes de jogar online.
- Conquistas e créditos contam só para o jogador 1.
- Testado até agora com 2 controles e 6 bots. Com mais pessoas ao mesmo tempo ainda falta testar.
- Se algo quebrar, abra uma issue e anexe `BepInEx/Local8.log`, da pasta do jogo. Pode escrever em português.

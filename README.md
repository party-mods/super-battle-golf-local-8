# Super Battle Golf: Local Split Screen 8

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
4. Start the game and click **Local game** in the main menu.

No game file is changed: the mod patches the code in memory when the game starts. To remove it, run the installer again and click **Uninstall**. It uses [BepInEx](https://github.com/BepInEx/BepInEx); if you already have BepInEx 5, your copy and your other mods are kept.

Windows may show a blue "unknown publisher" warning because the file is not signed: *More info > Run anyway*. The source code is in this repository.

## What's in it

- **Up to 8 players in split screen**, with controllers. One player can use keyboard and mouse.
- **Same rules for everyone.** Each player has their own camera, HUD, items, physics and score, like player 1.
- **Join screen:** press A to join, LB/RB to add bots, X to set the bot level (easy, medium or hard).
- **Pick your look:** each player chooses skin colour, hat, hair, clothes and shoes on the join screen, from every item in the game. This only applies to local matches: nothing is unlocked or saved in your account. The mod remembers the choice of each seat.
- **Map voting:** vote for the area, then for the difficulty (easy, medium, hard or mixed). The maps are drawn at random. Choose 1, 3, 5 or 9 maps.
- **Bots (beta, still being tested)** that fill empty seats without taking up a screen. They play like average people, not machines: each has its own style (regular, troublemaker, reckless or calm), misses power and direction, and sometimes hits a terrible shot. They pick a moment for each item (coffee for long runs, airhorn when someone is about to swing, magnet when they are being aimed at) and miss some shots too. They ease off when they get ahead of you. When they get stuck they may be moved to their ball, and lava maps are still hard for them.
- **Match details:** player colours, race position and standings on screen. Players who don't pick a look get different ones automatically.
- **Watch the others:** after finishing a hole, each screen follows the players still in the game. LB/RB changes who you watch.
- **Final standings and awards:** a podium, then prizes such as longest shot, most knockouts, punching bag and most balls lost.
- **Every language of the game.** The mod follows the language set in the game. The translations were made with the help of AI and not reviewed by native speakers, so corrections are welcome: [open an issue](../../issues/new) or see [the texts](source/languages/translations.txt).

## Controls on the join screen

| Action | Controller | Keyboard |
|---|---|---|
| Join | A | Enter |
| Leave | B | Esc |
| Fewer / more bots | LB / RB | - / + |
| Bot level | X | X |
| Choose your look: left/right picks the part, up/down changes it | D-pad or left stick | Arrows |
| Play | START | F5 |

## Good to know

- **Local play only.** The mod refuses online rooms. Uninstall it before playing online.
- Achievements and credits only count for player 1.
- Splitting the screen is heavy. With 2 or more screens the mod lowers the render resolution, and with 3 or more it also cuts shadows and distant detail.
- Real players tested so far: 2 controllers and 6 bots. 4 and 8 screens were only tested with automatic players, on a laptop: about 25 to 30 FPS with 4 screens and 13 to 19 FPS with 8, before the latest speed work. More people at once still needs testing, so reports are welcome.
- A game update can break the mod until it is updated.
- When it opens, the installer checks this page for a newer version and updates itself. It sends nothing about your PC.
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
4. Abra o jogo e clique em **Jogo local** no menu.

Nenhum arquivo do jogo é alterado. Para tirar, abra o instalador de novo e clique em **Remover o mod**. Se o Windows avisar que o editor é desconhecido: *Mais informações > Executar assim mesmo*.

## O que tem

- **Até 8 jogadores em tela dividida**, com controles. Um deles pode usar teclado e mouse.
- **Mesmas regras para todos:** cada um com câmera, HUD, itens, física e pontuação como os do jogador 1.
- **Votação de mapas:** primeiro a área, depois a dificuldade. Os mapas são sorteados. Dá para jogar 1, 3, 5 ou 9.
- **Bots (ainda em teste)** que completam as vagas sem ocupar uma tela. Jogam como gente comum: cada um tem um jeito (comum, briguento, afobado ou calmo), erra força e direção e às vezes faz uma tacada feia. Escolhem a hora de cada item (café em corrida longa, buzina quando alguém vai tacar, ímã quando estão na mira) e também erram tiros. Quando passam na sua frente, aliviam. Quando ficam presos, podem ser levados até a bola, e os mapas de lava ainda são difíceis para eles.
- **Escolha seu visual:** na tela de entrada, cada um escolhe a cor do personagem, chapéu, cabelo, roupa e sapato, entre todas as peças do jogo. Vale só na partida local: nada é liberado nem salvo na sua conta. O mod lembra a escolha.
- **Nível dos bots:** fácil, médio ou difícil, com o botão X.
- **Assista aos outros:** quem termina o buraco acompanha quem ainda joga, e troca com LB/RB.
- **Classificação e prêmios:** pódio no fim da partida e prêmios como tacada mais longa, quem mais derrubou e quem mais perdeu bola.
- **Todos os idiomas do jogo:** o mod segue o idioma do jogo. As traduções foram feitas com ajuda de IA, sem revisão de falantes nativos.

## Bom saber

- **Só para jogo local.** Remova o mod antes de jogar online.
- Conquistas e créditos contam só para o jogador 1.
- Com pessoas de verdade, testado até agora com 2 controles e 6 bots. 4 e 8 telas só foram testadas com jogadores automáticos, num notebook: cerca de 25 a 30 FPS com 4 telas e 13 a 19 com 8, antes das últimas melhorias de desempenho. Com mais pessoas ao mesmo tempo ainda falta testar.
- Se algo quebrar, abra uma issue e anexe `BepInEx/Local8.log`, da pasta do jogo. Pode escrever em português.

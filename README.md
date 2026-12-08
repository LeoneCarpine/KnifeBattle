# Knife Battle

Jogo de batalha **1 contra 1** em pixel art, feito no **Unity 6**. Facas caem do céu e ficam cravadas no chão da arena: quem pega primeiro tem a chance de acertar o adversário, mas a faca dura só **5 segundos** na mão. Cada jogador tem **3 corações**, e quem perde o último coração perde a partida.

Dá pra jogar **no mesmo teclado** (modo local) ou **cada um no seu PC** (modo online, com código de convite).

Projeto da disciplina de **Desenvolvimento de Games**, do curso de Engenharia de Software da **Universidade de Ribeirão Preto (UNAERP)**.

---

## Screenshots

| Menu inicial | Partida |
|---|---|
| ![Menu inicial](docs/screenshots/menu.png) | ![Partida](docs/screenshots/partida.png) |

| Sala online (código de convite) | Tela de vitória |
|---|---|
| ![Sala online](docs/screenshots/online.png) | ![Vitória](docs/screenshots/vitoria.png) |

---

## Como jogar

### Regras

- Uma faca cai num ponto aleatório da arena a cada 3 a 10 segundos. Uma sombra mostra onde ela vai cair, e ficam no máximo 3 no chão.
- Para **pegar** a faca, é só passar por cima dela. Cada jogador carrega uma faca por vez.
- A barrinha em cima da cabeça mostra quanto tempo a faca ainda dura. Ela vai de verde para amarelo e depois para vermelho.
- **Encoste** no adversário com a faca: ele perde 1 coração e é empurrado para trás. Quem atacou perde a faca.
- Quem leva um golpe fica **piscando por 1,5 s** e não pode ser atingido de novo nesse tempo.
- Se os **dois estiverem com faca** e se encostarem, as facas quebram e os dois são empurrados.

### Controles

| Ação | Modo local | Modo online |
|---|---|---|
| Mover o Jogador 1 | `W` `A` `S` `D` | `WASD` ou setas (no PC de quem criou a sala) |
| Mover o Jogador 2 | Setas | `WASD` ou setas (no PC de quem entrou com o código) |
| Menu da partida | `Esc` ou botão de pausa (o jogo congela) | `Esc` ou botão de pausa (o jogo continua) |
| Menus | Mouse | Mouse e teclado (pra digitar o código) |

### Modo online

1. Um jogador vai em **JOGAR > ONLINE > CRIAR SALA** e o jogo mostra um código de 6 caracteres.
2. Ele manda o código pro amigo, que vai em **JOGAR > ONLINE**, digita o código e clica em **ENTRAR**.
3. A partida começa sozinha. Quem criou a sala é o **J1**, quem entrou é o **J2**, e aparece **"VOCÊ"** em cima do seu personagem.

---

## Rodar o projeto localmente

### Requisitos

- **Unity 6000.6.4f1**: instale pelo [Unity Hub](https://unity.com/download) (a versão precisa ser a mesma).
- **Git**.
- Windows (o perfil de build do projeto é o de Windows).

### 1. Clonar

```bash
git clone https://github.com/LeoneCarpine/KnifeBattle.git
cd KnifeBattle
git checkout online
```

> A branch **`online`** tem a versão completa (local + online). A **`main`** tem só o modo local.

### 2. Abrir no Unity

1. No Unity Hub, clique em **Add > Add project from disk** e escolha a pasta `KnifeBattle`.
2. Abra com a versão **6000.6.4f1**. Na primeira vez, o Unity baixa os pacotes e gera a pasta `Library`, então demora alguns minutos.
3. Abra a cena `Assets/Scenes/MenuInicial.unity` e clique em **Play**.

### 3. Modo online no editor

O online usa o **Relay** da Unity (Unity Gaming Services), então o projeto precisa estar ligado a um projeto na **Unity Cloud**:

- Em **Edit > Project Settings > Services**, confira se aparece um **Unity Project ID**.
- Quem não for membro da organização do projeto precisa ligar o projeto a um projeto da própria conta (**Create a new cloud project**).

Pra testar com dois jogadores no mesmo PC, use o **Multiplayer Play Mode** (**Window > Multiplayer**): ative o **Player 2**, dê Play, crie a sala numa janela e entre com o código na outra.

### 4. Gerar o executável

1. **File > Build Profiles**, perfil **Windows**.
2. Confira na **Scene List** se `MenuInicial` é a primeira cena e `Arena` está marcada.
3. Clique em **Build** e escolha uma pasta `Build` na raiz do projeto (ela é ignorada pelo Git).
4. Rode o `KnifeBattle.exe` gerado. Para jogar online com outra pessoa, os dois precisam da **mesma versão** do build.

---

## Estrutura do projeto

```
Assets/
├── Audio/        sons de interface (Kenney) e música do menu
├── Fonts/        fonte Press Start 2P e material do título
├── Prefabs/      Jogador.prefab (personagem) e FacaChao.prefab (faca que cai)
├── Scenes/       MenuInicial.unity e Arena.unity
├── Scripts/      código C# (tabela abaixo)
├── Settings/     URP, Input System e perfil de build
└── Sprites/      personagens (CraftPix), cenário e interface em pixel art
```

| Grupo | Scripts | Responsabilidade |
|---|---|---|
| Jogador | `MovimentoJogador`, `AnimacaoPersonagem`, `ArmaJogador`, `VidaJogador`, `CombateJogador`, `BarraTempoFaca` | Movimento e empurrão, animação por direção, faca e seu tempo, corações e invencibilidade, detecção do golpe |
| Partida | `GerenciadorPartida`, `GeradorFacas`, `QuedaFaca`, `FacaColetavel`, `AreaArenaUI` | Regras do golpe e do choque, sons, pausa, vitória, queda das facas, HUD preso na borda da arena |
| Menu | `MenuController`, `MenuOnline`, `BotaoAnimado`, `AnimacaoSpriteUI`, `FacaCaindoUI`, `GeradorFacasMenu` | Botões e painéis, sala online, animações do menu |
| Online | `ModoJogo`, `ConexaoOnline`, `JogadorRede` | Saber se é local/host/cliente, criar e entrar na sala, sincronizar cada jogador |

### Como o online funciona

Modelo **host e cliente** com [Netcode for GameObjects](https://docs.unity3d.com/Manual/com.unity.netcode.gameobjects.html):

- O **host** (quem cria a sala) roda as regras: onde as facas caem, quem pegou, quem acertou e quem venceu.
- Cada jogador é **dono do próprio personagem** e o move no seu PC, então o controle responde na hora. A posição vai pela rede com o `NetworkTransform`.
- A conexão passa pelo **Relay** da Unity, que gera o código de convite. Ninguém precisa abrir portas no roteador.

---

## Tecnologias

| Ferramenta / pacote | Versão |
|---|---|
| Unity (URP 2D) | 6000.6.4f1 |
| C# | — |
| Input System | 1.20.0 |
| Universal Render Pipeline | 17.6.0 |
| Unity UI / TextMeshPro | 2.6.0 |
| Netcode for GameObjects | 2.14.0 |
| Multiplayer Services (Relay) | 2.3.3 |
| Multiplayer Play Mode | 3.0.0 |

---

## Créditos

**Equipe**
- Felipe Arosti Felisbino
- Leone Carpine da Silva

**Orientação:** Prof. Dr. Thiago Nicola Cajuela Garcia

**Recursos de terceiros**
- Personagens: pacote *Swordsman* da [CraftPix](https://craftpix.net)
- Sons de interface: *Interface Sounds* da [Kenney](https://www.kenney.nl) (licença CC0)
- Música do menu: *The Mountain - Retro Game*, do [Pixabay](https://pixabay.com)
- Fonte: *Press Start 2P*

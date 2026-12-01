# 🏎️ Mini Circuito

Jogo de corrida em 3D desenvolvido na **Unity 6.6**, com pista inspirada no **Autódromo de Interlagos**. Dê 3 voltas passando por todos os checkpoints, desvie dos obstáculos e tente bater o seu recorde — sozinho ou contra um amigo em **tela dividida**.

▶️ **Jogue no navegador:** https://dalpino.itch.io/mini-circuito

---

## ✨ Funcionalidades

- **Modo solo** e **multijogador local (2 jogadores)** com tela dividida no mesmo PC
- Corrida de **3 voltas** com **11 checkpoints** e linha de chegada
- Largada com **semáforo de 5 luzes** no estilo da Fórmula 1
- **Interface inspirada em transmissões de F1**: torre de classificação, velocímetro animado e minimapa
- **Obstáculos explosivos**: colidir com os barris destrói o carro (com efeitos de fogo, fumaça, faíscas e destroços)
- **Respawn automático** após explosão no modo 2 jogadores
- Registro de **melhor volta e melhor tempo** salvos localmente
- Menu de pausa com **Continuar, Reiniciar e Menu inicial**
- Cenário, pista, texturas e carros **gerados proceduralmente** dentro do próprio projeto

---

## 🎮 Controles

| Ação | Jogador 1 | Jogador 2 |
|---|---|---|
| Acelerar | `W` | `↑` |
| Ré / frear | `S` | `↓` |
| Virar | `A` / `D` | `←` / `→` |
| Freio de mão | `Espaço` | `Ctrl direito` / `Shift direito` / `Num 0` |
| Reposicionar carro | `R` | `Backspace` / `Num .` |
| Pausar | `Esc` | `Esc` |

> No modo solo, o jogador 1 também pode usar as setas.
> No menu inicial, as teclas `1` e `2` escolhem o número de jogadores.

---

## 🛠️ Tecnologias

- **Unity 6.6** (6000.6.0f1)
- **C#**
- **Universal Render Pipeline (URP)**
- **Input System**
- **uGUI + TextMeshPro** (fonte Titillium Web, licença OFL)
- Publicação em **WebGL** no **itch.io**

---

## 🚀 Como abrir o projeto

1. Instale o **Unity Hub** e a versão **Unity 6.6 (6000.6.0f1)** com o módulo *Web Build Support* (opcional, só para gerar a versão web).
2. Clone o repositório:
   ```bash
   git clone https://github.com/SEU-USUARIO/mini-circuito.git
   ```
   ou use *File › Clone repository* no GitHub Desktop.
3. No Unity Hub, clique em **Add › Add project from disk** e selecione a pasta clonada.
4. Na primeira abertura o Unity recria a pasta `Library` — isso pode levar alguns minutos.
5. Abra a cena **`Assets/Scenes/MenuInicial`** e aperte **Play**.

---

## 📁 Estrutura principal

```
Assets/
├── Scenes/            # MenuInicial e MiniCircuito
├── Scripts/           # Lógica do jogo (carro, corrida, checkpoints, explosões, menus)
│   └── UI/            # Interface estilo F1 (HUD, minimapa, velocímetro, telas)
├── Editor/            # Ferramentas de montagem da cena e geração visual
│   └── Visual/        # Geradores procedurais de pista, cenário, carros e obstáculos
├── Generated/Visual/  # Texturas, malhas e materiais gerados
└── Fonts/             # Titillium Web
```

### Scripts principais

| Script | Função |
|---|---|
| `SimpleCarGame.cs` | Física do carro (suspensão por raycast), controles e câmera |
| `RaceManager.cs` | Regras da corrida, voltas, posições, respawn e tela dividida |
| `CheckpointTrigger.cs` | Detecção da passagem pelos checkpoints |
| `CarExplosion.cs` / `ExplosionFX.cs` | Colisão com obstáculos e efeitos de explosão |
| `CarVisuals.cs` | Rodas, marcas de pneu, fumaça e luz de freio |
| `GameSession.cs` | Guarda a escolha de 1 ou 2 jogadores entre as cenas |
| `MainMenuController.cs` / `RaceMenu.cs` | Menu inicial e menu de pausa |
| `UI/RaceUI.cs` / `UI/PlayerHUD.cs` | HUD de cada jogador e telas de resultado |

> As ferramentas de geração visual ficam no menu **Mini Circuito › Visual** dentro do editor.

---

## 👥 Autores

- **Matheus da Silva Correa** — RA 840088
- **Vitor Mussi Dalpino** — RA 839827

Projeto desenvolvido para a disciplina **Desenvolvimento de Games** — UNAERP
Turma 20262_AK522A · Prof. Thiago Nicola Cajuela Garcia · 2026

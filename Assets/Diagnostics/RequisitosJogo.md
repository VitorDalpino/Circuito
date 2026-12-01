# Requisitos da atividade

## Fluxo do jogo

**MenuInicial → Jogar / Start → MiniCircuito → contagem → corrida → resultado**.

A build inicia em MenuInicial (índice 0). MiniCircuito é a cena de jogo (índice 1).
SampleScene fica fora da build. A troca usa SceneManager.LoadSceneAsync no botão Jogar.
Ao abrir MiniCircuito, RaceMenu inicia a contagem automaticamente, sem repetir o menu inicial.
Na explosão, Menu Inicial carrega MenuInicial; Tentar novamente começa outra corrida.

| Requisito | Evidência no projeto | Pontos previstos |
|---|---|---:|
| Regras | GO libera o controle; checkpoints em ordem; ré não ganha volta; barreiras limitam a pista | 1 |
| Objetivos | Completar o número de voltas configurado, vencer e melhorar os recordes | 1 |
| Desafios e conflitos | Curvas, elevação, barreiras, obstáculos e barris que explodem | 1 |
| UI inicial com Start | Canvas TMP em MenuInicial com Jogar / Start, Como jogar e Sair | 0,5 |
| Passagem de cena | Jogar sai de MenuInicial e carrega MiniCircuito | 0,5 |
| Mecânica básica | Aceleração, direção, freio, recuperação, voltas, cronômetros, vitória e reinício | 1 |

Total previsto: 5 pontos. A avaliação final depende dos critérios do professor.

## Testar / apresentar

1. Abra `Assets/Scenes/MenuInicial.unity` e clique Play.
2. Mostre as regras, o objetivo e os desafios escritos no menu.
3. Clique Como jogar; confira os controles; use Voltar ou Esc.
4. Clique Jogar / Start ou pressione Enter.
5. Mostre a troca de cena na Hierarchy: MenuInicial sai, MiniCircuito entra.
6. Espere 3, 2, 1, GO! e pilote usando WASD/setas. Espaço freia, R recupera, Esc pausa.
7. Complete as voltas para mostrar Vitória, tempos e recordes.
8. Uma colisão com barril mostra a explosão; Menu Inicial retorna à primeira cena.

## Configuração

Em MenuInicial / Main Menu / MainMenuController, Game Scene deve ser `MiniCircuito`.
Arraste os botões e painéis do Menu Canvas para os campos correspondentes do controlador.
Em MiniCircuito / Race Menu, Start Race On Scene Load deve estar ligado e Initial Scene
deve ser `MenuInicial`. Número de voltas e contagem continuam no objeto Race Manager.

Em Build Profiles / Scene List, ordem: MenuInicial habilitada, MiniCircuito habilitada.
O comando Tools / Mini Circuito / Create Initial Menu Scene monta tudo automaticamente.
Esse comando recria a cena MenuInicial; use antes de personalizar seu layout.

Arquivos criados: Scripts/MainMenuController.cs, Editor/MainMenuSceneSetup.cs,
Scenes/MenuInicial.unity e este guia.
Alterados: Scripts/RaceMenu.cs, Scenes/MiniCircuito.unity e EditorBuildSettings.asset.

Validação: botões Como jogar e Voltar, botão Start carregando a cena de jogo,
início automático da corrida, retorno ao MenuInicial e 28 testes de regressão da
corrida passaram. Layout do menu e instruções conferidos visualmente; Console sem erros.

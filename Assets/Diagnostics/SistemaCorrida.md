# Sistema de corrida
## Cena pronta

Abra `Assets/Scenes/MiniCircuito.unity`, clique Play e depois Jogar (ou Enter).
O padrão é 3 voltas, com contagem 3, 2, 1, GO!. O carro fica imóvel até GO!.
No objeto **Race Manager**, ajuste **Total Laps** e **Countdown Seconds**.
O tempo exclui a contagem regressiva e a pausa. R recupera o carro depois do último
checkpoint aceito, mantendo o cronômetro e a sequência. Esc pausa e continua.
Os barris continuam explodindo; Tentar novamente começa uma nova corrida.

## Montagem automática

Com a cena aberta e fora do Play, use **Tools > Mini Circuito > Configure Race System**.
É necessário importar **Window > TextMeshPro > Import TMP Essential Resources** uma vez.
O comando configura referências, triggers, Canvas, EventSystem e a cena nas Build Settings.
Ao executar novamente, recria somente o Race Canvas e reaproveita o Race Manager.
O rebuild da pista reconecta os triggers ao gerente automaticamente.

## Montagem manual / o que arrastar

1. Crie **Race Manager** com `RaceManager`. Arraste o **Carro** (SimpleCarGame)
   para **Car**, **Race Menu** para **Menu** e a pista (InterlagosTrack) para **Track**.
2. Em **Carro > SimpleCarGame > Race Integration > Race Manager**, arraste Race Manager.
   Em **Race Menu > Race Manager**, arraste o mesmo objeto.
3. Em cada checkpoint, adicione BoxCollider com **Is Trigger** ligado e
   `CheckpointTrigger`. Use Layer **Default**, Size **(14, 6, 4)**, Center **(0, 1.5, 0)**.
   O eixo azul +Z deve apontar no sentido da corrida. Arraste Race Manager para **Race**;
   os índices começam em 0 e seguem a ordem da pista. No Finish, use o índice após o último.
4. Em RaceManager, arraste os checkpoints, em ordem, para **Checkpoints**;
   arraste **Finish** separadamente para **Finish Line**. Não inclua Finish no array.
   Para esta pista, são 11 checkpoints mais Finish. Alternativa: menu de contexto
   **Bind checkpoints from track** copia a sequência já existente no carro.
5. Crie Canvas **Screen Space - Overlay**, CanvasScaler **Scale With Screen Size**,
   resolução de referência **1280 x 720**, Match **0.5**, e GraphicRaycaster.
   Adicione `RaceHUD` ao Canvas e arraste Race Manager para **Race**.
6. Em RaceHUD, associe os objetos abaixo (todos os textos são TextMeshProUGUI):

| Campo | Objeto criado automaticamente |
|---|---|
| Hud Panel | Race Canvas / HUD |
| Lap Text | HUD / Lap |
| Timer Text | HUD / Timers |
| History Text | HUD / Lap history |
| Speed Text | HUD / Speed |
| Countdown Text | Race Canvas / Countdown |
| Invalid Text | Race Canvas / Invalid lap |
| Result Panel | Race Canvas / Result |
| Result Summary | Result / Result card / Victory |
| Lap List Text | Result card / Lap times scroll / Viewport / Lap times |
| Records Text | Result card / Records |
| Restart Button | Result card / Restart |
| Exit Button | Result card / Exit |

7. EventSystem deve usar **InputSystemUIInputModule**, pois o projeto usa o novo Input System.
   O RaceHUD registra os botões automaticamente; não é necessário adicionar OnClick no Inspector.
8. Inclua MiniCircuito em **File > Build Profiles > Scene List** (Build Settings).
   Reiniciar recarrega essa cena e começa outra contagem, restaurando carro e barris.
   Sair termina o Play no Editor e fecha o jogo na versão compilada.

## Checkpoints e recordes

O trigger só aceita o carro configurado, cruzando seu plano central no sentido +Z.
Passar por um checkpoint futuro fora de ordem não concede progresso: aparece um aviso
temporário do checkpoint pendente. Corrigir a sequência ou recuperar o carro com R
limpa esse aviso. Cruzar Finish com checkpoints faltando nunca conta uma volta, mas
preserva o progresso e o tempo para permitir corrigir a rota após uma manobra.
Uma cruzada na largada antes do primeiro checkpoint não conta como volta.
Os tempos incluem as manobras e recuperações; apenas voltas com todos os checkpoints contam.
O trigger ignora avisos de checkpoints futuros com o carro capotado e passagens suspensas acima da pista, bloqueadas
ou explodido. Avisos e o HUD somem imediatamente na explosão e não reaparecem no retry.

Última recebe o tempo da última volta válida, e Melhor no HUD exibe o recorde de volta
persistente. Antes de concluir a primeira volta, Última permanece vazia. A melhor volta
é salva imediatamente ao completar uma volta válida, inclusive se explodir mais tarde.
Os checkpoints cobrem o asfalto e as áreas de escape (22 m de largura neste circuito).

PlayerPrefs guarda melhor volta em `Race.Interlagos-v1.BestLap` e melhor corrida em
`Race.Interlagos-v1.N.BestRace`, onde N é a quantidade de voltas. Altere **Record Id**
se modificar bastante o traçado, para não comparar tempos de pistas diferentes.
"Novo recorde!" aparece apenas quando o tempo supera o anterior (igualdade não conta).

## Teste no Editor

1. Jogar: segure W na contagem. O carro deve permanecer imóvel e os tempos em zero.
2. Após GO!, dirija por todos os checkpoints e Finish. O HUD passa de Volta 1/3 para 2/3.
3. Cruze Finish de ré: o contador não aumenta. Pule um checkpoint: aparece Checkpoint pendente.
   Corrija a sequência: o aviso deve desaparecer e a volta ainda pode ser completada.
4. Aperte R: volta ao último checkpoint aceito, sem zerar tempos ou avançar checkpoints.
5. Aperte Esc: o cronômetro para; continuar retoma o mesmo tempo.
6. Complete 3 voltas válidas: Vitória, tempos individuais, melhores tempos e carro imóvel.
7. Espere na tela de resultado: o total permanece igual. Reiniciar deve recarregar a cena
   e mostrar nova contagem, com recordes preservados e barris restaurados.
8. Faça uma corrida mais lenta: os recordes anteriores permanecem, sem Novo recorde.
9. Para teste rápido, ajuste Total Laps para 1, depois retorne a 3.

## Arquivos

Criados: RaceManager.cs, CheckpointTrigger.cs, RaceHUD.cs, Editor/RaceSceneSetup.cs,
Editor/RaceSystemVerification.cs,
este guia e recursos essenciais do TextMeshPro.
Alterados: SimpleCarGame.cs (delegação da corrida e recuperação), RaceMenu.cs
(largada/pausa/explosão/resultado), InterlagosTrack.cs (reconexão após rebuild),
MiniCircuito.unity e EditorBuildSettings.asset.

## Validação realizada

35 verificações automáticas passaram em Play, incluindo cruzadas reais dos triggers
via Physics.Simulate, ré rejeitada, ordem dos 11 checkpoints, avisos recuperáveis,
reset preservando tempo e progresso, pausa, 3 voltas válidas, carro bloqueado na vitória,
cronômetro congelado, recordes novos e corrida mais lenta sem sobrescrever recordes.
Os tempos dos testes foram controlados para validar a lógica; os recordes de teste
usaram chaves temporárias isoladas, removidas ao final.

Também foram verificados a contagem em tempo real, o Canvas e o resultado visual,
os eventos dos botões Reiniciar e Sair, recarga da cena com carro na largada,
contador zerado, explosão parando o relógio e nova tentativa restaurando carro e barris.
Nenhum erro apareceu no Console. Velocidade máxima preservada em aproximadamente 110 km/h.

Regressões corrigidas: aviso não fica preso após corrigir a sequência; manobras sobre
Finish preservam checkpoints e tempo; capotamento não gera alerta por passagem espúria;
R limpa avisos antigos; explosão bloqueia eventos pendentes e oculta o HUD imediatamente;
retry restaura carro e barris e inicia a contagem sem avisos herdados.

Última/melhor volta: HUD atualizado no evento LapCompleted, tempos do SimpleCarGame
delegados ao RaceManager e recorde persistido após cada volta válida. Também foi
validada uma volta contínua com as forças reais do carro via RaceRouteVerification,
passando pelos 11 checkpoints e Finish sem teletransportes entre eles: 61,116 segundos
simulados, última/melhor registradas. Barris foram desligados apenas nesse teste e
restaurados ao final; tempos e recordes de teste usam chaves temporárias isoladas.

# Mini Circuito inspirado em Interlagos

Abra Assets/Scenes/MiniCircuito.unity. Clique Play: o menu inicial aparece com Jogar e Como jogar. Clique Jogar ou pressione Enter e dê foco à aba Game.

- W / seta para cima: acelerar.
- S / seta para baixo: frear até parar, depois dar ré.
- A / D ou setas laterais: direção.
- Espaço: freio.
- R: reposicionar na largada e reiniciar o tempo da volta atual; voltas completadas e melhor tempo continuam na sessão.
- Esc: pausar / continuar. A pausa interrompe física e cronômetro; Como jogar também está disponível durante a pausa.
- Colidir com qualquer barril explode o carro e interrompe a volta. Depois do efeito, clique Tentar novamente, pressione R ou Enter. O carro e os barris são restaurados. Barreiras comuns continuam causando apenas colisão.

## Ajustar o carro

Selecione Mini Circuito > Carro > Simple Car Game.

Engine: acceleration = 20 m/s², maxSpeed = 36 m/s (aprox. 130 km/h), coastDeceleration = 0,65, brakeDeceleration = 28. O limitador usa força, portanto pequenas variações perto da velocidade máxima são esperadas.

Steering and grip: lowSpeedSteerAngle = 32°, highSpeedSteerAngle = 9°, lateralGrip = 8, maximumGripAcceleration = 24. A direção perde ângulo em alta velocidade. Freie para as curvas fechadas.

Suspensão por raios: rideHeight = 0,63 m, suspensionTravel = 0,45, suspensionSpring = 180, suspensionDamper = 22. Estas unidades são acelerações/multiplicadores do controlador arcade, não os parâmetros de WheelCollider. Não há WheelCollider.

O Rigidbody usa massa 900 kg, centro de massa (0; -0,25; 0), Interpolate e ContinuousDynamic. X/Z ficam livres para acompanhar rampas; o controlador estabiliza a inclinação. A física roda em FixedUpdate; Update lê input e atualiza texto a 10 Hz. Não muda linearVelocity durante condução normal; somente no reset.

Camera: SmoothDamp na posição e Slerp na rotação, ambos em LateUpdate. Frame pacing: VSync ativado por padrão; alvo 120 FPS quando VSync está desativado; passo físico 1/60 s. As configurações globais anteriores são restauradas ao sair do Play.

## Ajustar a pista

Selecione Mini Circuito > Interlagos inspirado - Waypoints.

Edite Waypoints no Inspector ou arraste as alças na Scene. São pontos de controle de uma B-spline cúbica fechada: a pista aproxima os pontos para suavizar as curvas. Cada waypoint contém section, position, kerbs e runoff. A ordem da lista é a ordem de condução anti-horária.

Clique Rebuild track para gerar novamente malhas, zebras, escapes, barreiras e checkpoints. O botão também salva a cena. Normalize length to 861.8 m (1:5) é opcional; use antes de Rebuild para manter a escala de referência. A largura de 12 m é intencionalmente preservada para jogabilidade; a escala reduz o comprimento.

Checkpoint Waypoints lista os índices intermediários em ordem crescente. A linha de chegada (índice 0) é adicionada automaticamente por último. Há 11 checkpoints intermediários mais chegada. A volta conta apenas ao cruzar os portões no sentido correto e na ordem correta, dentro da largura da pista.

O circuito possui reta dos boxes, S esquerda/direita em descida, Curva do Sol, reta oposta longa, Lago, Ferradura, Laranjinha, Pinheirinho, Bico de Pato, Mergulho, Junção e subida final. É inspirado, não uma réplica topográfica. Comprimento 861,8 m; desnível aproximado 8,4 m; rampa máxima amostrada cerca de 12,6%.

Asfalto e escapes compartilham um MeshCollider estático contínuo com 1.088 triângulos. Não há caixas de asfalto nem degraus de collider nas zebras. As barreiras usam duas malhas estáticas contínuas; MeshColliders não pertencem ao Rigidbody do carro. O chassi usa material sem atrito; o grip vem do controlador.

Os obstáculos, boxes e paisagem são objetos independentes, preservados em Rebuild. Se mudar muito o traçado, reposicione esses objetos manualmente. A pista anterior fica no grupo Pista anterior (desativada); sua geometria original também foi preservada em MiniCircuitoAntesInterlagos.unity. O código original está em SimpleCarGame.before.txt.

## Verificação manual

1. Acelere na reta, solte W e observe desaceleração gradual; pressione Espaço para parar; use S para dar ré.
2. Compare curvas em baixa e alta velocidade; calibre grip e ângulos no Inspector.
3. Complete uma volta passando pelas seções em ordem. Tente cruzar a chegada antes dos checkpoints ou na contramão: não deve contar volta.
4. Passe pelas zebras e rampas; o carro deve acompanhar o terreno sem travar nas junções.
5. Acerte uma barreira e um obstáculo em velocidade moderada; a colisão deve impedir atravessá-los. R volta à largada.
6. Para desempenho, compare também uma build com o Profiler. Os contadores do Editor incluem ferramentas/integração e não representam só gameplay.

## Validação automática realizada

- Compilação e Console sem erros de gameplay.
- 544 amostras de superfície: nenhuma falta de collider, desvio vertical máximo menor que 0,000001 m nos pontos do eixo.
- Barreiras presentes à esquerda e direita em todas as amostras; nenhum triângulo invertido na superfície; sentido anti-horário confirmado.
- Volta física de teste em 76,43 s simulados com piloto automático e obstáculos temporariamente desativados: todos os checkpoints atravessados; desvio lateral máximo cerca de 2 m, inclinação máxima 7,37°. Obstáculos reativados ao fim.
- Testes de aceleração, coast, freio, ré e reset; passagem fora de ordem, na contramão e fora da largura rejeitadas; volta ordenada e melhor tempo registrados.
- Colisão frontal com barreira de obstáculo parou o carro a cerca de 2,28 m do centro do bloqueio, sem atravessar.
- Ensaio em piso reto: velocidade próxima de 130 km/h; 0 bytes gerenciados alocados em 400 chamadas de FixedUpdate do carro (delegate já preparado, sem incluir a chamada do simulador/Editor).
- Amostra agregada do Profiler no Editor: 1.952 bytes de GC no frame medido, não atribuídos exclusivamente ao carro; 19 colliders estáticos e 1 corpo dinâmico. Não é uma medição de FPS sustentado nem prova de ausência de gargalo de GPU.

## Arquivos

Refatorado: Assets/Scripts/SimpleCarGame.cs.
Novos: Assets/Scripts/InterlagosTrack.cs e Assets/Editor/InterlagosTrackEditor.cs.
Cena alterada: Assets/Scenes/MiniCircuito.unity.
Configurações alteradas: ProjectSettings/TagManager.asset e ProjectSettings/DynamicsManager.asset.
Assets novos: Assets/Tracks/InterlagosGenerated/*.asset, Assets/CarMaterials/Escape.mat, CarroSemAtrito.physicMaterial e BarreiraSuave.physicMaterial, além dos .meta gerados pelo Unity.
Documentação e preservação: Assets/Diagnostics/DiagnosticoAntes.md, ComoTestar.md, SimpleCarGame.before.txt e Assets/Scenes/MiniCircuitoAntesInterlagos.unity.

Referências: https://autodromodeinterlagos.prefeitura.sp.gov.br/circuito e https://www.formula1.com/en/latest/article/need-to-know-the-most-important-facts-stats-and-trivia-ahead-of-the-2024-sao.6cvBSiUgqOzCBqpQMsfAkK

## Extras: menu e barris explosivos

RaceMenu.cs controla menu inicial, instruções, pausa e tela após explosão. A corrida começa apenas ao clicar Jogar / Enter. Uma nova corrida pelo menu zera voltas e tempos da sessão; Tentar novamente preserva voltas concluídas e melhor tempo.

CarExplosion.cs detecta colisões com objetos que possuem ExplosiveBarrel.cs, oculta o carro, interrompe seus controles e cria fogo, fumaça, clarão e fragmentos cosméticos. Os fragmentos não bloqueiam a pista. O efeito dura até 5 segundos e é limpo no reinício. No Inspector do carro, Debris Count e Debris Impulse ajustam os fragmentos.

ExplosiveBarrel.cs foi aplicado aos 12 barris existentes; suas faixas visuais também são ocultadas e restauradas. Os materiais ExplosionFire.mat / ExplosionSmoke.mat e a textura ExplosionParticle.png ficam em Assets/CarMaterials.

SimpleCarGame.cs mantém o controle anterior e acrescenta um bloqueio de controles para menu/pausa/explosão. A cena MiniCircuito.unity contém as referências necessárias.

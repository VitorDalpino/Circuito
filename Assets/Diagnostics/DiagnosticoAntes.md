# Diagnóstico antes das alterações

Inspeção do código de gameplay em Assets, cena ativa, configurações de física, tempo, qualidade, camadas e manifest de pacotes. Os scripts de TutorialInfo são apenas documentação.

- SimpleCarGame.cs:53–58: velocidade horizontal substituída em cada FixedUpdate, apagando slip lateral e resposta de colisões. Principal causa provável da sensação grudada.
- SimpleCarGame.cs:30–32,59: direção/freio digitais sem suavização; intensidade da direção não diminui em alta velocidade.
- SimpleCarGame.cs:54–55: desaceleração ao soltar acelerador de 5 m/s² e frenagem duplicada.
- SimpleCarGame.cs:51: apenas um raio vertical sem máscara; falta suspensão, controle depende de grounded binário.
- MiniCircuito.unity:2645–2662: massa 900 kg, linearDamping 0, angularDamping 0,05, centro de massa automático y=0,15, Interpolate correto, X/Z congelados. Congelamento impede rampas, mas não explica sozinho a sensação na pista plana.
- MiniCircuito.unity:25172–25188 e demais Asfalto: 80 caixas de asfalto sobrepostas, dimensões 10 x 0,1 x 2,8. Topos coplanares, nenhum degrau de altura comprovado. Bordas independentes e fricção padrão são riscos de contato do chassi.
- SimpleCarGame.cs:65–66: posição suavizada em LateUpdate, orientação LookAt instantânea.
- SimpleCarGame.cs:88–89: concatenação e ToString em cada OnGUI; GC evitável, sem medição de impacto.
- QualitySettings.asset:86: VSync 0. Application.targetFrameRate=-1 em execução; pacing ilimitado, não comprovado como gargalo.
- TimeManager.asset:6: passo 0,02 s válido; 60 Hz com Interpolate favorece alinhamento com telas comuns.
- DynamicsManager.asset:20 e TagManager.asset:8: todas as camadas colidem e objetos estão em Default. Separar superfície/carro/barreiras/decoração.

297 colliders ativos, nenhum MeshCollider, nenhum WheelCollider. SuspensionDistance/spring/damper/friction de WheelCollider não se aplicam. Controle manual já roda em FixedUpdate; leitura de input em Update e câmera em LateUpdate estão corretos. Não foi diagnosticado gargalo de CPU/GPU/GC com Profiler, e 297 colliders por si só não prova problema.

Correção planejada: preservar classe/referências/controles; forças de propulsão e grip progressivo; input suavizado; ângulo de direção em função da velocidade; suspensão de quatro raios, centro de massa baixo e estabilização; câmera SmoothDamp e rotação suavizada; HUD com strings a 10 Hz; pacing configurável; superfície de pista única de baixa complexidade, colliders estáticos contínuos de barreira e material sem atrito de chassi.

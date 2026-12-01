using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD de um jogador no estilo transmissão de F1: torre de tempos, velocímetro, minimapa,
// luzes de largada e avisos. Criado por código pelo RaceUI (não precisa montar nada na cena).
public class PlayerHUD : MonoBehaviour
{
    const float Margin = 32;
    RaceUI ui;
    RaceManager race;
    RaceManager.Racer racer;
    Color color;
    CanvasGroup group;
    // Torre de tempos
    RectTransform posBox;
    TextMeshProUGUI posText, posCaption, nameText, lapText, raceValue, lapValue, lastValue, bestValue;
    Image bestMark;
    // Velocímetro
    Image gaugeFill, throttleBar, brakeBar;
    TextMeshProUGUI speedValue;
    float shownSpeed, gaugeMax = 150;
    // Minimapa
    RectTransform mapArea;
    readonly List<KeyValuePair<RaceManager.Racer, RectTransform>> dots = new List<KeyValuePair<RaceManager.Racer, RectTransform>>();
    // Largada
    CanvasGroup lightsGroup;
    readonly Image[] lamps = new Image[5], glows = new Image[5];
    TextMeshProUGUI goText;
    // Centro e avisos
    TextMeshProUGUI bigText, bannerText;
    CanvasGroup bannerGroup;
    RectTransform banner;
    Image bannerAccent;
    string flashMessage;
    Color flashColor;
    float flashUntil, posPulse;
    int seenLaps, seenMarker;

    public static PlayerHUD Create(RaceUI ui, RaceManager race, RaceManager.Racer racer)
    {
        var go = new GameObject("HUD J" + racer.PlayerNumber, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)) { layer = 5 };
        go.transform.SetParent(ui.transform, false);
        var canvas = go.GetComponent<Canvas>();
        var scaler = go.GetComponent<CanvasScaler>();
        bool split = race.IsMultiplayer;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, split ? 780 : 1080);
        scaler.matchWidthOrHeight = 1;
        var cam = racer.Car.followCamera ? racer.Car.followCamera.GetComponent<Camera>() : null;
        if (split && cam)
        {
            // Na tela dividida o HUD é desenhado só na metade da câmera deste jogador.
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = Mathf.Max(cam.nearClipPlane + .05f, .5f);
        }
        else canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var hud = go.AddComponent<PlayerHUD>();
        hud.Build(ui, race, racer);
        return hud;
    }

    void Build(RaceUI owner, RaceManager manager, RaceManager.Racer player)
    {
        ui = owner; race = manager; racer = player;
        color = UIKit.PlayerColor(racer.Index);
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0; group.interactable = group.blocksRaycasts = false;
        BuildTower();
        BuildGauge();
        BuildMinimap();
        BuildStartLights();
        BuildMessages();
        seenLaps = racer.CompletedLaps;
    }

    void BuildTower()
    {
        var tower = UIKit.Place(UIKit.Rect("Torre de tempos", transform), new Vector2(0, 1), new Vector2(0, 1), new Vector2(Margin, -Margin), new Vector2(440, 268));
        posBox = UIKit.Place(UIKit.Rect("Posição", tower), new Vector2(0, 1), new Vector2(.5f, .5f), new Vector2(42, -42), new Vector2(84, 84));
        UIKit.Stretch(UIKit.Box("Fundo", posBox, Color.white).rectTransform);
        posCaption = UIKit.Label("Legenda", posBox, "POS", ui.Bold, 15, new Color(.35f, .35f, .42f), TextAlignmentOptions.Center);
        UIKit.Place(posCaption.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -3), new Vector2(84, 20));
        posText = UIKit.Label("Número", posBox, "1", ui.Black, 54, UIKit.InkSolid, TextAlignmentOptions.Center);
        UIKit.Stretch(posText.rectTransform, 0, 0, 14, 0);

        var header = UIKit.Box("Cabeçalho", tower, UIKit.InkSolid);
        UIKit.Place(header.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(84, 0), new Vector2(356, 84));
        UIKit.Place(UIKit.Box("Cor do jogador", header.transform, color).rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(8, 84));
        nameText = UIKit.Label("Nome", header.transform, "JOGADOR " + racer.PlayerNumber, ui.Black, 30, Color.white);
        UIKit.Place(nameText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -6), new Vector2(320, 42));
        nameText.characterSpacing = 3;
        lapText = UIKit.Label("Volta", header.transform, "VOLTA 1 / 3", ui.Bold, 22, UIKit.TextDim);
        UIKit.Place(lapText.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 6), new Vector2(320, 32));

        string[] labels = { "CORRIDA", "VOLTA ATUAL", "ÚLTIMA", "MELHOR" };
        var values = new TextMeshProUGUI[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            var row = UIKit.Box("Linha " + labels[i], tower, i % 2 == 0 ? UIKit.Row : UIKit.RowAlt);
            UIKit.Place(row.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -90 - i * 44), new Vector2(440, 44));
            UIKit.Stretch(UIKit.Label("Rótulo", row.transform, labels[i], ui.Bold, 18, UIKit.TextDim).rectTransform, 20, 0);
            values[i] = UIKit.Label("Valor", row.transform, "--:--.---", ui.Black, 26, Color.white, TextAlignmentOptions.MidlineRight);
            UIKit.Stretch(values[i].rectTransform, 0, 18);
            if (i == 3)
            {
                bestMark = UIKit.Box("Marca de recorde", row.transform, UIKit.Purple);
                UIKit.Place(bestMark.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(6, 44));
                bestMark.enabled = false;
            }
        }
        raceValue = values[0]; lapValue = values[1]; lastValue = values[2]; bestValue = values[3];

        string hint = !race.IsMultiplayer ? "WASD ou SETAS dirigir  ·  ESPAÇO frear  ·  R checkpoint  ·  ESC pausa"
            : racer.Index == 0 ? "WASD dirigir  ·  ESPAÇO frear  ·  R checkpoint  ·  ESC pausa"
            : "SETAS dirigir  ·  CTRL DIREITO frear  ·  BACKSPACE checkpoint  ·  ESC pausa";
        var helpBack = UIKit.Box("Ajuda", tower, new Color(.08f, .08f, .12f, .78f));
        UIKit.Place(helpBack.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -268), new Vector2(440, 30));
        var help = UIKit.Label("Texto", helpBack.transform, hint, ui.Bold, 15, new Color(1, 1, 1, .85f));
        UIKit.Stretch(help.rectTransform, 14, 8);
        help.enableAutoSizing = true; help.fontSizeMin = 10; help.fontSizeMax = 15;
    }

    void BuildGauge()
    {
        var gauge = UIKit.Place(UIKit.Rect("Velocímetro", transform), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-Margin, Margin), new Vector2(290, 290));
        UIKit.Stretch(UIKit.Box("Fundo", gauge, new Color(.07f, .07f, .1f, .88f), UIKit.Circle).rectTransform);
        var arc = UIKit.Box("Arco", gauge, new Color(1, 1, 1, .12f), UIKit.Ring);
        UIKit.Stretch(arc.rectTransform, 16, 16, 16, 16); Arc(arc, .75f);
        gaugeFill = UIKit.Box("Arco cheio", gauge, color, UIKit.Ring);
        UIKit.Stretch(gaugeFill.rectTransform, 16, 16, 16, 16); Arc(gaugeFill, 0);
        for (int i = 0; i <= 10; i++)
        {
            bool major = i % 5 == 0;
            float angle = 225 - 27 * i;
            var tick = UIKit.Box("Marca", gauge, major ? Color.white : new Color(1, 1, 1, .4f));
            Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            UIKit.Place(tick.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), direction * 94, new Vector2(major ? 4 : 2, major ? 16 : 9));
            tick.rectTransform.localRotation = Quaternion.Euler(0, 0, angle - 90);
        }
        speedValue = UIKit.Label("Velocidade", gauge, "0", ui.Black, 84, Color.white, TextAlignmentOptions.Center);
        UIKit.Place(speedValue.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 12), new Vector2(240, 100));
        var unit = UIKit.Label("Unidade", gauge, "KM/H", ui.Bold, 20, UIKit.TextDim, TextAlignmentOptions.Center);
        UIKit.Place(unit.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -40), new Vector2(200, 28));
        unit.characterSpacing = 8;
        throttleBar = Bar(gauge, "ACEL", -40, UIKit.Green);
        brakeBar = Bar(gauge, "FREIO", 40, UIKit.F1Red);
        if (racer.Car) gaugeMax = Mathf.Ceil(racer.Car.maxSpeed * 3.6f / 10f) * 10f + 10f;
    }
    Image Bar(RectTransform gauge, string caption, float x, Color fill)
    {
        var back = UIKit.Box("Barra " + caption, gauge, new Color(1, 1, 1, .14f));
        UIKit.Place(back.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(x, -94), new Vector2(64, 8));
        var bar = UIKit.Box("Valor", back.transform, fill, UIKit.White);
        UIKit.Stretch(bar.rectTransform);
        bar.type = Image.Type.Filled; bar.fillMethod = Image.FillMethod.Horizontal; bar.fillOrigin = 0; bar.fillAmount = 0;
        var label = UIKit.Label("Legenda", gauge, caption, ui.Bold, 13, UIKit.TextDim, TextAlignmentOptions.Center);
        UIKit.Place(label.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(x, -110), new Vector2(80, 18));
        return bar;
    }
    static void Arc(Image image, float amount)
    {
        // Arco de 270°, começando embaixo à esquerda e indo no sentido horário.
        image.type = Image.Type.Filled; image.fillMethod = Image.FillMethod.Radial360;
        image.fillOrigin = (int)Image.Origin360.Bottom; image.fillClockwise = true; image.fillAmount = amount;
        image.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);
    }

    void BuildMinimap()
    {
        var map = UIKit.Place(UIKit.Rect("Minimapa", transform), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Margin, -Margin), new Vector2(300, 340));
        var head = UIKit.Box("Cabeçalho", map, UIKit.InkSolid);
        UIKit.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(300, 40));
        UIKit.Place(UIKit.Box("Marca", head.transform, UIKit.F1Red).rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(8, 40));
        var title = UIKit.Label("Título", head.transform, "INTERLAGOS", ui.Black, 21, Color.white);
        UIKit.Stretch(title.rectTransform, 22, 0); title.characterSpacing = 4;
        UIKit.Stretch(UIKit.Label("Voltas", head.transform, race.TotalLaps + " VOLTAS", ui.Bold, 15, UIKit.TextDim, TextAlignmentOptions.MidlineRight).rectTransform, 0, 14);
        var body = UIKit.Box("Fundo", map, UIKit.Ink);
        UIKit.Place(body.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -40), new Vector2(300, 300));
        mapArea = UIKit.Stretch(UIKit.Rect("Pista", body.transform), 14, 14, 14, 14);
        var picture = mapArea.gameObject.AddComponent<RawImage>();
        picture.texture = ui.TrackTexture; picture.raycastTarget = false;
        if (ui.FinishLineUV.HasValue)
        {
            var flag = UIKit.Box("Largada", mapArea, Color.white);
            UIKit.Place(flag.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.Scale(ui.FinishLineUV.Value - new Vector2(.5f, .5f), new Vector2(272, 272)), new Vector2(14, 5));
            flag.rectTransform.localRotation = Quaternion.Euler(0, 0, ui.FinishLineAngle);
        }
        // Os outros carros primeiro, o próprio por cima e maior.
        foreach (var other in race.Racers) if (other != racer) AddDot(other, 16);
        AddDot(racer, 22);
    }
    void AddDot(RaceManager.Racer who, float size)
    {
        var dot = UIKit.Place(UIKit.Rect("Carro J" + who.PlayerNumber, mapArea), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(size, size));
        UIKit.Stretch(UIKit.Box("Contorno", dot, Color.white, UIKit.Circle).rectTransform);
        UIKit.Stretch(UIKit.Box("Cor", dot, UIKit.PlayerColor(who.Index), UIKit.Circle).rectTransform, 3, 3, 3, 3);
        dots.Add(new KeyValuePair<RaceManager.Racer, RectTransform>(who, dot));
    }

    void BuildStartLights()
    {
        var root = UIKit.Place(UIKit.Rect("Luzes de largada", transform), new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -Margin), new Vector2(470, 118));
        lightsGroup = root.gameObject.AddComponent<CanvasGroup>();
        lightsGroup.alpha = 0;
        UIKit.Stretch(UIKit.Box("Suporte", root, UIKit.InkSolid).rectTransform);
        UIKit.Place(UIKit.Box("Faixa", root, UIKit.F1Red).rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1), Vector2.zero, new Vector2(470, 6));
        for (int i = 0; i < 5; i++)
        {
            float x = -176 + i * 88;
            glows[i] = UIKit.Box("Brilho", root, Color.clear, UIKit.Circle);
            UIKit.Place(glows[i].rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(x, -3), new Vector2(104, 104));
            lamps[i] = UIKit.Box("Luz", root, UIKit.LightOff, UIKit.Circle);
            UIKit.Place(lamps[i].rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(x, -3), new Vector2(66, 66));
        }
        goText = UIKit.Label("GO", transform, "GO!", ui.Black, 150, UIKit.Green, TextAlignmentOptions.Center);
        UIKit.Place(goText.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 40), new Vector2(900, 200));
        goText.characterSpacing = 10;
        goText.enabled = false;
    }

    void BuildMessages()
    {
        bigText = UIKit.Label("Destaque", transform, "", ui.Black, 120, Color.white, TextAlignmentOptions.Center);
        UIKit.Place(bigText.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 50), new Vector2(1400, 180));
        bigText.characterSpacing = 6;
        bigText.enabled = false;
        banner = UIKit.Place(UIKit.Rect("Aviso", transform), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, Margin + 8), new Vector2(840, 62));
        bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
        bannerGroup.alpha = 0;
        UIKit.Stretch(UIKit.Box("Fundo", banner, UIKit.InkSolid).rectTransform);
        bannerAccent = UIKit.Box("Cor", banner, UIKit.Yellow);
        UIKit.Place(bannerAccent.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(12, 62));
        bannerText = UIKit.Label("Texto", banner, "", ui.Bold, 27, Color.white, TextAlignmentOptions.Center);
        UIKit.Stretch(bannerText.rectTransform, 28, 20);
        bannerText.characterSpacing = 3;
    }

    void Update()
    {
        if (racer == null || !race || !racer.Car) return;
        float dt = Time.unscaledDeltaTime;
        bool show = race.IsActive && !race.IsPaused && !race.IsCrashed && race.State != RaceManager.RaceState.Finished;
        group.alpha = Mathf.MoveTowards(group.alpha, show ? 1 : 0, dt * 6);
        if (!show && group.alpha <= 0) return;
        UpdateTower(dt);
        UpdateGauge(dt);
        UpdateMap();
        UpdateStart(dt);
        UpdateMessages(dt);
    }

    void UpdateTower(float dt)
    {
        bool multi = race.IsMultiplayer;
        int lap = race.CurrentLapOf(racer);
        int marker = multi ? race.LivePlaceOf(racer) : lap;
        posCaption.text = multi ? "POS" : "VOLTA";
        posText.text = marker.ToString();
        if (marker != seenMarker) { if (seenMarker != 0) posPulse = 1; seenMarker = marker; }
        posPulse = Mathf.MoveTowards(posPulse, 0, dt * 2.5f);
        posBox.localScale = Vector3.one * (1 + .25f * Mathf.Sin(posPulse * Mathf.PI));
        lapText.text = racer.Finished ? "CORRIDA CONCLUÍDA" : "VOLTA " + lap + " / " + race.TotalLaps;
        raceValue.text = UIKit.Time(racer.Finished ? racer.FinishTime : race.TotalTime);
        lapValue.text = UIKit.Time(racer.CurrentLapTime);
        lastValue.text = racer.LastLapTime > 0 ? UIKit.Time(racer.LastLapTime) : "--:--.---";
        double best = racer.BestLapTime;
        bool record = best > 0 && race.SavedBestLap > 0 && best <= race.SavedBestLap + .0005;
        bestValue.text = best > 0 ? UIKit.Time(best)
            : race.SavedBestLap > 0 ? "<size=18><color=#A5A8B8>RECORDE</color></size>  " + UIKit.Time(race.SavedBestLap) : "--:--.---";
        bestValue.color = record ? UIKit.Purple : Color.white;
        bestMark.enabled = record;
    }

    void UpdateGauge(float dt)
    {
        var car = racer.Car;
        shownSpeed = Mathf.Lerp(shownSpeed, car.SpeedKmh, 1 - Mathf.Exp(-10 * dt));
        float k = Mathf.Clamp01(shownSpeed / gaugeMax);
        gaugeFill.fillAmount = .75f * k;
        gaugeFill.color = Color.Lerp(color, Color.white, Mathf.InverseLerp(.82f, 1f, k));
        speedValue.text = Mathf.RoundToInt(shownSpeed).ToString();
        throttleBar.fillAmount = Mathf.MoveTowards(throttleBar.fillAmount, Mathf.Clamp01(car.ThrottleInput), dt * 8);
        brakeBar.fillAmount = Mathf.MoveTowards(brakeBar.fillAmount, Mathf.Clamp01(Mathf.Max(car.BrakeInput, -car.ThrottleInput)), dt * 8);
    }

    void UpdateMap()
    {
        Vector2 size = mapArea.rect.size;
        foreach (var pair in dots)
        {
            var who = pair.Key;
            bool visible = who.Car && who.Car.gameObject.activeInHierarchy && (!who.Exploded || Mathf.Repeat(Time.unscaledTime, .5f) < .25f);
            pair.Value.gameObject.SetActive(visible);
            if (visible) pair.Value.anchoredPosition = Vector2.Scale(ui.MapUV(who.Body.position) - new Vector2(.5f, .5f), size);
        }
    }

    void UpdateStart(float dt)
    {
        bool countdown = race.IsActive && race.State == RaceManager.RaceState.Countdown;
        bool go = race.State == RaceManager.RaceState.Racing && race.CountdownLabel.Length > 0;
        lightsGroup.alpha = Mathf.MoveTowards(lightsGroup.alpha, countdown || go ? 1 : 0, dt * 4);
        int lit = 0;
        if (countdown)
        {
            // Como na F1: as 5 luzes acendem uma a uma e apagam todas juntas na largada.
            float step = race.CountdownDuration / 5f;
            lit = Mathf.Clamp(Mathf.FloorToInt((race.CountdownDuration - race.CountdownRemaining) / step) + 1, 1, 5);
        }
        for (int i = 0; i < 5; i++)
        {
            bool on = i < lit;
            lamps[i].color = on ? UIKit.F1Red : UIKit.LightOff;
            glows[i].color = new Color(1, .12f, .05f, on ? .32f : 0);
        }
        goText.enabled = go;
        if (go) goText.rectTransform.localScale = Vector3.one * (1 + .08f * Mathf.Sin(Time.unscaledTime * 14));
    }

    void UpdateMessages(float dt)
    {
        if (racer.CompletedLaps != seenLaps)
        {
            if (racer.CompletedLaps > seenLaps && !racer.Finished)
            {
                bool lastLap = racer.CompletedLaps == race.TotalLaps - 1;
                bool record = racer.NewLapRecord && racer.LastLapTime <= race.SavedBestLap + .0005;
                Flash((record ? "NOVO RECORDE  ·  " : "VOLTA " + racer.CompletedLaps + "  ·  ") + RaceManager.FormatTime(racer.LastLapTime)
                    + (lastLap ? "      ÚLTIMA VOLTA!" : ""), record ? UIKit.Purple : lastLap ? Color.white : color, 3.5f);
            }
            seenLaps = racer.CompletedLaps;
        }
        bool waiting = race.IsMultiplayer && racer.Finished && race.State != RaceManager.RaceState.Finished;
        string resetKey = race.IsMultiplayer && racer.Index > 0 ? "BACKSPACE" : "R";
        string message = null;
        Color accent = UIKit.Yellow;
        if (racer.Exploded) { message = "CARRO EXPLODIU  ·  VOLTA À PISTA EM " + Mathf.CeilToInt(racer.RespawnRemaining) + "s"; accent = UIKit.F1Red; }
        else if (waiting) { message = "VOCÊ TERMINOU  ·  ESPERANDO O OUTRO JOGADOR"; accent = color; }
        else if (racer.InvalidNotice) message = "VOLTA INCOMPLETA  ·  FALTA O CHECKPOINT " + (racer.NextCheckpoint + 1);
        else if (racer.CheckpointPending) message = "CHECKPOINT " + (racer.NextCheckpoint + 1) + " PENDENTE  ·  " + resetKey + " VOLTA AO ÚLTIMO";
        else if (Time.unscaledTime < flashUntil) { message = flashMessage; accent = flashColor; }
        if (message != null) { bannerText.text = message; bannerAccent.color = accent; }
        bannerGroup.alpha = Mathf.MoveTowards(bannerGroup.alpha, message != null ? 1 : 0, dt * 6);
        banner.anchoredPosition = new Vector2(0, Margin + 8 - (1 - bannerGroup.alpha) * 26);

        string big = waiting ? racer.FinishPlace + "º LUGAR" : racer.Exploded ? "BOOM!" : null;
        bigText.enabled = big != null;
        if (big != null)
        {
            bigText.text = big;
            bigText.color = racer.Exploded ? UIKit.F1Red : racer.FinishPlace == 1 ? UIKit.Yellow : Color.white;
        }
    }
    void Flash(string message, Color accent, float seconds)
    { flashMessage = message; flashColor = accent; flashUntil = Time.unscaledTime + seconds; }
}

using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Interface da corrida no estilo transmissão de F1: cria o HUD de cada jogador e as telas de
// pausa, como jogar, batida e classificação final. A lógica continua no RaceMenu/RaceManager.
[DefaultExecutionOrder(50)]
public class RaceUI : MonoBehaviour
{
    public static RaceUI Instance { get; private set; }
    [SerializeField] RaceManager race;
    [SerializeField] RaceMenu menu;
    [SerializeField] InterlagosTrack track;
    [Header("Fontes (Titillium Web)")]
    [SerializeField] TMP_FontAsset boldFont;
    [SerializeField] TMP_FontAsset blackFont;
    [Header("Minimapa")]
    [SerializeField, Range(128, 1024)] int mapResolution = 512;
    public TMP_FontAsset Bold => boldFont ? boldFont : TMP_Settings.defaultFontAsset;
    public TMP_FontAsset Black => blackFont ? blackFont : Bold;
    public Texture2D TrackTexture { get; private set; }
    public Vector2? FinishLineUV { get; private set; }
    public float FinishLineAngle { get; private set; }
    Vector2 mapMin;
    float mapSize = 1;
    readonly List<PlayerHUD> huds = new List<PlayerHUD>();
    Canvas overlay;
    CanvasGroup pauseScreen, howToScreen, crashScreen, resultScreen, menuScreen, current;
    readonly List<CanvasGroup> screens = new List<CanvasGroup>();
    TextMeshProUGUI pauseInfo, pauseStandings;
    RectTransform resultContent;
    F1Button pauseFirst, howToFirst, crashFirst, resultFirst, menuFirst;
    float showAfter;

    void Awake()
    {
        Instance = this;
        if (!race) race = FindAnyObjectByType<RaceManager>();
        if (!menu) menu = FindAnyObjectByType<RaceMenu>();
        if (!track) track = FindAnyObjectByType<InterlagosTrack>();
        if (menu) menu.UseExternalUI = true;
    }
    void Start()
    {
        BuildTrackMap();
        if (race) foreach (var r in race.Racers) huds.Add(PlayerHUD.Create(this, race, r));
        overlay = UIKit.OverlayCanvas("Telas", transform, 50);
        BuildPause();
        BuildHowTo();
        BuildCrash();
        BuildResultFrame();
        BuildMenu();
        EnsureEventSystem();
    }
    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (TrackTexture) Destroy(TrackTexture);
    }

    // ---------- Minimapa ----------
    public Vector2 MapUV(Vector3 world) => new Vector2((world.x - mapMin.x) / mapSize, (world.z - mapMin.y) / mapSize);
    void BuildTrackMap()
    {
        var points = new List<Vector2>();
        if (track && track.waypoints != null && track.waypoints.Count > 1)
            for (int s = 0; s < track.waypoints.Count; s++)
                for (int k = 0; k < 12; k++)
                {
                    Vector3 p = track.transform.TransformPoint(track.Evaluate(s, k / 12f));
                    points.Add(new Vector2(p.x, p.z));
                }
        int res = mapResolution;
        TrackTexture = new Texture2D(res, res, TextureFormat.RGBA32, false) { name = "Minimapa Interlagos", wrapMode = TextureWrapMode.Clamp };
        var outline = new float[res * res];
        var fill = new float[res * res];
        if (points.Count > 1)
        {
            Vector2 min = points[0], max = points[0];
            foreach (var p in points) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            mapSize = Mathf.Max(max.x - min.x, max.y - min.y) * 1.12f;
            mapMin = (min + max) * .5f - Vector2.one * mapSize * .5f;
            float wide = res / 48f, thin = res / 84f;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 a = MapUV3(points[i]) * res, b = MapUV3(points[(i + 1) % points.Count]) * res;
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b)) + 1;
                for (int s = 0; s <= steps; s++)
                {
                    Vector2 c = Vector2.Lerp(a, b, s / (float)steps);
                    Stamp(outline, res, c, wide);
                    Stamp(fill, res, c, thin);
                }
            }
        }
        var pixels = new Color32[res * res];
        Color dark = new Color(.05f, .05f, .08f);
        for (int i = 0; i < pixels.Length; i++)
        {
            Color c = Color.Lerp(dark, new Color(.92f, .93f, .97f), fill[i]);
            c.a = Mathf.Max(outline[i] * .9f, fill[i]);
            pixels[i] = c;
        }
        TrackTexture.SetPixels32(pixels);
        TrackTexture.Apply(false, true);
        var finish = race ? race.FinishLineTransform : null;
        if (finish && points.Count > 1)
        {
            FinishLineUV = MapUV(finish.position);
            Vector3 f = finish.forward;
            FinishLineAngle = Mathf.Atan2(f.z, f.x) * Mathf.Rad2Deg + 90;
        }
    }
    Vector2 MapUV3(Vector2 xz) => new Vector2((xz.x - mapMin.x) / mapSize, (xz.y - mapMin.y) / mapSize);
    static void Stamp(float[] layer, int res, Vector2 center, float radius)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(center.x - radius - 1)), x1 = Mathf.Min(res - 1, Mathf.CeilToInt(center.x + radius + 1));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(center.y - radius - 1)), y1 = Mathf.Min(res - 1, Mathf.CeilToInt(center.y + radius + 1));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float a = Mathf.Clamp01(radius + .5f - Vector2.Distance(new Vector2(x + .5f, y + .5f), center));
                int i = y * res + x;
                if (a > layer[i]) layer[i] = a;
            }
    }

    // ---------- Troca de telas ----------
    void Update()
    {
        if (!menu || !overlay) return;
        var state = menu.State;
        CanvasGroup want = null;
        if (menu.InstructionsOpen) want = howToScreen;
        else if (state == RaceMenu.ScreenState.Paused) want = pauseScreen;
        else if (state == RaceMenu.ScreenState.Crashed && menu.CrashMessageReady) want = crashScreen;
        else if (state == RaceMenu.ScreenState.Finished) want = resultScreen;
        else if (state == RaceMenu.ScreenState.MainMenu) want = menuScreen;
        if (want != current) Open(want);
        if (current == pauseScreen) RefreshPause();
        float dt = Time.unscaledDeltaTime;
        foreach (var screen in screens)
        {
            bool on = screen == current && Time.unscaledTime >= showAfter;
            screen.alpha = Mathf.MoveTowards(screen.alpha, on ? 1 : 0, dt * 7);
            screen.interactable = screen.blocksRaycasts = screen == current;
            bool active = screen == current || screen.alpha > 0;
            if (screen.gameObject.activeSelf != active) screen.gameObject.SetActive(active);
            if (screen == current) screen.transform.localScale = Vector3.one * Mathf.Lerp(1.04f, 1f, screen.alpha);
        }
    }
    void Open(CanvasGroup screen)
    {
        var previous = current;
        current = screen;
        showAfter = 0;
        F1Button first = null;
        if (screen == pauseScreen) { RefreshPause(); first = pauseFirst; }
        else if (screen == howToScreen) first = howToFirst;
        else if (screen == crashScreen) first = crashFirst;
        else if (screen == menuScreen) first = menuFirst;
        else if (screen == resultScreen) { BuildResults(); first = resultFirst; showAfter = Time.unscaledTime + (previous == null ? 1.1f : 0); }
        if (screen) screen.gameObject.SetActive(true);
        var events = EventSystem.current;
        if (events) events.SetSelectedGameObject(first ? first.gameObject : null);
    }
    CanvasGroup Screen(string name, float dim)
    {
        var rt = UIKit.Stretch(UIKit.Rect(name, overlay.transform));
        var group = rt.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0;
        var shade = UIKit.Box("Escurecer", rt, new Color(0, 0, 0, dim));
        UIKit.Stretch(shade.rectTransform);
        shade.raycastTarget = true; // bloqueia cliques no que está atrás
        rt.gameObject.SetActive(false);
        screens.Add(group);
        return group;
    }
    RectTransform Card(Transform parent, Vector2 size, string title, string subtitle)
    {
        var card = UIKit.Box("Cartão", parent, new Color(.08f, .08f, .12f, .97f));
        UIKit.Place(card.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, size);
        var head = UIKit.Box("Cabeçalho", card.transform, UIKit.F1Red);
        UIKit.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(size.x, 88));
        var t = UIKit.Label("Título", head.transform, title, Black, 46, Color.white);
        UIKit.Stretch(t.rectTransform, 40, 0); t.characterSpacing = 4;
        if (!string.IsNullOrEmpty(subtitle))
            UIKit.Stretch(UIKit.Label("Subtítulo", head.transform, subtitle, Bold, 22, new Color(1, 1, 1, .85f), TextAlignmentOptions.MidlineRight).rectTransform, 0, 36);
        return card.rectTransform;
    }
    RectTransform ButtonRow(Transform parent, float y, float width)
    {
        var row = UIKit.Place(UIKit.Rect("Botões", parent), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, y), new Vector2(width, 66));
        UIKit.RowLayout(row, 24);
        return row;
    }

    // ---------- Pausa ----------
    void BuildPause()
    {
        pauseScreen = Screen("Pausa", .35f);
        var t = pauseScreen.transform;
        Color panel = new Color(.07f, .07f, .11f, .97f);
        var side = UIKit.Box("Painel", t, panel);
        side.rectTransform.anchorMin = new Vector2(0, 0); side.rectTransform.anchorMax = new Vector2(0, 1);
        side.rectTransform.pivot = new Vector2(0, .5f); side.rectTransform.sizeDelta = new Vector2(660, 0); side.rectTransform.anchoredPosition = Vector2.zero;
        var fade = UIKit.Box("Degradê", t, panel, UIKit.FadeRight);
        fade.rectTransform.anchorMin = new Vector2(0, 0); fade.rectTransform.anchorMax = new Vector2(0, 1);
        fade.rectTransform.pivot = new Vector2(0, .5f); fade.rectTransform.sizeDelta = new Vector2(300, 0); fade.rectTransform.anchoredPosition = new Vector2(660, 0);
        var stripe = UIKit.Box("Faixa", side.transform, UIKit.F1Red);
        stripe.rectTransform.anchorMin = new Vector2(0, 1); stripe.rectTransform.anchorMax = new Vector2(1, 1);
        stripe.rectTransform.pivot = new Vector2(.5f, 1); stripe.rectTransform.sizeDelta = new Vector2(0, 10); stripe.rectTransform.anchoredPosition = Vector2.zero;
        var title = UIKit.Label("Título", side.transform, "PAUSA", Black, 120, Color.white);
        UIKit.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(76, -60), new Vector2(540, 140));
        title.characterSpacing = 8;
        var sub = UIKit.Label("Circuito", side.transform, "MINI CIRCUITO  ·  INTERLAGOS", Bold, 24, UIKit.F1Red);
        UIKit.Place(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(82, -196), new Vector2(540, 32));
        sub.characterSpacing = 4;
        pauseInfo = UIKit.Label("Situação", side.transform, "", Bold, 26, Color.white);
        UIKit.Place(pauseInfo.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(82, -236), new Vector2(540, 34));
        var buttons = UIKit.Place(UIKit.Rect("Botões", side.transform), new Vector2(0, 1), new Vector2(0, 1), new Vector2(76, -310), new Vector2(500, 330));
        UIKit.Column(buttons, 16);
        pauseFirst = F1Button.Create(buttons, "CONTINUAR", Black, () => menu.ResumeRace());
        F1Button.Create(buttons, "REINICIAR CORRIDA", Black, () => menu.RestartRace());
        F1Button.Create(buttons, "COMO JOGAR", Black, () => menu.InstructionsOpen = true);
        F1Button.Create(buttons, "MENU INICIAL", Black, () => menu.OpenInitialScene());
        var hint = UIKit.Label("Ajuda", side.transform, "SETAS escolher   ·   ENTER confirmar   ·   ESC continuar", Bold, 18, UIKit.TextDim);
        UIKit.Place(hint.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(82, 48), new Vector2(560, 28));

        var card = UIKit.Box("Situação da corrida", t, new Color(.08f, .08f, .12f, .9f));
        // Em 2 jogadores são só duas linhas; no solo cabem os tempos de cada volta.
        UIKit.Place(card.rectTransform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-110, 0), new Vector2(640, race && race.IsMultiplayer ? 230 : 380));
        var head = UIKit.Box("Cabeçalho", card.transform, UIKit.InkSolid);
        UIKit.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(640, 64));
        UIKit.Place(UIKit.Box("Marca", head.transform, UIKit.F1Red).rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(10, 64));
        var headText = UIKit.Label("Título", head.transform, "SITUAÇÃO DA CORRIDA", Black, 28, Color.white);
        UIKit.Stretch(headText.rectTransform, 30, 0); headText.characterSpacing = 4;
        pauseStandings = UIKit.Label("Linhas", card.transform, "", Bold, 28, Color.white, TextAlignmentOptions.TopLeft);
        UIKit.Stretch(pauseStandings.rectTransform, 30, 30, 90, 24);
        pauseStandings.lineSpacing = 18;
    }
    void RefreshPause()
    {
        if (!race || race.PlayerCount == 0) return;
        pauseInfo.text = race.State == RaceManager.RaceState.Countdown ? "LARGADA EM INSTANTES"
            : "TEMPO DE CORRIDA  " + UIKit.Time(race.TotalTime);
        var sb = new StringBuilder();
        if (race.IsMultiplayer)
        {
            var order = new List<RaceManager.Racer>(race.Racers);
            order.Sort((a, b) => race.LivePlaceOf(a).CompareTo(race.LivePlaceOf(b)));
            foreach (var r in order)
                sb.Append("<size=34>").Append(race.LivePlaceOf(r)).Append("º</size><pos=12%><color=")
                  .Append(UIKit.Hex(UIKit.PlayerColor(r.Index))).Append(">JOGADOR ").Append(r.PlayerNumber).Append("</color><pos=58%><color=#A5A8B8>")
                  .Append(r.Finished ? "CHEGOU" : "VOLTA " + race.CurrentLapOf(r) + "/" + race.TotalLaps).Append("</color>\n");
        }
        else
        {
            var r = race.RacerAt(0);
            for (int i = 0; i < r.LapTimes.Count; i++)
                sb.Append("<color=#A5A8B8>VOLTA ").Append(i + 1).Append("</color><pos=50%>").Append(UIKit.Time(r.LapTimes[i])).Append('\n');
            sb.Append("<color=#A5A8B8>VOLTA ATUAL</color><pos=50%>").Append(UIKit.Time(r.CurrentLapTime)).Append('\n');
            sb.Append("<color=#A5A8B8>RECORDE</color><pos=50%><color=").Append(UIKit.Hex(UIKit.Purple)).Append('>')
              .Append(race.SavedBestLap > 0 ? UIKit.Time(race.SavedBestLap) : "--:--.---").Append("</color>");
        }
        pauseStandings.text = sb.ToString();
    }

    // ---------- Como jogar ----------
    void BuildHowTo()
    {
        howToScreen = Screen("Como jogar", .65f);
        bool multi = race && race.IsMultiplayer;
        var card = Card(howToScreen.transform, new Vector2(1260, 720), "COMO JOGAR", "CONTROLES E REGRAS");
        if (multi)
        {
            Controls(card, 40, "JOGADOR 1  ·  TELA DE CIMA", UIKit.PlayerColor(0), new[] {
                "ACELERAR", "W", "FREAR E RÉ", "S", "VIRAR", "A  /  D", "FREIO", "ESPAÇO", "CHECKPOINT", "R", "PAUSA", "ESC" });
            Controls(card, 650, "JOGADOR 2  ·  TELA DE BAIXO", UIKit.PlayerColor(1), new[] {
                "ACELERAR", "SETA CIMA", "FREAR E RÉ", "SETA BAIXO", "VIRAR", "SETAS LADO", "FREIO", "CTRL DIREITO", "CHECKPOINT", "BACKSPACE", "PAUSA", "ESC" });
        }
        else
            Controls(card, 40, "CONTROLES", UIKit.PlayerColor(0), new[] {
                "ACELERAR", "W  ou  SETA CIMA", "FREAR E RÉ", "S  ou  SETA BAIXO", "VIRAR", "A / D  ou  SETAS", "FREIO", "ESPAÇO", "CHECKPOINT", "R", "PAUSA", "ESC" });
        string rules = "Espere as 5 luzes vermelhas apagarem para largar.\nPasse pelos checkpoints em ordem: cruzar a chegada de ré não conta volta.\n"
            + (multi ? "Barris explodem: o carro volta ao último checkpoint depois de alguns segundos."
                     : "Barris explodem: a corrida acaba e você tenta de novo.");
        var text = UIKit.Label("Regras", card, rules, Bold, 24, new Color(.9f, .91f, .95f), TextAlignmentOptions.TopLeft);
        text.textWrappingMode = TextWrappingModes.Normal;
        text.lineSpacing = 12;
        if (multi) UIKit.Place(text.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(44, -470), new Vector2(1170, 130));
        else UIKit.Place(text.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(690, -130), new Vector2(520, 320));
        var row = ButtonRow(card, 36, 420);
        howToFirst = F1Button.Create(row, "VOLTAR", Black, () => menu.InstructionsOpen = false, 420);
    }
    void Controls(RectTransform card, float x, string title, Color color, string[] pairs)
    {
        var head = UIKit.Box("Coluna " + title, card, UIKit.InkSoft);
        UIKit.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -118), new Vector2(570, 52));
        UIKit.Place(UIKit.Box("Cor", head.transform, color).rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(10, 52));
        var label = UIKit.Label("Título", head.transform, title, Black, 24, Color.white);
        UIKit.Stretch(label.rectTransform, 26, 0); label.characterSpacing = 3;
        for (int i = 0; i < pairs.Length / 2; i++)
        {
            var line = UIKit.Box("Linha", card, i % 2 == 0 ? UIKit.Row : UIKit.RowAlt);
            UIKit.Place(line.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -176 - i * 46), new Vector2(570, 46));
            UIKit.Stretch(UIKit.Label("Ação", line.transform, pairs[i * 2], Bold, 20, UIKit.TextDim).rectTransform, 26, 0);
            UIKit.Stretch(UIKit.Label("Tecla", line.transform, pairs[i * 2 + 1], Black, 24, Color.white, TextAlignmentOptions.MidlineRight).rectTransform, 0, 22);
        }
    }

    // ---------- Batida (modo solo) ----------
    void BuildCrash()
    {
        crashScreen = Screen("Batida", .5f);
        var card = Card(crashScreen.transform, new Vector2(1000, 430), "CARRO EXPLODIU", "CUIDADO COM OS BARRIS");
        var body = UIKit.Label("Texto", card, "Você bateu em um barril e a corrida acabou.\nTentar de novo coloca o carro e os barris no lugar.", Bold, 28, Color.white, TextAlignmentOptions.Center);
        UIKit.Place(body.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -122), new Vector2(920, 110));
        body.lineSpacing = 10;
        var row = ButtonRow(card, 92, 844);
        crashFirst = F1Button.Create(row, "TENTAR NOVAMENTE", Black, () => menu.RetryRace(), 410);
        F1Button.Create(row, "MENU INICIAL", Black, () => menu.OpenInitialScene(), 410);
        var hint = UIKit.Label("Ajuda", card, "R ou ENTER tenta de novo", Bold, 18, UIKit.TextDim, TextAlignmentOptions.Center);
        UIKit.Place(hint.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 40), new Vector2(600, 28));
    }

    // ---------- Classificação final ----------
    void BuildResultFrame()
    {
        resultScreen = Screen("Resultado", .55f);
        resultContent = UIKit.Place(UIKit.Rect("Classificação", resultScreen.transform), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1320, 600));
    }
    void BuildResults()
    {
        for (int i = resultContent.childCount - 1; i >= 0; i--) Destroy(resultContent.GetChild(i).gameObject);
        if (!race || race.PlayerCount == 0) return;
        const float W = 1320;
        bool multi = race.IsMultiplayer;
        var order = new List<RaceManager.Racer>(race.Racers);
        order.Sort((a, b) => (a.Finished ? a.FinishPlace : 99).CompareTo(b.Finished ? b.FinishPlace : 99));
        double fastest = 0;
        foreach (var r in order) if (r.BestLapTime > 0 && (fastest <= 0 || r.BestLapTime < fastest)) fastest = r.BestLapTime;
        var winner = order[0];
        float y = 0;

        var head = UIKit.Box("Cabeçalho", resultContent, UIKit.F1Red);
        Top(head.rectTransform, y, W, 96);
        var title = UIKit.Label("Título", head.transform, "CLASSIFICAÇÃO FINAL", Black, 50, Color.white);
        UIKit.Stretch(title.rectTransform, 40, 0); title.characterSpacing = 4;
        UIKit.Stretch(UIKit.Label("Corrida", head.transform, "INTERLAGOS  ·  " + race.TotalLaps + " VOLTAS", Bold, 24, Color.white, TextAlignmentOptions.MidlineRight).rectTransform, 0, 40);
        y -= 96;

        var columns = UIKit.Box("Colunas", resultContent, UIKit.InkSolid);
        Top(columns.rectTransform, y, W, 42);
        Column(columns.transform, "POS", 0, 96, TextAlignmentOptions.Center);
        Column(columns.transform, "PILOTO", 130, 400, TextAlignmentOptions.MidlineLeft);
        Column(columns.transform, "TEMPO", 560, 230, TextAlignmentOptions.MidlineLeft);
        Column(columns.transform, "INTERVALO", 820, 210, TextAlignmentOptions.MidlineLeft);
        Column(columns.transform, "MELHOR VOLTA", 1060, 240, TextAlignmentOptions.MidlineLeft);
        y -= 42;

        for (int i = 0; i < order.Count; i++)
        {
            var r = order[i];
            var row = UIKit.Box("Linha J" + r.PlayerNumber, resultContent, i % 2 == 0 ? UIKit.Row : UIKit.RowAlt);
            row.color = new Color(row.color.r, row.color.g, row.color.b, .97f);
            Top(row.rectTransform, y, W, 84);
            var pos = UIKit.Box("Posição", row.transform, Color.white);
            UIKit.Place(pos.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(96, 84));
            UIKit.Stretch(UIKit.Label("Número", pos.transform, r.Finished ? r.FinishPlace.ToString() : "-", Black, 52, UIKit.InkSolid, TextAlignmentOptions.Center).rectTransform);
            UIKit.Place(UIKit.Box("Cor", row.transform, UIKit.PlayerColor(r.Index)).rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(96, 0), new Vector2(10, 84));
            Cell(row.transform, "JOGADOR " + r.PlayerNumber, 130, 400, Black, 36, Color.white);
            if (multi && r == winner && r.Finished)
                Cell(row.transform, "VENCEDOR", 390, 150, Black, 20, UIKit.Yellow);
            double time = r.Finished ? r.FinishTime : race.TotalTime;
            Cell(row.transform, UIKit.Time(time), 560, 230, Black, 32, Color.white);
            string gap = r == winner ? (multi ? "LÍDER" : "-") : r.Finished && winner.Finished ? UIKit.Gap(r.FinishTime - winner.FinishTime) : "-";
            Cell(row.transform, gap, 820, 210, Bold, 30, r == winner ? UIKit.TextDim : Color.white);
            bool fast = r.BestLapTime > 0 && r.BestLapTime <= fastest + .0005;
            Cell(row.transform, r.BestLapTime > 0 ? UIKit.Time(r.BestLapTime) : "--:--.---", 1060, 240, Black, 30, fast && multi ? UIKit.Purple : Color.white);
            y -= 84;
        }

        if (!multi)
        {
            var r = order[0];
            var lapsHead = UIKit.Box("Voltas", resultContent, UIKit.InkSolid);
            Top(lapsHead.rectTransform, y - 12, W, 42);
            Column(lapsHead.transform, "TEMPO DE CADA VOLTA", 40, 600, TextAlignmentOptions.MidlineLeft);
            y -= 54;
            for (int i = 0; i < r.LapTimes.Count; i++)
            {
                var line = UIKit.Box("Volta " + (i + 1), resultContent, i % 2 == 0 ? UIKit.Row : UIKit.RowAlt);
                line.color = new Color(line.color.r, line.color.g, line.color.b, .97f);
                Top(line.rectTransform, y, W, 46);
                bool best = r.LapTimes[i] <= r.BestLapTime + .0005;
                Cell(line.transform, "VOLTA " + (i + 1), 40, 300, Bold, 24, UIKit.TextDim);
                Cell(line.transform, UIKit.Time(r.LapTimes[i]), 560, 230, Black, 26, best ? UIKit.Purple : Color.white);
                if (best) Cell(line.transform, "MELHOR VOLTA", 820, 300, Bold, 20, UIKit.Purple);
                y -= 46;
            }
        }

        var records = UIKit.Box("Recordes", resultContent, UIKit.InkSolid);
        Top(records.rectTransform, y - 12, W, 60);
        string purple = UIKit.Hex(UIKit.Purple), yellow = UIKit.Hex(UIKit.Yellow);
        bool newLap = false;
        foreach (var r in order) newLap |= r.NewLapRecord;
        string text = "<color=#A5A8B8>RECORDE DE VOLTA</color>   <color=" + purple + ">" + UIKit.Time(race.SavedBestLap) + "</color>"
            + (newLap ? "  <color=" + yellow + ">NOVO!</color>" : "")
            + "<pos=52%><color=#A5A8B8>RECORDE DE CORRIDA</color>   " + UIKit.Time(race.SavedBestRace)
            + (race.NewRaceRecord ? "  <color=" + yellow + ">NOVO!</color>" : "");
        var recordText = UIKit.Label("Texto", records.transform, text, Bold, 24, Color.white);
        UIKit.Stretch(recordText.rectTransform, 40, 40);
        y -= 72;

        var buttons = UIKit.Place(UIKit.Rect("Botões", resultContent), new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, y - 24), new Vector2(844, 66));
        UIKit.RowLayout(buttons, 24);
        resultFirst = F1Button.Create(buttons, "REINICIAR CORRIDA", Black, () => menu.RestartRace(), 410);
        F1Button.Create(buttons, "MENU INICIAL", Black, () => menu.OpenInitialScene(), 410);
        y -= 24 + 66;
        resultContent.sizeDelta = new Vector2(W, -y);
    }
    static void Top(RectTransform rt, float y, float width, float height)
    { UIKit.Place(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y), new Vector2(width, height)); }
    void Column(Transform parent, string text, float x, float width, TextAlignmentOptions align)
    {
        var label = UIKit.Label(text, parent, text, Bold, 17, UIKit.TextDim, align);
        UIKit.Place(label.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(x, 0), new Vector2(width, 42));
        label.characterSpacing = 4;
    }
    void Cell(Transform parent, string text, float x, float width, TMP_FontAsset font, float size, Color color)
    {
        var label = UIKit.Label("Célula", parent, text, font, size, color);
        UIKit.Place(label.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(x, 0), new Vector2(width, 84));
    }

    // ---------- Menu dentro da pista (quando a corrida não começa sozinha) ----------
    void BuildMenu()
    {
        menuScreen = Screen("Menu da pista", .45f);
        var card = Card(menuScreen.transform, new Vector2(820, 420), "MINI CIRCUITO", "INTERLAGOS");
        var text = UIKit.Label("Texto", card, race ? "Complete " + race.TotalLaps + " voltas para vencer." : "", Bold, 28, Color.white, TextAlignmentOptions.Center);
        UIKit.Place(text.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -120), new Vector2(760, 50));
        var column = UIKit.Place(UIKit.Rect("Botões", card), new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 50), new Vector2(500, 148));
        UIKit.Column(column, 16, TextAnchor.UpperCenter);
        menuFirst = F1Button.Create(column, "JOGAR", Black, () => menu.BeginRace());
        F1Button.Create(column, "COMO JOGAR", Black, () => menu.InstructionsOpen = true);
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current || FindAnyObjectByType<EventSystem>()) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Botão de menu no estilo TV: escuro em repouso; selecionado fica branco com a faixa vermelha maior.
// Funciona com mouse e com teclado/controle (setas + Enter) pelo EventSystem.
public class F1Button : Button
{
    [SerializeField] Image background, accent;
    [SerializeField] TextMeshProUGUI label;
    float accentWidth;

    public static F1Button Create(Transform parent, string text, TMP_FontAsset font, UnityAction onClick, float width = 500, float height = 66)
    {
        var rt = UIKit.Rect("Botão " + text, parent);
        rt.sizeDelta = new Vector2(width, height);
        var bg = rt.gameObject.AddComponent<Image>();
        bg.color = UIKit.InkSoft;
        var button = rt.gameObject.AddComponent<F1Button>();
        button.transition = Transition.None;
        button.targetGraphic = bg;
        button.background = bg;
        button.accent = UIKit.Box("Faixa", rt, UIKit.F1Red);
        UIKit.Place(button.accent.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(6, height));
        button.label = UIKit.Label("Texto", rt, text, font, 27, Color.white);
        UIKit.Stretch(button.label.rectTransform, 34, 16);
        button.label.characterSpacing = 6;
        if (onClick != null) button.onClick.AddListener(onClick);
        button.Paint(false);
        return button;
    }
    // Transforma um botão já existente na cena (Image + texto TMP filho) neste estilo.
    // Devolve o novo componente: refaça as referências que apontavam para o Button antigo.
    public static F1Button Adopt(GameObject target, TMP_FontAsset font)
    {
        var old = target.GetComponent<Button>();
        if (old is F1Button already) return already;
        if (old) DestroyImmediate(old);
        var bg = target.GetComponent<Image>();
        if (!bg) bg = target.AddComponent<Image>();
        var text = target.GetComponentInChildren<TextMeshProUGUI>(true);
        var button = target.AddComponent<F1Button>();
        button.transition = Transition.None;
        button.targetGraphic = bg;
        button.background = bg;
        var rt = (RectTransform)target.transform;
        button.accent = UIKit.Box("Faixa", rt, UIKit.F1Red);
        UIKit.Place(button.accent.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(6, rt.sizeDelta.y));
        if (text)
        {
            button.label = text;
            UIKit.Stretch(text.rectTransform, 34, 16);
            if (font) { text.font = font; text.fontSharedMaterial = font.material; }
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.characterSpacing = 6;
        }
        button.Paint(false);
        return button;
    }
    public void SetText(string text) { if (label) label.text = text; }
    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        base.DoStateTransition(state, instant);
        Paint(state == SelectionState.Selected || state == SelectionState.Highlighted || state == SelectionState.Pressed);
    }
    void Paint(bool hot)
    {
        if (!background || !label) return;
        background.color = hot ? Color.white : UIKit.InkSoft;
        label.color = hot ? UIKit.InkSolid : Color.white;
        accentWidth = hot ? 14 : 6;
    }
    void Update()
    {
        if (!accent) return;
        var size = accent.rectTransform.sizeDelta;
        size.x = Mathf.Lerp(size.x, accentWidth, 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
        accent.rectTransform.sizeDelta = size;
    }
    // Passar o mouse por cima seleciona o botão, para mouse e teclado não brigarem.
    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);
        if (interactable && EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject);
    }
}

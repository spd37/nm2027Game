using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// Φτιάχνει UI (uGUI) από κώδικα, ώστε να μη χρειάζεται χειροκίνητο στήσιμο σε κάθε σκηνή.
public static class UIFactory
{
    static Font _font;
    static Font DefaultFont
    {
        get
        {
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return _font;
        }
    }

    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    public static Canvas CreateCanvas(string name = "Canvas")
    {
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
            var module = es.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    public static RectTransform MakePanel(Transform parent, Color color)
    {
        var rt = NewRect("Panel", parent);
        rt.gameObject.AddComponent<Image>().color = color;
        return rt;
    }

    public static Text MakeLabel(Transform parent, string text, int size, Vector2 anchor, Vector2 pos,
                                 TextAnchor align = TextAnchor.MiddleCenter, float width = 900)
    {
        var rt = NewRect("Label", parent);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = DefaultFont;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        Place(rt, anchor, pos, new Vector2(width, size * 1.4f));
        return t;
    }

    public static Text MakeCenterLabel(Transform parent, string text, int size, Vector2 pos)
    {
        return MakeLabel(parent, text, size, Center, pos);
    }

    public static Button MakeButton(Transform parent, string text, Vector2 pos, UnityAction onClick)
    {
        var rt = NewRect(text + " Button", parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(0.2f, 0.28f, 0.42f);
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(Sfx.Click);
        b.onClick.AddListener(onClick);
        Place(rt, Center, pos, new Vector2(420, 80));
        MakeLabel(rt, text, 36, Center, Vector2.zero, TextAnchor.MiddleCenter, 400);
        return b;
    }

    /// Λευκό κουτί με κείμενο μέσα (το γέμισμα το κάνουμε εμείς από κώδικα).
    public static Text MakeTextBox(Transform parent, Vector2 pos, Vector2 size)
    {
        var rt = NewRect("TextBox", parent);
        rt.gameObject.AddComponent<Image>().color = Color.white;
        Place(rt, Center, pos, size);
        var t = MakeInputText(rt, "Text", Color.black, FontStyle.Normal, "");
        t.raycastTarget = false;
        return t;
    }

    public static InputField MakeInput(Transform parent, string placeholder, Vector2 pos)
    {
        var rt = NewRect("Input", parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = Color.white;
        var input = rt.gameObject.AddComponent<InputField>();
        input.targetGraphic = img;
        Place(rt, Center, pos, new Vector2(420, 70));

        var text = MakeInputText(rt, "Text", Color.black, FontStyle.Normal, "");
        var ph = MakeInputText(rt, "Placeholder", new Color(0.4f, 0.4f, 0.4f), FontStyle.Italic, placeholder);
        input.textComponent = text;
        input.placeholder = ph;
        input.characterLimit = 16;
        return input;
    }

    static Text MakeInputText(RectTransform parent, string name, Color color, FontStyle style, string content)
    {
        var rt = NewRect(name, parent);
        rt.offsetMin = new Vector2(12, 4);
        rt.offsetMax = new Vector2(-12, -4);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = DefaultFont;
        t.fontSize = 32;
        t.fontStyle = style;
        t.color = color;
        t.text = content;
        t.alignment = TextAnchor.MiddleLeft;
        t.supportRichText = false;
        return t;
    }

    public static Slider MakeSlider(Transform parent, Vector2 pos, float value, UnityAction<float> onChange)
    {
        var rt = NewRect("Slider", parent);
        var slider = rt.gameObject.AddComponent<Slider>();
        Place(rt, Center, pos, new Vector2(420, 40));

        var bg = NewRect("Background", rt);
        bg.gameObject.AddComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f);

        var fillArea = NewRect("Fill Area", rt);
        var fill = NewRect("Fill", fillArea);
        fill.gameObject.AddComponent<Image>().color = new Color(0.3f, 0.7f, 0.4f);

        var handleArea = NewRect("Handle Slide Area", rt);
        var handle = NewRect("Handle", handleArea);
        var handleImg = handle.gameObject.AddComponent<Image>();
        handleImg.color = Color.white;
        handle.sizeDelta = new Vector2(24, 0);

        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImg;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = value;
        slider.onValueChanged.AddListener(onChange);
        return slider;
    }

    /// VU meter: σειρά από μικρά τετράγωνα. Επιστρέφει τα Image ώστε να τα χρωματίζουμε.
    public static Image[] MakeVuMeter(Transform parent, Vector2 anchor, Vector2 pos, int count, Vector2 segSize, float gap)
    {
        var segs = new Image[count];
        float total = count * segSize.x + (count - 1) * gap;
        for (int i = 0; i < count; i++)
        {
            var rt = NewRect("VU " + i, parent);
            segs[i] = rt.gameObject.AddComponent<Image>();
            float x = pos.x - total * 0.5f + segSize.x * 0.5f + i * (segSize.x + gap);
            Place(rt, anchor, new Vector2(x, pos.y), segSize);
        }
        return segs;
    }

    /// Μπάρα (health/stamina) φτιαγμένη με πραγματικό Unity Slider (μόνο για ένδειξη, δεν πιάνεται με το ποντίκι).
    /// Επιστρέφει το "γέμισμα" – το αλλάζουμε με SetBar.
    public static RectTransform MakeBar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        var bg = NewRect("Bar Slider", parent);
        bg.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.6f);
        Place(bg, anchor, pos, size);

        var fillArea = NewRect("Fill Area", bg);
        var fill = NewRect("Fill", fillArea);
        fill.gameObject.AddComponent<Image>().color = color;

        var slider = bg.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = null;
        slider.targetGraphic = null;
        slider.transition = Selectable.Transition.None;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.interactable = false;
        slider.value = 1f;
        return fill;
    }

    public static void SetBar(RectTransform fill, float value01)
    {
        var slider = fill.GetComponentInParent<Slider>();
        if (slider != null) slider.value = Mathf.Clamp01(value01);
    }
}

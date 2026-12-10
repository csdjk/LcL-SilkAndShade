using System;
using UnityEngine;
using UnityEngine.UI;

internal sealed partial class WardrobePanel : IDisposable
{
#if UNITY_EDITOR
    // Optional editor panel. Calls are omitted when the extension is absent.
    partial void BuildEditorCreator();
    partial void LayoutEditorCreator(float width);
    partial void TickEditorCreator();
    partial void DisposeEditorCreator();
#endif

    readonly Camera camera;
    readonly StockingInteraction interaction;
    readonly Canvas original, controls;
    readonly GameObject oldLighting;
    readonly RectTransform root, panel, briefs, lighting, ambience, tools, bottom, glossLabel;
    readonly RectTransform styleViewport, styleContent, styleScrollRail, styleScrollThumb;
    readonly ScrollRect styleScroll;
    readonly Button allStyles, thighStyles;
    readonly Button undo, repair, unpin, poseButton, resetView, takePhoto, visibility;
    readonly RectTransform tooltip;
    readonly Image visibilityIcon, poseIcon;
    RectTransform hintAnchor;
    readonly Button[] tabs = new Button[4];
    readonly Button[] pins = new Button[4];
    readonly Image[] frames;
    readonly Text hint, title, notice, tooltipText;
    readonly Slider slider;
    readonly ViewerScreenshot screenshot;
    float noticeUntil;
    Vector2? windowPosition;
    int layoutWidth, layoutHeight;
    bool hidden, displayedTPose, thighHighOnly;
    const float WindowLeft = 22, WindowWidth = 422;
    const float StyleListTop = 100, StyleListWidth = 390, StyleFooter = 64, SheetBottomGap = 96;
    const float CompactSheetTop = 176;
    const float ToolSize = 52, ToolStep = 60;
    const float TabSize = 52, NavWidth = 4 * TabSize + 8;

    static readonly Color Ink = new Color32(38, 44, 62, 127);
    static readonly Color Surface = new Color32(13, 17, 27, 116);
    static readonly Color RailColor = new Color32(214, 224, 244, 100);
    static readonly Color ActiveSurface = new Color32(215, 226, 248, 55);
    static readonly Color Accent = new Color32(223, 232, 244, 255);
    static readonly Color Paper = new Color32(248, 248, 250, 255);
    static readonly Color ActiveIcon = new Color32(40, 42, 58, 255);
    static readonly Color InactiveToolbarIcon = new Color(1, 1, 1, .90f);
    static readonly Color Muted = new Color32(211, 220, 235, 255);
    static readonly Color PanelPaper = new Color32(29, 35, 50, 117);
    static readonly Color TextInk = new Color32(239, 241, 245, 255);
    const int RailRadius = 3;
    static Sprite rounded, circle, sliderRail;
    static Material glass;
    static Font uiFont;

    static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    static Sprite RoundSprite(int radius, bool sliced)
    {
        const int samples = 3;
        radius *= samples;
        int size = 2 * radius + 4 * samples;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Viewer UI shape";
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        float half = size * .5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var delta = new Vector2(Mathf.Max(0, Mathf.Abs(x + .5f - half) - half + radius),
                                    Mathf.Max(0, Mathf.Abs(y + .5f - half) - half + radius));
            float edge = radius + .5f - delta.magnitude;
            float opacity = Mathf.Clamp01(edge);
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * opacity));
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        var border = sliced ? Vector4.one * radius : Vector4.zero;
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f,
            100 * samples, 0, SpriteMeshType.FullRect, border);
    }

    static Image Fill(RectTransform rect, Color color, bool round = true)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        if (round)
        {
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
        }
        return image;
    }

    static Text Label(RectTransform rect, string value, int size = 19, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var label = rect.gameObject.AddComponent<Text>();
        label.font = uiFont;
        label.text = value;
        label.fontSize = size;
        label.alignment = align;
        label.color = TextInk;
        label.raycastTarget = false;
        return label;
    }

    static Button AddButton(Image image, Action click)
    {
        var button = image.gameObject.AddComponent<ViewerHintButton>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.highlightedColor = new Color32(248, 248, 250, 255);
        colors.pressedColor = new Color32(188, 193, 202, 255);
        colors.selectedColor = Color.white;
        colors.fadeDuration = .10f;
        button.colors = colors;
        button.onClick.AddListener(() => click());
        return button;
    }

    static Button ButtonAt(Transform parent, string name, float x, float y, float w, float h, Action click, bool showLabel = true)
    {
        var rect = Box(parent, name, x, y, w, h);
        var button = AddButton(Fill(rect, Surface), click);
        if (showLabel)
            Label(Box(rect, "Label", 0, 0, w, h), name);
        return button;
    }

    static void Select(Button button, bool selected)
    {
        button.image.color = selected ? ActiveSurface : Surface;
        var label = button.GetComponentInChildren<Text>();
        if (label) label.color = selected ? Accent : TextInk;
    }

    static Image Dot(RectTransform rect, Color color)
    {
        var dot = Fill(rect, color, false);
        dot.sprite = circle;
        return dot;
    }


    // ViewerHudIcons uses ten columns, ordered left to right from the top row.
    enum Glyph
    {
        Stocking, Hanger, Sun, Wind, Reset, Camera, Eye, EyeOff, Close, Grip,
        Pose, Play, Undo, Repair, Unpin, Volume, Muted, WindOff, Bloom, Outline,
        RimLight, Lock, Unlock
    }
    static Sprite[] glyphs;

    static Image Icon(Transform parent, Glyph glyph, float x, float y, float size, Color color)
    {
        if (glyphs == null || !glyphs[0])
        {
            var texture = Resources.Load<Texture2D>("Stockings/ViewerHudIcons");
            const int columns = 10;
            int edge = texture.width / columns;
            glyphs = new Sprite[(int)Glyph.Unlock + 1];
            for (int i = 0; i < glyphs.Length; i++)
            {
                int cellX = (i % columns) * edge, cellY = texture.height - (i / columns + 1) * edge;
                glyphs[i] = Sprite.Create(texture, new Rect(cellX, cellY, edge, edge), Vector2.one * .5f);
            }
        }
        var image = Fill(Box(parent, "Icon", x, y, size, size), color, false);
        image.sprite = glyphs[(int)glyph];
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    static void Plate(RectTransform rect, bool panel = false)
    {
        Fill(rect, panel ? PanelPaper : Ink).material = glass;
    }

    static Button Orb(Transform parent, string name, Glyph glyph, float x, float y, float size, Action apply, bool accent = false)
    {
        var outer = Dot(Box(parent, name, x, y, size, size),
            accent ? new Color32(230, 235, 246, 231) : Ink);
        outer.material = glass;
        Color glyphColor = accent ? new Color32(31, 33, 43, 255) : Color.white;
        Icon(outer.transform, glyph, size * .225f, size * .225f, size * .55f, glyphColor);
        return AddButton(outer, apply);
    }

    void ToolHint(Button button, Func<string> label) =>
        ((ViewerHintButton)button).BindHint(this, label);

    internal void ShowHint(RectTransform anchor, string text)
    {
        if (!tooltip) return;
        hintAnchor = anchor;
        tooltipText.text = text;
        float scale = controls.scaleFactor;
        Vector2 viewport = new Vector2(Screen.width, Screen.height) / scale;
        Vector2 center = RectTransformUtility.WorldToScreenPoint(null, anchor.TransformPoint(anchor.rect.center)) / scale;
        float width = Mathf.Clamp(tooltipText.preferredWidth + 22, 56, viewport.x - 12);
        const float height = 32, gap = 6;
        tooltip.sizeDelta = new Vector2(width, height);
        float top = viewport.y - center.y - anchor.rect.height * .5f;
        float y = top >= height + gap + 4 ? top - height - gap : top + anchor.rect.height + gap;
        tooltip.anchoredPosition = new Vector2(Mathf.Clamp(center.x - width * .5f, 6, viewport.x - width - 6),
            -Mathf.Clamp(y, 4, viewport.y - height - 4));
        tooltip.SetAsLastSibling();
        tooltip.gameObject.SetActive(true);
    }

    internal void HideHint(RectTransform anchor)
    {
        if (!tooltip || hintAnchor != anchor) return;
        hintAnchor = null;
        tooltip.gameObject.SetActive(false);
    }

    static void SetIconState(Button button, Image image, bool selected)
    {
        button.image.color = selected ? Paper : Ink;
        image.color = selected ? ActiveIcon : Paper;
    }

    Text Heading(RectTransform sheet, string name)
    {
        var header = Box(sheet, "Drag header", 1, 1, WindowWidth - 2, 50);
        Fill(header, Color.clear, false);
        header.gameObject.AddComponent<ViewerWindowDrag>().Bind(sheet, root, MoveWindow);
        Icon(sheet, Glyph.Grip, 331, 16, 19, Muted);
        var close = ButtonAt(sheet, "关闭", 362, 2, 50, 48, () => TogglePanel(sheet), false);
        Icon(close.transform, Glyph.Close, 15, 14, 20, Paper);
        ToolHint(close, () => "关闭");
        var heading = Label(Box(sheet, "Title", 17, 2, 312, 47), name, 22, TextAnchor.MiddleLeft);
        heading.color = Paper;
        return heading;
    }

    static Slider Track(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = Box(parent, name, x, y, w, h);
        Fill(rect, Color.clear, false);
        const float inset = 11f, handleSize = 18f, thickness = RailRadius * 2;
        var travel = Box(rect, "Travel", inset, 0, w - inset * 2, h);
        var rail = Box(travel, "Rail", 0, 0, 0, thickness);
        var progress = Box(travel, "Progress extent", 0, 0, 0, 0);
        var fill = Box(progress, "Progress", 0, 0, 0, thickness);
        void DrawRail(RectTransform bar, Color color)
        {
            bar.anchorMin = new Vector2(0, .5f);
            bar.anchorMax = new Vector2(1, .5f);
            bar.pivot = new Vector2(.5f, .5f);
            bar.anchoredPosition = Vector2.zero;
            var image = Fill(bar, color, false);
            image.sprite = sliderRail;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
        }
        DrawRail(rail, RailColor);
        DrawRail(fill, Accent);
        // Slider sizes the progress extent and positions the handle. The two
        // rails share a fixed height and retain their radius as their width changes.
        var knob = Box(travel, "Handle", 0, 0, handleSize, handleSize - h);
        knob.anchorMax = new Vector2(0, 1);
        knob.pivot = Vector2.one * .5f;
        var graphic = Dot(knob, Paper);
        var control = rect.gameObject.AddComponent<Slider>();
        control.navigation = new Navigation { mode = Navigation.Mode.None };
        control.fillRect = progress;
        control.handleRect = knob;
        control.targetGraphic = graphic;
        return control;
    }

    void Level(Transform parent, string name, float y, float initial, Glyph on, Glyph off, Action<float> apply)
    {
        Label(Box(parent, name + " label", 18, y, 124, 54), name, 20, TextAnchor.MiddleLeft);
        var control = Track(parent, name + " level", 141, y, 190, 54);
        float saved = initial > 0 ? initial : .6f;
        var toggle = ButtonAt(parent, name + " toggle", 345, y + 2, 58, 50,
            () => control.value = control.value > 0 ? 0 : saved, false);
        var state = Icon(toggle.transform, on, 16, 11, 26, Paper);
        ToolHint(toggle, () => (control.value > 0 ? "关闭" : "恢复") + name);
        void UpdateLevel(float value)
        {
            if (value > 0) saved = value;
            state.sprite = glyphs[(int)(value > 0 ? on : off)];
            SetIconState(toggle, state, value > 0);
            apply(value);
        }
        control.SetValueWithoutNotify(initial);
        UpdateLevel(initial);
        control.onValueChanged.AddListener(UpdateLevel);
    }

    RectTransform Sheet(string name, float height)
    {
        var sheet = Box(root, name, 0, 0, WindowWidth, height);
        Plate(sheet, true);
        return sheet;
    }

    void TogglePanel(RectTransform selected)
    {
        bool open = !selected.gameObject.activeSelf;
        RectTransform[] sheets = { panel, briefs, lighting, ambience };
        for (int i = 0; i < sheets.Length; i++)
        {
            bool show = open && selected == sheets[i];
            if (show) PositionSheet(sheets[i]);
            sheets[i].gameObject.SetActive(show);
            var tab = tabs[i];
            tab.image.color = show ? ActiveSurface : Color.clear;
            tab.transform.Find("Icon").GetComponent<Image>().color = show ? Color.white : InactiveToolbarIcon;
            tab.transform.Find("Current").gameObject.SetActive(show);
        }
    }

    void BuildLighting(Transform previous, UnityEngine.Rendering.Universal.PlanerReflection reflection)
    {
        Heading(lighting, "光照");
        void CopySlider(string label, string source, int y, string suffix)
        {
            var originalControl = previous.Find(source).GetComponentInChildren<Slider>(true);
            Label(Box(lighting, label, 18, y, 133, 52), label, 20, TextAnchor.MiddleLeft);
            var control = Track(lighting, source, 145, y, 180, 52);
            var value = Label(Box(lighting, "Value", 328, y, 76, 52), "", 20);
            control.minValue = originalControl.minValue;
            control.maxValue = originalControl.maxValue;
            control.wholeNumbers = originalControl.wholeNumbers;
            string Format(float v)
            {
                if (source != "LightTime") return v.ToString("0") + suffix;
                int minutes = (720 + Mathf.RoundToInt(v * 720)) % 1440;
                return string.Format("{0:00}:{1:00}", minutes / 60, minutes % 60);
            }
            control.SetValueWithoutNotify(originalControl.value);
            value.text = Format(control.value);
            control.onValueChanged.AddListener(v =>
            {
                originalControl.value = v;
                value.text = Format(v);
            });
        }
        CopySlider("时间", "LightTime", 57, "");
        CopySlider("光线方向", "LightDir", 111, "°");
        if (reflection)
        {
            Label(Box(lighting, "Floor blur", 18, 165, 133, 52), "倒影模糊", 22, TextAnchor.MiddleLeft);
            var blur = Track(lighting, "Reflection blur", 145, 165, 180, 52);
            var value = Label(Box(lighting, "Value", 328, 165, 76, 52), "", 20);
            blur.maxValue = 12;
            blur.SetValueWithoutNotify(reflection.settings.blur);
            value.text = blur.value.ToString("0.0");
            blur.onValueChanged.AddListener(v =>
            {
                reflection.settings.blur = v;
                value.text = v.ToString("0.0");
            });
        }
        var toggles = previous.GetComponentsInChildren<Toggle>(true);
        void CopyToggle(string label, string source, Glyph icon, int x)
        {
            var old = Array.Find(toggles, t => t.transform.parent.name == source);
            if (!old) throw new InvalidOperationException("Missing lighting control: " + source);
            var button = ButtonAt(lighting, label, x, 224, 90, 50, () => old.isOn = !old.isOn, false);
            var image = Icon(button.transform, icon, 32, 12, 26, Paper);
            void Sync(bool enabled)
            {
                if (icon == Glyph.Lock) image.sprite = glyphs[(int)(enabled ? Glyph.Lock : Glyph.Unlock)];
                SetIconState(button, image, enabled);
            }
            button.onClick.AddListener(() => Sync(old.isOn));
            ToolHint(button, () => label + (old.isOn ? "  开" : "  关"));
            Sync(old.isOn);
        }
        CopyToggle("泛光", "Bloom", Glyph.Bloom, 18);
        CopyToggle("描边", "Outline", Glyph.Outline, 116);
        CopyToggle("边缘光", "Rim", Glyph.RimLight, 214);
        CopyToggle("锁定光线", "LockDir", Glyph.Lock, 312);
    }
    static readonly string[] Cuts = { "素色", "蕾丝", "缎纹", "菱格" };
    static readonly string[] Shades = { "紫罗兰", "黑色", "象牙白", "玫瑰粉", "酒红", "藏蓝", "浅紫", "薄荷绿" };
    static readonly Color32[] Palette =
    {
        new Color32(69,43,101,255), new Color32(32,28,42,255),
        new Color32(244,240,235,255), new Color32(224,147,163,255),
        new Color32(132,34,67,255), new Color32(29,54,102,255),
        new Color32(166,135,210,255), new Color32(107,188,177,255)
    };

    void BuildBriefs(Renderer lining)
    {
        var block = new MaterialPropertyBlock();
        var styles = new Button[Cuts.Length];
        var swatches = new Image[Palette.Length];
        int style = 0, shade = 0;
        Heading(briefs, "内裤");
        var colorName = Label(Box(briefs,"Color",18,182,380,42),"",22,TextAnchor.MiddleLeft);

        void Apply()
        {
            Color color = Palette[shade];
            Color trim = Color.Lerp(color,new Color(1,.89f,1),.56f);
            Color mesh = Color.clear, shadow = Color.black;
            // The translucent net, embroidered thread and shaded silk take
            // different dyes. A clear mesh selects the original single dye.
            switch (shade)
            {
                case 2: // Pearl ivory with cool shadows
                    mesh = new Color32(150,142,166,255);
                    shadow = new Color32(151,145,169,255);
                    trim = new Color32(255,249,233,255);
                    break;
                case 3: // Blush silk and rose mesh
                    mesh = new Color32(145,64,91,255);
                    shadow = new Color32(135,62,90,255);
                    trim = new Color32(255,207,209,255);
                    break;
                case 5: // Ink blue with blue-grey embroidery
                    mesh = new Color32(12,26,57,255);
                    shadow = new Color32(10,21,47,255);
                    trim = new Color32(117,158,207,255);
                    break;
            }
            block.SetVector("_MeshDye",mesh.linear);
            block.SetVector("_ShadowDye",shadow.linear);
            block.SetFloat("_BriefStyle",style);
            block.SetVector("_BriefColor",color.linear);
            block.SetVector("_TrimColor",trim.linear);
            lining.SetPropertyBlock(block);
            colorName.text = Shades[shade];
            for (int i=0;i<styles.Length;i++)
                Select(styles[i], i == style);
            for (int i=0;i<swatches.Length;i++)
                swatches[i].gameObject.SetActive(i == shade);
        }

        for (int i=0;i<styles.Length;i++)
        {
            int index = i;
            var button = ButtonAt(briefs,Cuts[i],18+i%2*196,58+i/2*61,188,53,()=>{
                style = index;
                Apply();
            });
            styles[i] = button;
        }
        for (int i=0;i<swatches.Length;i++)
        {
            int index = i;
            var button = ButtonAt(briefs,Shades[i],18+i%4*98,228+i/4*60,90,52,()=>{
                shade = index;
                Apply();
            }, false);
            button.image.color = Color.clear;
            var chip = Fill(Box(button.transform,"Swatch",4,4,82,44),Palette[i]);
            chip.raycastTarget = false;
            swatches[i] = Dot(Box(chip.transform, "Selected color", 65, 6, 11, 11), Ink);
            swatches[i].raycastTarget = false;
            Dot(Box(swatches[i].transform, "Dot", 3, 3, 5, 5), Paper).raycastTarget = false;
        }
        Apply();
    }

    public WardrobePanel(Camera camera, StockingInteraction interaction, Renderer lining)
    {
        this.camera = camera;
        this.interaction = interaction;
        if (!uiFont) uiFont = Resources.Load<Font>("Stockings/KeqingUI");
        if (!rounded) rounded = RoundSprite(12, true);
        if (!sliderRail) sliderRail = RoundSprite(RailRadius, true);
        if (!glass) glass = new Material(Resources.Load<Shader>("Stockings/ViewerGlass")) { name = "Viewer glass UI" };
        if (!circle) circle = RoundSprite(32, false);
        original = GameObject.Find("Canvas").GetComponent<Canvas>();
        oldLighting = original.transform.Find("Panel").gameObject;
        var reflection = UnityEngine.Object.FindObjectOfType<UnityEngine.Rendering.Universal.PlanerReflection>();
        controls = new GameObject("WardrobeCanvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)).GetComponent<Canvas>();
        controls.renderMode = RenderMode.ScreenSpaceOverlay;
        ViewerFrostFeature.Viewer = camera;
        ViewerFrostFeature.Overlay = controls;
        controls.pixelPerfect = true;
        controls.sortingOrder = original.sortingOrder + 1;
        root = Box(controls.transform, "Wardrobe", 0, 0, 0, 0);
        panel = Sheet("Styles", 543);
        briefs = Sheet("Briefs panel", 360);
        lighting = Sheet("Lighting", 290);
        ambience = Sheet("Ambience", 233);

        var navigation = Box(root, "Navigation", WindowLeft, 12, NavWidth, TabSize + 8);
        Plate(navigation);
        string[] labels = { "丝袜", "内裤", "光照", "环境" };
        RectTransform[] sheets = { panel, briefs, lighting, ambience };
        for (int i = 0; i < tabs.Length; i++)
        {
            RectTransform sheet = sheets[i];
            string name = labels[i];
            var tab = ButtonAt(navigation, name, 4 + i * TabSize, 4, TabSize, TabSize, () => TogglePanel(sheet), false);
            ToolHint(tab, () => name);
            tabs[i] = tab;
            tab.image.color = Color.clear;
            Icon(tab.transform, (Glyph)i, 13, 10, 26, InactiveToolbarIcon);
            var marker = Fill(Box(tab.transform, "Current", 18, 43, 16, 2.5f), Accent, false);
            marker.raycastTarget = false;
            marker.gameObject.SetActive(false);
            sheet.gameObject.SetActive(false);
        }

        BuildBriefs(lining);
        BuildLighting(oldLighting.transform, reflection);
        oldLighting.SetActive(false);
        Heading(ambience, "环境");
        Level(ambience, "背景音乐", 56, interaction.audio.Music, Glyph.Volume, Glyph.Muted, v => interaction.audio.Music = v);
        Level(ambience, "织物音效", 111, interaction.audio.Effects, Glyph.Volume, Glyph.Muted, v => interaction.audio.Effects = v);
        Level(ambience, "微风", 166, interaction.body.skirt.Wind, Glyph.Wind, Glyph.WindOff, v => interaction.body.skirt.Wind = v);

        title = Heading(panel, "");
        var wardrobe = interaction.wardrobe;
        frames = new Image[wardrobe.styles.Length];
        int hemCount = 0;
        foreach (var style in wardrobe.styles)
            if (style.HasHem) hemCount++;
        allStyles = ButtonAt(panel, "全部", 16, 56, 116, 34, () => FilterStyles(false));
        thighStyles = ButtonAt(panel, "过膝", 140, 56, 116, 34, () => FilterStyles(true));
        allStyles.GetComponentInChildren<Text>().text = "全部 " + frames.Length;
        thighStyles.GetComponentInChildren<Text>().text = "过膝 " + hemCount;
        thighStyles.interactable = hemCount > 0;

        styleViewport = Box(panel, "Styles viewport", 16, StyleListTop, StyleListWidth, 320);
        Fill(styleViewport, Color.clear, false);
        styleViewport.gameObject.AddComponent<RectMask2D>();
        styleContent = Box(styleViewport, "Styles content", 0, 0, StyleListWidth, 320);
        styleScroll = styleViewport.gameObject.AddComponent<ScrollRect>();
        styleScroll.viewport = styleViewport;
        styleScroll.content = styleContent;
        styleScroll.horizontal = false;
        styleScroll.vertical = true;
        styleScroll.movementType = ScrollRect.MovementType.Clamped;
        styleScroll.scrollSensitivity = 34;
        styleScroll.inertia = true;
        styleScrollRail = Box(panel, "Styles scroll hint", 410, StyleListTop, 3, 320);
        Fill(styleScrollRail, new Color32(211, 220, 235, 40)).raycastTarget = false;
        styleScrollThumb = Box(styleScrollRail, "Position", 0, 0, 3, 40);
        Fill(styleScrollThumb, new Color32(223, 232, 244, 160)).raycastTarget = false;
        styleScroll.onValueChanged.AddListener(_ => UpdateStyleScrollHint());
        for (int i = 0; i < frames.Length; i++)
        {
            int index = i;
            var style = wardrobe.styles[i];
            var rect = Box(styleContent, style.title, i % 3 * 131, i / 3 * 107, 126, 101);
            frames[i] = Fill(rect, Surface);
            AddButton(frames[i], () =>
            {
                interaction.SelectStyle(index);
                Refresh();
            });
            var preview = Box(rect, "Preview", 5, 5, 116, 66).gameObject.AddComponent<RawImage>();
            preview.texture = style.preview;
            preview.enabled = style.preview;
            preview.raycastTarget = false;
            Label(Box(rect, "Name", 3, 70, 120, 28), style.title, 18);
        }
        glossLabel = Box(panel, "Gloss", 18, 488, 86, 44);
        Label(glossLabel, "光泽", 22, TextAnchor.MiddleLeft);
        slider = Track(panel, "Sheen", 108, 488, 295, 44);
        slider.onValueChanged.AddListener(wardrobe.SetGloss);

        bottom = Box(root, "Actions", 18, 0, 0, 0);
        undo = Orb(bottom, "撤销", Glyph.Undo, 0, 0, ToolSize, interaction.Undo);
        repair = Orb(bottom, "修复丝袜", Glyph.Repair, ToolStep, 0, ToolSize, interaction.Repair);
        unpin = Orb(bottom, "全部解锁", Glyph.Unpin, 2 * ToolStep, 0, ToolSize, interaction.ReleaseAll);
        ToolHint(undo, () => "撤销  Ctrl+z");
        ToolHint(repair, () => "修复丝袜");
        ToolHint(unpin, () => "全部解锁");
        hint = Label(Box(bottom, "Pin hint", 0, -48, 384, 42), "按 F 固定裙摆", 21, TextAnchor.MiddleLeft);
        hint.color = Paper;
        hint.gameObject.AddComponent<Outline>().effectDistance = new Vector2(1, -1);
        for (int i = 0; i < pins.Length; i++)
        {
            int index = i;
            pins[i] = Orb(root, "解开固定点", Glyph.Close, 0, 0, 40, () => interaction.ReleasePin(index));
            ToolHint(pins[i], () => "解开固定点");
        }

        tools = Box(root, "Tools", 0, 20, 3 * ToolStep + ToolSize, ToolSize);
        var viewer = camera.GetComponent<CameraController>();
        poseButton = Orb(tools, "T Pose", Glyph.Pose, 0, 0, ToolSize, viewer.ToggleTPose);
        poseIcon = poseButton.transform.Find("Icon").GetComponent<Image>();
        resetView = Orb(tools, "归位", Glyph.Reset, ToolStep, 0, ToolSize, viewer.ResetView);
        takePhoto = Orb(tools, "截图", Glyph.Camera, 2 * ToolStep, 0, ToolSize, Capture, true);
        visibility = Orb(tools, "隐藏界面", Glyph.EyeOff, 3 * ToolStep, 0, ToolSize, ToggleVisibility);
        visibilityIcon = visibility.transform.Find("Icon").GetComponent<Image>();

        tooltip = Box(controls.transform, "Button hint", 0, 0, 100, 32);
        Fill(tooltip, new Color32(29, 34, 48, 244)).raycastTarget = false;
        tooltipText = Label(Box(tooltip, "Text", 0, 0, 0, 0), "", 17);
        tooltipText.rectTransform.anchorMin = Vector2.zero;
        tooltipText.rectTransform.anchorMax = Vector2.one;
        tooltipText.color = Paper;
        tooltip.gameObject.SetActive(false);
        ToolHint(poseButton, () => interaction.body.ShowingTPose ? "恢复动作" : "关闭动作  T Pose");
        ToolHint(resetView, () => "归位");
        ToolHint(takePhoto, () => "截图  P");
        ToolHint(visibility, () => hidden ? "显示界面  H" : "隐藏界面  H");
        screenshot = controls.gameObject.AddComponent<ViewerScreenshot>();
        var note = Box(controls.transform, "Screenshot status", 0, 0, 244, 46);
        Plate(note);
        note.GetComponent<Image>().raycastTarget = false;
        notice = Label(Box(note, "Message", 0, 0, 244, 46), "", 22);
        notice.color = Paper;
        note.gameObject.SetActive(false);
#if UNITY_EDITOR
        BuildEditorCreator();
#endif
        Refresh();
        Tick();
    }

    public void Capture()
    {
        screenshot.Save(controls, interaction, saved =>
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            notice.text = saved ? "已发起下载" : "截图失败";
#else
            notice.text = saved ? "截图已保存" : "截图失败";
#endif
            noticeUntil = Time.unscaledTime + 2.7f;
        });
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void LcLCreatorLinksVisible(int visible);
#endif

    public void ToggleVisibility()
    {
        hidden = !hidden;
#if UNITY_WEBGL && !UNITY_EDITOR
        LcLCreatorLinksVisible(hidden ? 0 : 1);
#endif
        root.gameObject.SetActive(!hidden);
        tools.SetParent(hidden ? controls.transform : root, false);
        poseButton.gameObject.SetActive(!hidden);
        resetView.gameObject.SetActive(!hidden);
        takePhoto.gameObject.SetActive(!hidden);
        visibilityIcon.sprite = glyphs[(int)(hidden ? Glyph.Eye : Glyph.EyeOff)];
        tooltip.gameObject.SetActive(false);
        PlaceTools(Screen.width / controls.scaleFactor, Screen.height / controls.scaleFactor);
    }

    public void Refresh()
    {
        var w = interaction.wardrobe;
        title.text = w.Current.title;
        slider.SetValueWithoutNotify(w.Gloss);
        for (int i = 0; i < frames.Length; i++)
        {
            bool selected = i == w.Index;
            frames[i].color = selected ? ActiveSurface : Surface;
            frames[i].GetComponentInChildren<Text>(true).color = selected ? Accent : TextInk;
        }
    }

    void FilterStyles(bool hemOnly)
    {
        if (thighHighOnly == hemOnly) return;
        thighHighOnly = hemOnly;
        Vector2 position = panel.anchoredPosition;
        styleScroll.StopMovement();
        styleContent.anchoredPosition = Vector2.zero;
        // Filtering is purely visual: never select a style or reload its tears.
        Layout();
        panel.anchoredPosition = ClampWindow(panel, position);
    }

    void UpdateStyleScrollHint()
    {
        float view = styleViewport.rect.height;
        float content = styleContent.rect.height;
        float range = Mathf.Max(0, content - view);
        bool scrollable = range > .5f;
        styleScrollRail.gameObject.SetActive(scrollable);
        if (!scrollable) return;
        float thumb = Mathf.Clamp(view * view / Mathf.Max(content, 1), 24, view);
        styleScrollThumb.sizeDelta = new Vector2(3, thumb);
        float progress = Mathf.Clamp01(styleContent.anchoredPosition.y / range);
        styleScrollThumb.anchoredPosition = new Vector2(0, -(view - thumb) * progress);
    }

    void Layout()
    {
        layoutWidth = Screen.width;
        layoutHeight = Screen.height;
        // On a portrait high-DPI phone the backing buffer can be much taller
        // than the CSS viewport. Size the controls against its width as well.
        float heightScale = Screen.height / 895f;
        if (Screen.width >= Screen.height) heightScale = Mathf.Clamp(heightScale, .55f, 1.20f);
        float pixels = Mathf.Min(heightScale, Screen.width / 456f);
        // Keep a row, the fixed footer and the tools reachable on short landscape views.
        pixels = Mathf.Min(pixels, Screen.height / 516f);
        if (tooltip) tooltip.gameObject.SetActive(false);
        if (!Mathf.Approximately(controls.scaleFactor, pixels)) controls.scaleFactor = pixels;
        float width = Screen.width / pixels;
        float height = Screen.height / pixels;
        bool compact = width < 748;
        bool drawer = width < 920;
        bool narrow = drawer;
        int columns = narrow ? 4 : 3;
        int cardWidth = narrow ? 94 : 126;
        int previewHeight = narrow ? 48 : 66;
        int captionY = previewHeight + 4;
        int stride = narrow ? 86 : 107;
        int count = 0;
        var styles = interaction.wardrobe.styles;
        for (int i = 0; i < frames.Length; i++)
            if (!thighHighOnly || styles[i].HasHem) count++;
        float gridHeight = Mathf.Max(0, Mathf.CeilToInt(count / (float)columns) * stride - 6);
        float listTop = compact ? CompactSheetTop : 76;
        float available = height - listTop - SheetBottomGap - StyleListTop - StyleFooter;
        float listHeight = Mathf.Clamp(gridHeight, 48, Mathf.Max(48, available));
        float oldRange = Mathf.Max(0, styleContent.rect.height - styleViewport.rect.height);
        float scroll = oldRange > 0 ? Mathf.Clamp01(styleContent.anchoredPosition.y / oldRange) : 0;
        float contentHeight = Mathf.Max(listHeight, gridHeight);
        styleScroll.StopMovement();
        styleViewport.sizeDelta = new Vector2(StyleListWidth, listHeight);
        styleContent.sizeDelta = new Vector2(StyleListWidth, contentHeight);
        styleContent.anchoredPosition = new Vector2(0, scroll * (contentHeight - listHeight));
        styleScrollRail.sizeDelta = new Vector2(3, listHeight);
        float glossY = StyleListTop + listHeight + 10;
        panel.sizeDelta = new Vector2(WindowWidth, glossY + 54);
        glossLabel.anchoredPosition = new Vector2(18, -glossY);
        ((RectTransform)slider.transform).anchoredPosition = new Vector2(108, -glossY);
        Select(allStyles, !thighHighOnly);
        Select(thighStyles, thighHighOnly);
        int visible = 0;
        for (int i = 0; i < frames.Length; i++)
        {
            bool show = !thighHighOnly || styles[i].HasHem;
            frames[i].gameObject.SetActive(show);
            if (!show) continue;
            var card = frames[i].rectTransform;
            card.anchoredPosition = new Vector2(visible % columns * (narrow ? 98 : 131), -(visible / columns) * stride);
            visible++;
            card.sizeDelta = new Vector2(cardWidth, stride - 6);
            var preview = card.Find("Preview").GetComponent<RawImage>();
            preview.rectTransform.sizeDelta = new Vector2(cardWidth - 10, previewHeight);
            // A missing asset leaves its preview empty, never a substitute garment.
            preview.enabled = preview.texture && preview.texture.width > 0 && preview.texture.height > 0;
            if (preview.enabled)
            {
                float visibleWidth = (cardWidth - 10f) * preview.texture.height / (previewHeight * preview.texture.width);
                visibleWidth = Mathf.Min(1, visibleWidth);
                preview.uvRect = new Rect((1 - visibleWidth) * .5f, 0, visibleWidth, 1);
            }
            var caption = card.Find("Name").GetComponent<Text>();
            caption.rectTransform.anchoredPosition = new Vector2(3, -captionY);
            caption.rectTransform.sizeDelta = new Vector2(cardWidth - 6, 28);
            caption.resizeTextForBestFit = true;
            caption.resizeTextMinSize = 12;
            caption.resizeTextMaxSize = narrow ? 16 : 18;
            caption.fontSize = narrow ? 16 : 18;
        }
        UpdateStyleScrollHint();
        PositionSheet(panel);
        PositionSheet(briefs);
        PositionSheet(lighting);
        PositionSheet(ambience);
        PlaceTools(width, height);
#if UNITY_EDITOR
        LayoutEditorCreator(width);
#endif
        bottom.anchoredPosition = new Vector2(WindowLeft, compact ? -80 : 78 - height);
        hint.rectTransform.anchoredPosition = new Vector2(0, compact ? -47 : 48);
        ((RectTransform)notice.transform.parent).anchoredPosition = new Vector2((width - 244) * .5f, 167 - height);
    }

    void PositionSheet(RectTransform sheet)
    {
        float scale = controls.scaleFactor;
        float height = Screen.height / scale;
        bool drawer = Screen.width / scale < 920;
        var home = new Vector2(WindowLeft, drawer ? sheet.rect.height + 96 - height : -76);
        sheet.anchoredPosition = ClampWindow(sheet, windowPosition ?? home);
    }

    void MoveWindow(RectTransform sheet, Vector2 position)
    {
        sheet.anchoredPosition = ClampWindow(sheet, position);
        windowPosition = sheet.anchoredPosition;
    }

    Vector2 ClampWindow(RectTransform sheet, Vector2 position)
    {
        const float inset = 8;
        Vector2 viewport = new Vector2(Screen.width, Screen.height) / controls.scaleFactor;
        Vector2 limit = Vector2.Max(Vector2.one * inset, viewport - sheet.rect.size - Vector2.one * inset);
        if (sheet == panel)
            limit.y = Mathf.Max(inset, viewport.y - sheet.rect.height - SheetBottomGap);
        float x = Mathf.Clamp(position.x, inset, limit.x);
        // Leave the tabs reachable when a sheet is dragged into their column.
        float top = x < WindowLeft + NavWidth && x + sheet.rect.width > WindowLeft ? Mathf.Min(76, limit.y) : inset;
        // Compact screens put Undo and pin hints below the tabs.
        if (sheet == panel && viewport.x < 748) top = Mathf.Min(CompactSheetTop, limit.y);
        return new Vector2(x, -Mathf.Clamp(-position.y, top, limit.y));
    }

    void PlaceTools(float width, float height)
    {
        float toolsWidth = hidden ? ToolSize : 3 * ToolStep + ToolSize;
        tools.sizeDelta = new Vector2(toolsWidth, ToolSize);
        ((RectTransform)visibility.transform).anchoredPosition = new Vector2(hidden ? 0 : 3 * ToolStep, 0);
        // Wide layouts keep the HTML fullscreen control at the lower right.
        float inset = Mathf.Clamp(width - 650, 22, 72);
        tools.anchoredPosition = new Vector2(width - toolsWidth - inset, 78 - height);
    }

    public void Tick()
    {
        if (layoutWidth != Screen.width || layoutHeight != Screen.height) Layout();
        notice.transform.parent.gameObject.SetActive(Time.unscaledTime < noticeUntil);
        if (hidden) return;
#if UNITY_EDITOR
        TickEditorCreator();
#endif
        bool posing = interaction.body.ShowingTPose;
        if (displayedTPose != posing)
        {
            displayedTPose = posing;
            poseIcon.sprite = glyphs[(int)(posing ? Glyph.Play : Glyph.Pose)];
            SetIconState(poseButton, poseIcon, posing);
        }
        bool damaged = interaction.Count > 0;
        undo.gameObject.SetActive(damaged);
        repair.gameObject.SetActive(damaged);
        var skirt = interaction.body.skirt;
        unpin.gameObject.SetActive(!interaction.body.ShowingTPose && skirt.Count > 0);
        ((RectTransform)unpin.transform).anchoredPosition = new Vector2(damaged ? 2 * ToolStep : 0, 0);
        string instruction = interaction.body.CanPin ? "按 F 固定裙摆" : skirt.Held ? "请先解开一个固定点" : "";
        if (hint.text != instruction) hint.text = instruction;
        hint.gameObject.SetActive(instruction.Length > 0);
        for (int i = 0; i < pins.Length; i++)
        {
            bool show = !interaction.body.ShowingTPose && i < skirt.Count;
            Vector3 point = show ? camera.WorldToScreenPoint(skirt.PinWorld(i)) : Vector3.zero;
            show = show && point.z > 0 && point.x >= 0 && point.x <= Screen.width && point.y >= 0 && point.y <= Screen.height;
            pins[i].gameObject.SetActive(show);
            if (show)
                ((RectTransform)pins[i].transform).anchoredPosition =
                    new Vector2(point.x, point.y - Screen.height) / controls.scaleFactor + new Vector2(-20, 20);
        }
    }

    public void Dispose()
    {
#if UNITY_EDITOR
        DisposeEditorCreator();
#endif
        if (oldLighting) oldLighting.SetActive(true);
        if (ViewerFrostFeature.Overlay == controls)
        {
            ViewerFrostFeature.Viewer = null;
            ViewerFrostFeature.Overlay = null;
        }
        if (controls) UnityEngine.Object.Destroy(controls.gameObject);
        if (glass) UnityEngine.Object.Destroy(glass);
        glass = null;
    }
}

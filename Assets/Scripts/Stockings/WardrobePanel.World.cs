using UnityEngine;
using UnityEngine.UI;

internal sealed partial class WardrobePanel
{
    ViewerWorld world;
    RectTransform worldBar, tideLighting, tideScene;
    Button originalWorld, tideWorld;
    CharacterRosterPanel tideRoster;
    readonly Slider[] tideValues = new Slider[8];
    readonly Button[] skies = new Button[3];
    int skyIndex;
    Toggle tideOutline;
    System.Action updateTheme;
    static readonly Color TidePanel = new Color32(11, 32, 55, 242);
    static readonly Color TideSurface = new Color32(34, 80, 115, 170);
    static readonly Color TideActive = new Color32(25, 105, 148, 244);
    static readonly Color TideEdge = new Color32(134, 218, 249, 102);
    static readonly Color TideMuted = new Color32(197, 223, 244, 255);
    static readonly Color SeaGlass = new Color32(13, 38, 65, 191);
    static readonly Color Foam = new Color32(159, 234, 255, 255);
    bool InTide => world && world.Active;

    Color Highlight => InTide ? Foam : ActiveIcon;
    Color Tile => InTide ? TideSurface : Surface;

    // Bind static decoration once. Interactive states read the current palette
    // when selected, instead of traversing the canvas every frame.
    void Theme(Graphic graphic, Color tide)
    {
        Color originalColor = graphic.color;
        updateTheme += () => graphic.color = InTide ? tide : originalColor;
    }

    void BuildWorlds(CameraController viewer)
    {
        // Standalone recordings and wallpaper builds can contain Main alone.
        if (!Application.CanStreamedLevelBeLoaded(ViewerWorld.Catalog[0].scene)) return;
        world = controls.gameObject.AddComponent<ViewerWorld>();
        world.Bind(this, viewer, interaction);
        worldBar = Box(root, "Worlds", 0, 0, 116, 52);
        Button Tab(string title, string icon, float x, System.Action choose)
        {
            var button = ButtonAt(worldBar, title, x, 0, 52, 52, choose, false);
            ((AtelierShape)button.image).Shape(15);
            var inset = Fill(Box(button.transform, "Inset", 2, 2, 48, 48), new Color32(20, 17, 42, 245));
            ((AtelierShape)inset).Shape(13);
            inset.raycastTarget = false;
            var art = Fill(Box(button.transform, "App icon", 4, 4, 44, 44), Color.white);
            ((AtelierShape)art).Shape(11);
            art.sprite = Resources.Load<Sprite>("Stockings/WorldIcons/" + icon);
            if (!art.sprite) throw new System.InvalidOperationException("Missing world icon: " + icon);
            art.raycastTarget = false;
            ToolHint(button, () => title);
            return button;
        }
        originalWorld = Tab("原神", "Genshin", 0, () => world.Select(-1));
        tideWorld = Tab("鸣潮", "Wuwa", 64, world.EnterTide);
        tideRoster = new CharacterRosterPanel(this, root, viewer, world);
        tideRoster.SetVisible(false);
        tideLighting = TideSheet("光照", 0, "光线方向", "光照强度", "亮度", "边缘光");
        tideScene = TideSheet("场景", 4, "星云", "星光", "薄雾", "倒影");
        string[] names = { "星海", "极光", "晚霞" };
        for (int i = 0; i < skies.Length; i++)
        {
            int preset = i;
            var button = skies[i] = ButtonAt(tideScene, names[i], 22 + i * 128, 80, 121, 40,
                () => ChooseSky(preset), false);
            Dot(Box(button.transform, "Sky", 10, 13, 14, 14), SkyColors[i].swatch).raycastTarget = false;
            Fit(Label(Box(button.transform, "Name", 26, 0, 90, 40), names[i], 17), 17);
        }
        Theme(panel.GetComponent<Image>(), TidePanel);
        Theme(rainSheet.GetComponent<Image>(), TidePanel);
        Theme(ambience.GetComponent<Image>(), TidePanel);
        Theme(languageMenu.GetComponent<Image>(), TidePanel);
        Theme(tooltip.GetComponent<Image>(), TidePanel);
        Theme(gesturing.GetComponentInChildren<Text>(true), TideMuted);
        Theme(styleScrollThumb.GetComponent<Image>(), Foam);
        Theme(glossValue, Foam);
        Theme(undo.image, SeaGlass);
        Theme(repair.image, SeaGlass);
        Theme(takePhoto.transform.Find("Icon").GetComponent<Image>(), Foam);
        Theme(dockGlass.Find("Edge").GetComponent<Image>(), TideEdge);
        Theme(navGlass.Find("Edge").GetComponent<Image>(), TideEdge);
        StyleWorld();
    }

    // RGB multipliers only affect the sky and water. Actor lights have their
    // own controls, independent of the scene palette.
    static readonly (Color sky, Color haze, Color glow, Color swatch)[] SkyColors = {
        (new Color(.67f,.87f,1.17f), new Color(.54f,.78f,.95f), new Color(.024f,.082f,.118f), new Color32(122,189,255,255)),
        (new Color(.51f,1.23f,1.34f), new Color(.38f,1.05f,.83f), new Color(.028f,.28f,.143f), new Color32(103,245,204,255)),
        (new Color(1.80f,.65f,1.02f), new Color(1.55f,.56f,.38f), new Color(.135f,.065f,.075f), new Color32(255,171,136,255))
    };

    void ChooseSky(int index)
    {
        skyIndex = index;
        for (int i = 0; i < skies.Length; i++) Select(skies[i], i == index);
        ApplyTide();
    }

    RectTransform TideSheet(string titleKey, int start, params string[] names)
    {
        float top = start == 0 ? 78 : 128;
        float height = top + 48 * names.Length + (start == 0 ? 50 : 0) + 66;
        var sheet = Sheet("Tide " + titleKey, height);
        sheet.GetComponent<Image>().color = TidePanel;
        Heading(sheet, titleKey);
        for (int i = 0; i < names.Length; i++)
        {
            int index = start + i;
            float y = top + i * 48;
            Label(Box(sheet, "Label", 22, y, 112, 44), names[i], 18, TextAnchor.MiddleLeft);
            var value = Label(Box(sheet, "Value", 334, y, 66, 44), "", 17, TextAnchor.MiddleRight);
            value.color = Foam;
            var control = tideValues[index] = Track(sheet, names[i], 136, y, 196, 44);
            control.minValue = index == 0 ? -180 : index == 2 ? 40 : 0;
            control.maxValue = index == 0 ? 180 : index == 7 ? 138 : 200;
            control.wholeNumbers = true;
            control.SetValueWithoutNotify(index == 0 ? 0 : 100);
            string suffix = index == 0 ? "°" : "%";
            value.text = control.value + suffix;
            control.onValueChanged.AddListener(v =>
            {
                value.text = v + suffix;
                if (InTide) ApplyTide();
            });
        }
        if (start == 0)
        {
            var row = Box(sheet, "描边", 22, top + names.Length * 48, 378, 44);
            var back = Fill(row, TideSurface);
            tideOutline = row.gameObject.AddComponent<Toggle>();
            tideOutline.targetGraphic = back;
            tideOutline.transition = Selectable.Transition.None;
            tideOutline.navigation = new Navigation { mode = Navigation.Mode.None };
            Icon(row, Glyph.Outline, 12, 11, 22, Foam);
            Label(Box(row, "Label", 44, 0, 250, 44), "描边", 18, TextAnchor.MiddleLeft);
            var track = Dot(Box(row, "Track", 326, 10, 40, 24), SeaGlass);
            Ring(track.transform, "Edge", 0, 0, 40, 24, TideEdge);
            var knob = Dot(Box(track.transform, "Knob", 3, 3, 18, 18), TideMuted);
            tideOutline.SetIsOnWithoutNotify(true);
            ApplySwitch(track, knob, true, true);
            tideOutline.onValueChanged.AddListener(on =>
            {
                ApplySwitch(track, knob, on, true);
                if (InTide) ApplyTide();
            });
        }
        var reset = ButtonAt(sheet, "恢复默认", 22, height - 56, 378, 38, () =>
        {
            for (int i = start; i < start + names.Length; i++) tideValues[i].value = i == 0 ? 0 : 100;
            if (sheet == tideScene) ChooseSky(0);
            else tideOutline.isOn = true;
        });
        reset.image.color = TideSurface;
        sheet.gameObject.SetActive(false);
        return sheet;
    }

    void ApplyTide()
    {
        float Factor(int i) => tideValues[i].value * .01f;
        world.SetLight(tideValues[0].value, Factor(1), Factor(2), Factor(3), tideOutline.isOn);
        var palette = SkyColors[skyIndex];
        world.SetSky(palette.sky, palette.haze, palette.glow,
            Factor(4) * 1.23f, Factor(5) * 1.35f, Factor(6) * .84f, Factor(7));
    }

    void LayoutWorlds(float width, float height)
    {
        if (!world) return;
        worldBar.anchoredPosition = portraitMode ? new Vector2(16, -96) : new Vector2(margin + 244, -29);
        tideRoster.Layout(width, portraitMode, height);
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void LcLViewerTide(int active);
#endif

    void StyleWorld()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        LcLViewerTide(InTide ? 1 : 0);
#endif
        updateTheme?.Invoke();
        var inactive = new Color32(213, 206, 244, 80);
        originalWorld.image.color = InTide ? (Color)inactive : Accent;
        tideWorld.image.color = InTide ? Foam : (Color)inactive;
        dockGlass.GetComponent<Image>().color = navGlass.GetComponent<Image>().color = InTide ? SeaGlass : Ink;
        takePhoto.image.color = InTide ? TideActive : ActiveSurface;
        for (int i = 0; i < tabs.Length; i++)
            medallions[i].color = InTide ? new Color32(34, 86, 127, 175) : new Color32(76, 31, 164, 153);
        ((Image)tabIcons[1]).sprite = glyphs[(int)(InTide ? Glyph.Spark : Glyph.Hanger)];
        navText[1].text = T(InTide ? "场  景" : "内  装");
        glass.SetVector("_HoverTint", InTide ? new Vector4(.06f,.37f,.64f) : new Vector4(.29f,.093f,.76f));
        glass.SetVector("_RimLow", InTide ? new Vector4(.19f,.60f,.86f) : new Vector4(.55f,.28f,1));
        glass.SetVector("_RimHigh", InTide ? new Vector4(.53f,.96f,1) : new Vector4(1,.72f,.37f));
    }

    internal void WorldLoading(bool loading)
    {
        originalWorld.interactable = tideWorld.interactable = !loading;
        (InTide ? tideRoster : roster).SetLoading(loading);
    }

    internal void WorldFailed()
    {
        noticeKey = "加载失败，请重试";
        notice.text = T(noticeKey);
        noticeUntil = Time.unscaledTime + 3;
    }

    internal void ShowWorld(ViewerWorld.Entry? entry, Camera activeCamera)
    {
        CloseLanguageMenu();
        if (openSheet) TogglePanel(openSheet);
        foreach (var sheet in sheets) sheet.gameObject.SetActive(false);
        rainSheet.gameObject.SetActive(false);
        windowPosition = null;
        ViewerFrostFeature.Viewer = activeCamera;
        tooltip.gameObject.SetActive(false);
        roster.SetVisible(!InTide);
        tideRoster.SetVisible(InTide);
        sheets[1] = InTide ? tideScene : briefs;
        sheets[2] = InTide ? tideLighting : lighting;
        StyleWorld();
        if (!entry.HasValue)
        {
            SetCharacter(camera.GetComponent<CameraController>().CurrentCharacter, alternate, exhibit);
            return;
        }

        var actor = entry.Value;
        tideRoster.SetSelected(actor.id);
        actorLabel = actor.label;
        character.text = T(actorLabel);
        roman.text = actor.latin;
        sigil.color = nameAccent.color = roman.color = wordmark.color = CharacterRosterPanel.Theme(actor.id);
        identity.GetComponent<WardrobeReveal>().Show(true, false);
        tabs[0].gameObject.SetActive(true);
        Refresh();
        tabs[1].gameObject.SetActive(true);
        windRow.gameObject.SetActive(true);
        ambience.sizeDelta = new Vector2(WindowWidth, 282);
        world.Outfit.Wind = interaction.body.skirt.Wind;
        foreach (var row in new[] { bottom, outfitRow, hairRow }) row.gameObject.SetActive(false);
        foreach (var pin in pins) pin.gameObject.SetActive(false);
        rainToggle.gameObject.SetActive(true);
        ApplyRain(rainToggle.isOn);
        poseButton.gameObject.SetActive(!hidden);
        displayedTPose = Paused;
        poseIcon.sprite = glyphs[(int)(Paused ? Glyph.Play : Glyph.Pause)];
        SetIconState(poseButton, poseIcon, Paused);
        gesturing.gameObject.SetActive(true);
        ChooseSky(skyIndex);
        Layout();
        Tick();
    }
}

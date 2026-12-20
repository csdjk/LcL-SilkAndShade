using System;
using UnityEngine;
using UnityEngine.UI;

internal sealed partial class WardrobePanel
{
    readonly ViewerLanguage language = new ViewerLanguage();
    Action languageChanged;
    RectTransform languageButton, languageLayer, languageMenu;
    readonly Button[] languageOptions = new Button[ViewerLanguage.Names.Length];
    const float OptionWidth = 160, OptionHeight = 44, OptionGap = 4, MenuPadding = 8;
    string actorLabel, noticeKey;

    string T(string source) => language.Text(source);

    static void Fit(Text label, int size)
    {
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = Mathf.Min(size, 12);
        label.fontSize = label.resizeTextMaxSize = size;
    }

    void BuildLanguageMenu()
    {
        var toggle = ButtonAt(root, "Language", 0, 0, 48, 44, () =>
        {
            languageLayer.SetAsLastSibling();
            languageLayer.gameObject.SetActive(true);
            languageMenu.GetComponent<WardrobeReveal>().Show(true, true);
        }, false);
        languageButton = toggle.image.rectTransform;
        ((AtelierShape)toggle.image).Shape(22, 0, true);
        toggle.image.color = Ink;
        Label(Box(languageButton, "Translate", 0, 0, 48, 44), "文A", 17);
        ToolHint(toggle, () => "语言");

        languageLayer = Box(root, "Language overlay", 0, 0, 0, 0);
        AddButton(Fill(languageLayer, Color.clear, false), CloseLanguageMenu);
        languageMenu = GlassCard(Box(languageLayer, "Languages", 0, 0, 0, 0), true);
        languageMenu.gameObject.AddComponent<WardrobeReveal>();
        for (int i = 0; i < ViewerLanguage.Names.Length; i++)
        {
            int index = i;
            var option = languageOptions[i] = ButtonAt(languageMenu, ViewerLanguage.Codes[i], 0, 0, OptionWidth, OptionHeight, () =>
            {
                language.Choose(index);
                ApplyLanguage();
                CloseLanguageMenu();
            }, false);
            Label(Box(option.transform, "Name", 14, 0, 116, 44), ViewerLanguage.Names[i], 18, TextAnchor.MiddleLeft);
            var check = Icon(option.transform, Glyph.Check, 125, 12, 20, Accent);
            languageChanged += () =>
            {
                bool current = language.Index == index;
                State(option.image, current, Color.clear);
                check.gameObject.SetActive(current);
            };
        }
        CloseLanguageMenu();
    }

    void CloseLanguageMenu() => languageLayer.gameObject.SetActive(false);

    void LayoutLanguageMenu(float width, float height)
    {
        float x = portraitMode ? 10 : margin + 245;
        float y = portraitMode ? 26 : 33;
        languageButton.anchoredPosition = new Vector2(x, -y);
        languageLayer.sizeDelta = new Vector2(width, height);
        int columns = portraitMode ? 1 : 2;
        int rows = (languageOptions.Length + columns - 1) / columns;
        float stepX = OptionWidth + OptionGap, stepY = OptionHeight + OptionGap;
        Frame(languageMenu, x, y + 52, 2 * MenuPadding + columns * stepX - OptionGap,
              2 * MenuPadding + rows * stepY - OptionGap);
        for (int i = 0; i < languageOptions.Length; i++)
            languageOptions[i].image.rectTransform.anchoredPosition = new Vector2(
                MenuPadding + i / rows * stepX, -MenuPadding - i % rows * stepY);
    }

    void ApplyLanguage()
    {
        languageChanged();
        character.text = T(actorLabel);
        roman.gameObject.SetActive(language.ShowRomanName);
        if (noticeKey != null) notice.text = T(noticeKey);
        tooltip.gameObject.SetActive(false);
        Refresh();
#if UNITY_WEBGL && !UNITY_EDITOR
        language.SyncWeb();
#endif
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;

internal sealed partial class WardrobePanel
{
    readonly ViewerLanguage language = new ViewerLanguage();
    Action languageChanged;
    RectTransform languageLayer, languageMenu;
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

    void OpenLanguageMenu()
    {
        if (openSheet) TogglePanel(openSheet);
        tooltip.gameObject.SetActive(false);
        languageLayer.SetAsLastSibling();
        languageLayer.gameObject.SetActive(true);
        languageMenu.GetComponent<WardrobeReveal>().Show(true, portraitMode);
    }

    void BuildLanguageMenu()
    {
        ToolHint(tabs[LanguageSlot], () => "语言");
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
            Theme(check, Foam);
            void RefreshOption()
            {
                bool current = language.Index == index;
                State(option.image, current, Color.clear);
                check.gameObject.SetActive(current);
            }
            languageChanged += RefreshOption;
            updateTheme += RefreshOption;
        }
        CloseLanguageMenu();
    }

    void CloseLanguageMenu() => languageLayer.gameObject.SetActive(false);

    void LayoutLanguageMenu(float width, float height)
    {
        languageLayer.sizeDelta = new Vector2(width, height);
        const int columns = 2;
        int rows = (languageOptions.Length + columns - 1) / columns;
        float stepX = OptionWidth + OptionGap, stepY = OptionHeight + OptionGap;
        float w = 2 * MenuPadding + columns * stepX - OptionGap;
        float h = 2 * MenuPadding + rows * stepY - OptionGap;
        var button = tabs[LanguageSlot].image.rectTransform;
        float scale = navigation.localScale.x;
        float x = portraitMode ? (width-w)/2 :
            navigation.anchoredPosition.x + navigation.rect.width * scale + 14;
        float center = -navigation.anchoredPosition.y + (button.rect.height/2-button.anchoredPosition.y)*scale;
        float y = portraitMode ? height-102-h : Mathf.Clamp(center-h/2, safeTop, height-h-16);
        Frame(languageMenu, x, y, w, h);
        for (int i = 0; i < languageOptions.Length; i++)
            languageOptions[i].image.rectTransform.anchoredPosition = new Vector2(
                MenuPadding + i / rows * stepX, -MenuPadding - i % rows * stepY);
    }

    void ApplyLanguage()
    {
        languageChanged();
        if (InTide) navText[1].text = T("场  景");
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

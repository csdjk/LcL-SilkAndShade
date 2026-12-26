using UnityEngine;
using UnityEngine.UI;

internal sealed partial class WardrobePanel
{
    RectTransform[] sheets;
    RectTransform openSheet, identity, brand, gesturing, backdrop, dockGlass, navGlass;
    Text roman, character, glossValue;
    Image sigil, nameAccent, wordmark;
    const int LanguageSlot = 4, TabCount = LanguageSlot + 1;
    readonly Text[] navText = new Text[TabCount];
    readonly Graphic[] tabIcons = new Graphic[TabCount];
    readonly Image[] chevrons = new Image[TabCount], medallions = new Image[TabCount];
    Toggle rainToggle;
    Image rainTrack, rainKnob;
    Text rainLabel;
    RectTransform rainSheet, rainSettings, hairRow, outfitRow;
    Button shortChoice, longChoice, blueChoice, whiteChoice;
    Footwear CurrentFootwear => alternate ? alternate.Stockings?.Footwear : interaction.Footwear;
    Image rainArrow;
    readonly Slider[] rainControls = new Slider[6];
    float rainRate = 1, rainOffset;
    static readonly int RainDrops = Shader.PropertyToID("_RainDrops");
    static readonly int RainSurface = Shader.PropertyToID("_RainSurface");
    bool portraitMode;
    float margin, safeTop;
    const float DockHeight = 61, BottomSpace = 102;

    static void Frame(RectTransform rect,float x,float y,float width,float height)
    {
        rect.anchoredPosition=new Vector2(x,-y);
        rect.sizeDelta=new Vector2(width,height);
    }

    static RectTransform Stretch(RectTransform rect,float inset=0)
    {
        rect.anchorMin=Vector2.zero;
        rect.anchorMax=Vector2.one;
        rect.offsetMin=Vector2.one*inset;
        rect.offsetMax=-Vector2.one*inset;
        return rect;
    }

    internal static Image Ring(Transform parent,string name,float x,float y,float w,float h,Color tint)
    {
        var edge=Fill(Box(parent,name,x,y,w,h),tint);
        ((AtelierShape)edge).Shape(999,1.4f);
        edge.raycastTarget=false;
        return edge;
    }

    internal static RectTransform GlassCard(RectTransform rect,bool panel=false)
    {
        var face=Fill(rect,panel?PanelPaper:Ink);
        ((AtelierShape)face).Shape(panel?20:999,0,true);
        var border=Fill(Stretch(Box(rect,"Edge",0,0,0,0)),new Color32(190,140,255,70));
        ((AtelierShape)border).Shape(panel?20:999,1.05f);
        border.raycastTarget=false;
        return rect;
    }

    internal static Image Star(Transform parent,float x,float y,float size,Color tint) =>
        Icon(parent,Glyph.Spark,x,y,size,tint);

    void BuildStage()
    {
        backdrop=Box(root,"Stage vignette",0,0,0,0);
        backdrop.gameObject.AddComponent<AtelierShade>().raycastTarget=false;
        brand=Box(root,"Signature",0,0,264,54);
        wordmark=Icon(brand,Glyph.Emblem,0,3,46,Accent);
        Label(Box(brand,"Wordmark",56,0,203,54),"S I L K   &   S H A D E",17,TextAnchor.MiddleLeft);
        identity=Box(root,"Identity",0,0,310,120);
        character=Label(Box(identity,"Actor",0,0,302,75),"",54,TextAnchor.MiddleLeft);
        Fit(character,54);
        roman=Label(Box(identity,"Roman",39,76,260,25),"",15,TextAnchor.MiddleLeft);
        nameAccent=Fill(Box(identity,"Underline",2,87,23,2),Accent,false);
        nameAccent.raycastTarget=false;
        sigil=Icon(identity,Glyph.Spark,20,81,14,Accent);
        identity.gameObject.AddComponent<WardrobeReveal>();
        SetIdentity("Keqing");
        gesturing=Box(root,"Pointer guide",0,0,450,38);
        Icon(gesturing,Glyph.Cursor,0,8,21,Muted);
        Label(Box(gesturing,"Guide",30,0,420,38),"拖动旋转     /     滚轮缩放",16,TextAnchor.MiddleLeft).color=Muted;
    }

    void SetIdentity(string id)
    {
        string latin;
        Color tint=CharacterRosterPanel.Theme(id);
        switch(id)
        {
            case "Furina": latin="F U R I N A";break;
            case "Raiden": latin="R A I D E N   S H O G U N";break;
            case "YaeMiko": latin="Y A E   M I K O";break;
            case "HuangQuan": latin="A C H E R O N";break;
            case "JinLiu": latin="J I N G L I U";break;
            default: latin=exhibit ? id.ToUpperInvariant() : "K E Q I N G";break;
        }
        actorLabel=exhibit ? exhibit.Label : CharacterRosterPanel.Name(id);
        character.text=T(actorLabel);
        roman.text=latin;
        sigil.color=nameAccent.color=roman.color=wordmark.color=tint;
        if(identity.gameObject.activeInHierarchy) identity.GetComponent<WardrobeReveal>().Show(true,false);
        if(poseIcon) poseIcon.sprite=glyphs[(int)(Paused ? Glyph.Play : alternate || exhibit ? Glyph.Pause : Glyph.Pose)];
    }

    void BuildNavigation()
    {
        navGlass=GlassCard(Box(navigation,"Collapsed rail",0,0,0,0));
        string[] keys={"丝袜","内裤","光照","环境","Language"};
        string[] captions={"丝  袜","内  装","光  照","环  境","语言"};
        Glyph[] icons={Glyph.Stocking,Glyph.Hanger,Glyph.Sun,Glyph.Wind};
        foreach(var sheet in sheets) sheet.gameObject.SetActive(false);
        for(int i=0;i<tabs.Length;i++)
        {
            int slot=i;
            var tab=tabs[i]=ButtonAt(navigation,keys[i],0,0,170,54,()=>{
                if(slot==LanguageSlot) OpenLanguageMenu();
                else TogglePanel(sheets[slot]);
            },false);
            ((AtelierShape)tab.image).Shape(999);
            tab.image.color=Color.clear;
            var hover=Fill(Stretch(Box(tab.transform,"Hover",0,0,0,0)),new Color32(128,61,226,102));
            Theme(hover, new Color32(41,154,206,102));
            ((AtelierShape)hover).Shape(999);
            hover.raycastTarget=false;
            ((ViewerHintButton)tab).BindHighlight(hover);
            var medallion=medallions[i]=Dot(Box(tab.transform,"Medallion",3,3,40,40),new Color32(76,31,164,153));
            medallion.raycastTarget=false;
            Theme(Ring(medallion.transform,"Edge",0,0,40,40,new Color32(216,172,255,103)), TideEdge);
            if(i==LanguageSlot)
                tabIcons[i]=Label(Box(tab.transform,"Translate",0,0,36,26),"文A",14);
            else
                tabIcons[i]=Icon(tab.transform,icons[i],0,0,26,Paper);
            navText[i]=Label(Box(tab.transform,"Caption",53,0,80,54),captions[i],20,TextAnchor.MiddleLeft);
            chevrons[i]=Icon(tab.transform,Glyph.Chevron,121,16,14,new Color32(245,235,255,145));
        }

        outfitRow = Box(navigation,"Outfit",0,0,146,46);
        blueChoice = ButtonAt(outfitRow,"蓝装",0,0,70,40,()=>ChooseOutfit(false));
        whiteChoice = ButtonAt(outfitRow,"白装",76,0,70,40,()=>ChooseOutfit(true));
        outfitRow.gameObject.SetActive(false);
        hairRow = Box(navigation,"Hairstyle",0,0,146,46);
        shortChoice = ButtonAt(hairRow,"短发",0,0,70,40,()=>ChooseHair(false));
        longChoice = ButtonAt(hairRow,"长发",76,0,70,40,()=>ChooseHair(true));
        hairRow.gameObject.SetActive(false);
        var row = Box(navigation, "雨滴", 0, 0, 146, 46);
        var hit = Fill(row, Color.clear, false);
        rainToggle = row.gameObject.AddComponent<Toggle>();
        rainToggle.targetGraphic = hit;
        rainToggle.transition = Selectable.Transition.None;
        rainToggle.navigation = new Navigation { mode = Navigation.Mode.None };
        rainTrack = Dot(Box(row, "Track", 3, 11, 40, 24), Surface);
        Ring(rainTrack.transform, "Edge", 0, 0, 40, 24, new Color32(221, 208, 255, 160));
        rainKnob = Dot(Box(rainTrack.transform, "Knob", 3, 3, 18, 18), Muted);
        rainSettings = Box(row,"Settings",48,0,98,46);
        var settings=AddButton(Fill(rainSettings,Color.clear,false),()=>TogglePanel(rainSheet));
        ToolHint(settings,()=>"雨滴设置");
        rainArrow = Icon(rainSettings,Glyph.Chevron,73,16,14,new Color32(245,235,255,160));
        rainLabel = Label(Box(rainSettings, "Caption", 12, 0, 60, 46), "雨 滴", 18, TextAnchor.MiddleLeft);
        rainToggle.SetIsOnWithoutNotify(false);
        rainToggle.onValueChanged.AddListener(ApplyRain);
        ApplyRain(false);
    }

    internal void ToggleFootwear()
    {
        var footwear = CurrentFootwear;
        footwear.SetBare(!(footwear.Sandals?.RemovingBoth ?? footwear.Bare));
        Refresh();
    }

    void ChooseOutfit(bool white)
    {
        alternate.SetWhiteOutfit(white);
        ShowOutfitChoice();
        ShowHairChoice(alternate.longHair.enabled);
    }

    void ShowOutfitChoice()
    {
        Select(blueChoice,!alternate.WearingWhite);
        Select(whiteChoice,alternate.WearingWhite);
    }

    void ChooseHair(bool useLong)
    {
        alternate.SetLongHair(useLong);
        ShowHairChoice(useLong);
    }

    void ShowHairChoice(bool useLong)
    {
        Select(shortChoice,!useLong);
        Select(longChoice,useLong);
    }

    void BuildRainSettings()
    {
        rainSheet = Sheet("Rain",398);
        Heading(rainSheet,"雨滴设置");
        string[] labels={"雨滴密度","雨滴大小","流动速度","水痕长度","湿润程度","高光强度"};
        for(int i=0;i<labels.Length;i++)
        {
            float y=72+44*i;
            Label(Box(rainSheet,labels[i]+" label",22,y,100,44),labels[i],18,TextAnchor.MiddleLeft);
            var value=Label(Box(rainSheet,labels[i]+" value",337,y,61,44),"100%",17,TextAnchor.MiddleRight);
            value.color=ActiveIcon;
            Theme(value, Foam);
            var control=rainControls[i]=Track(rainSheet,labels[i],122,y,216,44);
            control.minValue=i==1 ? 50 : 0;
            control.maxValue=i==1 ? 150 : 200;
            control.wholeNumbers=true;
            control.SetValueWithoutNotify(100);
            control.onValueChanged.AddListener(v=>{
                value.text=v+"%";
                ApplyRainSettings();
            });
        }
        var reset = ButtonAt(rainSheet,"恢复默认",22,344,378,38,()=>{
            foreach(var control in rainControls) control.value=100;
        });
        Theme(reset.image, TideSurface);
        ApplyRainSettings();
        rainSheet.gameObject.SetActive(false);
    }

    void ApplyRainSettings()
    {
        float Factor(int i) => rainControls[i].value*.01f;
        float speed=Factor(2);
        // Keep every lane at its current phase when changing speed or pausing.
        rainOffset+=(rainRate-speed)*Time.time;
        rainRate=speed;
        float density=Factor(0)-1;
        Shader.SetGlobalVector(RainDrops,new Vector4(density*(density<0 ? 1 : .6f),Factor(1),speed,rainOffset));
        Shader.SetGlobalVector(RainSurface,new Vector4(Factor(3),Factor(4),Factor(5),0));
    }

    static void ApplySwitch(Image track, Image knob, bool on, bool tide)
    {
        track.color = tide ? (on ? TideActive : SeaGlass) : (on ? ActiveSurface : Ink);
        knob.rectTransform.anchoredPosition = new Vector2(on ? 19 : 3, -3);
        knob.color = tide ? (on ? Foam : TideMuted) : (on ? Accent : Muted);
    }

    void ApplyRain(bool on)
    {
        Shader.SetGlobalFloat(RainAmount, on && (InTide || !exhibit) ? 1 : 0);
        ApplySwitch(rainTrack, rainKnob, on, InTide);
        rainLabel.color = on ? Highlight : Paper;
    }

    void LayoutNavigation(float width,float height)
    {
        bool rail=openSheet && !portraitMode;
        int count=rainToggle.gameObject.activeSelf ? 1 : 0;
        if(outfitRow.gameObject.activeSelf) count++;
        if(hairRow.gameObject.activeSelf) count++;
        foreach (var tab in tabs) if (tab.gameObject.activeSelf) count++;
        float h=count*55+7;
        float groupHeight=h+136;
        float scale=portraitMode || rail ? 1 : Mathf.Min(1,(height-safeTop-BottomSpace)/groupHeight);
        float top=Mathf.Max(safeTop, (height-groupHeight*scale)*.47f);
        identity.localScale=navigation.localScale=Vector3.one*scale;
        brand.gameObject.SetActive(!portraitMode);
        brand.anchoredPosition=new Vector2(margin,-28);
        bool showIdentity=!rail && !portraitMode;
        bool reappear=showIdentity&&!identity.gameObject.activeSelf;
        identity.gameObject.SetActive(showIdentity);
        identity.anchoredPosition=new Vector2(margin+6,-top);
        if(reappear) identity.GetComponent<WardrobeReveal>().Show(true,false);
        float dockW=Mathf.Min(width-34,count*101+18);
        if(portraitMode)
            Frame(navigation,(width-dockW)*.5f,height-86,dockW,76);
        else if(rail)
            Frame(navigation,margin,(height-h)*.5f,60,h);
        else
            Frame(navigation,margin+3,top+130*scale,146,h);
        navGlass.gameObject.SetActive(rail || portraitMode);
        navGlass.sizeDelta=navigation.sizeDelta;
        int k=0;
        for(int i=0;i<tabs.Length;i++)
        {
            var tab=tabs[i];
            if(!tab.gameObject.activeSelf)continue;
            var rect=tab.image.rectTransform;
            if(portraitMode)
            {
                float step=(dockW-16)/count;
                Frame(rect,8+step*k,6,step-1,64);
                float iconWidth=i==LanguageSlot ? 36 : 25;
                Frame(tabIcons[i].rectTransform,(step-1-iconWidth)*.5f,6,iconWidth,25);
                Frame(navText[i].rectTransform,0,32,step-1,26);
                Fit(navText[i],16);
                navText[i].alignment=TextAnchor.MiddleCenter;
            }
            else
            {
                Frame(rect,rail?7:0,8+k*55,rail?46:146,46);
                Frame(tabIcons[i].rectTransform,i==LanguageSlot ? 5 : 12,12,i==LanguageSlot ? 36 : 22,22);
                Frame(navText[i].rectTransform,51,0,69,46);
                Fit(navText[i],18);
                navText[i].alignment=TextAnchor.MiddleLeft;
            }
            navText[i].color=i!=LanguageSlot && openSheet==sheets[i]?Highlight:Paper;
            navText[i].gameObject.SetActive(!rail);
            chevrons[i].gameObject.SetActive(!rail&&!portraitMode);
            medallions[i].gameObject.SetActive(!rail&&!portraitMode);
            k++;
        }
        PlacePair(outfitRow,blueChoice,whiteChoice);
        PlacePair(hairRow,shortChoice,longChoice);
        void PlacePair(RectTransform pair, Button first, Button second)
        {
            if (!pair.gameObject.activeSelf) return;
            bool vertical=rail || portraitMode;
            float step=(dockW-16)/count;
            float pairWidth=portraitMode ? step-6 : rail ? 48 : 146;
            Frame(pair,portraitMode ? 11+step*k : rail ? 6 : 0,portraitMode ? 5 : 8+k*55,pairWidth,portraitMode ? 66 : 46);
            float buttonHeight=portraitMode ? 32 : rail ? 24 : 40;
            float buttonWidth=vertical ? pairWidth : 70;
            PlaceChoice(first,0,0);
            PlaceChoice(second,vertical ? 0 : 76,vertical ? buttonHeight+2 : 0);
            void PlaceChoice(Button choice,float x,float y)
            {
                Frame(choice.image.rectTransform,x,y,buttonWidth,buttonHeight);
                var label=choice.GetComponentInChildren<Text>(true);
                Frame(label.rectTransform,0,0,buttonWidth,buttonHeight);
                Fit(label,vertical ? 15 : 18);
            }
            k++;
        }
        if (!rainToggle.gameObject.activeSelf) return;

        var row = (RectTransform)rainToggle.transform;
        bool stacked = portraitMode || rail;
        float slot = (dockW-16)/count;
        float rowWidth = portraitMode ? slot-1 : rail ? 46 : 146;
        Frame(row, portraitMode ? 8+slot*k : rail ? 7 : 0, portraitMode ? 6 : 8+k*55, rowWidth, portraitMode ? 64 : 46);
        Frame(rainTrack.rectTransform, stacked ? (rowWidth-40)*.5f : 3, portraitMode ? 6 : rail ? 1 : 11, 40, 24);
        Frame(rainSettings,stacked ? 0 : 48,portraitMode ? 30 : rail ? 25 : 0,
              stacked ? rowWidth : 98,portraitMode ? 34 : rail ? 24 : 46);
        Frame(rainLabel.rectTransform,stacked ? 0 : 12,0,stacked ? rowWidth : 60,rainSettings.rect.height);
        rainArrow.gameObject.SetActive(!stacked);
        rainLabel.alignment = stacked ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        Fit(rainLabel, portraitMode ? 16 : rail ? 14 : 18);
    }

    void Layout() => LayoutViewport(Screen.width,Screen.height);

    void LayoutViewport(int width,int height)
    {
        if(layoutWidth!=width||layoutHeight!=height)windowPosition=null;
        layoutWidth=width;
        layoutHeight=height;
        float pixels=layoutWidth<layoutHeight
            ? Mathf.Min(layoutWidth/464f,layoutHeight/735f)
            : Mathf.Min(Mathf.Clamp(layoutHeight/900f,.70f,1.5f),layoutHeight/544f,layoutWidth/1320f);
        pixels=Mathf.Max(.1f,pixels);
        if(tooltip)tooltip.gameObject.SetActive(false);
        controls.scaleFactor=pixels;
        float w=layoutWidth/pixels,h=layoutHeight/pixels;
        portraitMode=w<1030;
        if (portraitMode) gesturing.gameObject.SetActive(false);
        margin=Mathf.Clamp(w*.034f,28,68);
        safeTop=h<680?84:110;
        Frame(backdrop,0,0,w,h);
        backdrop.GetComponent<AtelierShade>().SetCompact(portraitMode);
        LayoutNavigation(w,h);
        LayoutLanguageMenu(w,h);
        LayoutWorlds(w,h);
        LayoutGrid(h);
        foreach(var sheet in sheets)PositionSheet(sheet);
        PositionSheet(rainSheet);
        PlaceTools(w,h);
        roster.Layout(w,portraitMode,h);
#if UNITY_EDITOR
        LayoutEditorCreator(w);
#endif
        gesturing.anchoredPosition=new Vector2(margin+7,84-h);
        bottom.anchoredPosition=portraitMode?new Vector2(world ? 150 : 17,-safeTop):new Vector2(margin,90-h);
        hint.rectTransform.anchoredPosition=new Vector2(0,portraitMode?-52:48);
        ((RectTransform)notice.transform.parent).anchoredPosition=new Vector2((w-244)*.5f,170-h);
    }

    void LayoutGrid(float height)
    {
        int columns=portraitMode?4:3;
        float cardW=(StyleListWidth+10)/columns-10;
        float stride=portraitMode?91:110;
        var styles=interaction.wardrobe.styles;
        int count=0;
        for(int i=0;i<frames.Length;i++)
        {
            bool show=!thighHighOnly||IsThighHigh(styles[i]);
            var tile=frames[i].rectTransform;
            tile.gameObject.SetActive(show);
            if(!show)continue;
            Frame(tile,(count%columns)*(cardW+10),count/columns*stride,cardW,stride-10);
            float previewH=stride-46;
            var preview=tile.Find("Preview").GetComponent<RawImage>();
            Frame(preview.rectTransform,4,4,cardW-8,previewH);
            if(preview.texture)
            {
                float ratio=(cardW-8)*preview.texture.height/(previewH*preview.texture.width);
                float x=Mathf.Min(1,ratio),y=Mathf.Min(1,1/ratio);
                preview.uvRect=new Rect((1-x)/2,(1-y)/2,x,y);
            }
            var caption=tile.Find("Name").GetComponent<Text>();
            Frame(caption.rectTransform,3,previewH+4,cardW-6,31);
            caption.resizeTextForBestFit=true;
            caption.resizeTextMinSize=12;
            caption.fontSize=caption.resizeTextMaxSize=portraitMode?15:17;
            count++;
        }
        float gridHeight=Mathf.CeilToInt(count/(float)columns)*stride-10;
        float space=height-safeTop-BottomSpace-StyleListTop-72;
        if(portraitMode)space=Mathf.Min(height*.27f,2.6f*stride);
        float listHeight=Mathf.Clamp(gridHeight,96,Mathf.Min(space,4.35f*stride));
        float range=styleContent.rect.height-styleViewport.rect.height;
        float progress=range>0?Mathf.Clamp01(styleContent.anchoredPosition.y/range):0;
        styleScroll.StopMovement();
        styleViewport.sizeDelta=new Vector2(StyleListWidth,listHeight);
        styleContent.sizeDelta=new Vector2(StyleListWidth,Mathf.Max(gridHeight,listHeight));
        styleContent.anchoredPosition=new Vector2(0,progress*Mathf.Max(0,gridHeight-listHeight));
        styleScrollRail.sizeDelta=new Vector2(3,listHeight);
        LayoutStyleFooter();
        Select(allStyles,!thighHighOnly);
        Select(thighStyles,thighHighOnly);
        UpdateStyleScrollHint();
    }

    void LayoutStyleFooter()
    {
        float bottom = StyleListTop + styleViewport.rect.height;
        panel.sizeDelta = new Vector2(WindowWidth, bottom + (glossLabel.gameObject.activeSelf ? 68 : 18));
        glossLabel.anchoredPosition = new Vector2(21, -bottom - 10);
        slider.GetComponent<RectTransform>().anchoredPosition = new Vector2(86, -bottom - 10);
    }

    void PositionSheet(RectTransform sheet)
    {
        var view=new Vector2(layoutWidth,layoutHeight)/controls.scaleFactor;
        Vector2 home=portraitMode?new Vector2((view.x-WindowWidth)/2,sheet.rect.height+112-view.y)
                                 :new Vector2(margin+84,(sheet.rect.height-view.y)*.5f);
        sheet.anchoredPosition=ClampWindow(sheet,windowPosition??home);
    }

    void MoveWindow(RectTransform sheet,Vector2 position)
    {
        sheet.anchoredPosition=ClampWindow(sheet,position);
        windowPosition=sheet.anchoredPosition;
    }

    Vector2 ClampWindow(RectTransform sheet,Vector2 position)
    {
        var view=new Vector2(layoutWidth,layoutHeight)/controls.scaleFactor;
        float x=Mathf.Clamp(position.x,portraitMode?8:margin+80,view.x-WindowWidth-8);
        float limit=view.y-sheet.rect.height-(portraitMode?106:BottomSpace);
        return new Vector2(x,-Mathf.Clamp(-position.y,Mathf.Min(safeTop,limit),limit));
    }

    void PlaceTools(float width,float height)
    {
        bool stance = !hidden && HasStance;
        stanceButton.gameObject.SetActive(stance);
        if (stance) ShowStance();
        bool barefoot = !hidden && HasBarefoot;
        barefootButton.gameObject.SetActive(barefoot);
        if (barefoot) ShowBarefoot();
        int count = 3 + (HasPose ? 1 : 0) + (stance ? 1 : 0) + (barefoot ? 1 : 0);
        float length=hidden?ToolSize:(count-1)*ToolStep+ToolSize+18;
        // The web controls occupy two columns above the right-hand rail in
        // portrait. Leave room for both the portraits and those three rows.
        float railTop = worldBar ? 200 : safeTop;
        bool aboveDrawer=portraitMode && !hidden && openSheet &&
            height-openSheet.rect.height-124-length < railTop;
        bool vertical=portraitMode&&!hidden&&!aboveDrawer;
        float w=hidden?ToolSize:vertical?DockHeight:length;
        float h=hidden?ToolSize:vertical?length:DockHeight;
        float top=vertical?Mathf.Min(height*.35f, height-120-h):height-h-30;
        // Short portrait drawers leave room below the world switcher for
        // two rows of buttons, clear of both the portrait and web controls.
        bool compact = aboveDrawer && worldBar && HasPose;
        if (aboveDrawer) top = safeTop;
        if (compact)
        {
            w = DockHeight + (count == 5 ? 2 : 1)*ToolStep;
            h = DockHeight + ToolStep;
            top = -worldBar.anchoredPosition.y + worldBar.rect.height + 10;
        }
        if(vertical&&openSheet) top=Mathf.Max(railTop,Mathf.Min(top,height-124-openSheet.rect.height-h));
        // A short portrait screen shares the right edge with the web controls.
        float x = aboveDrawer ? 14 : width-w-(portraitMode?14:margin);
        Frame(tools,x,top,w,h);
        dockGlass.gameObject.SetActive(!hidden);
        dockGlass.sizeDelta=tools.sizeDelta;
        int columns = count == 5 ? 3 : 2;
        int slot = 0;
        void Place(Button button)
        {
            int col = slot % columns, row = slot / columns;
            float inset = count == 5 && row==1 ? ToolStep*.5f : 0;
            button.image.rectTransform.anchoredPosition=hidden?Vector2.zero:
                compact ? new Vector2(9+inset+col*ToolStep,-9-row*ToolStep) :
                new Vector2(vertical?9:9+slot*ToolStep,vertical?-9-slot*ToolStep:-9);
            slot++;
        }
        if (stance) Place(stanceButton);
        if (barefoot) Place(barefootButton);
        if (HasPose) Place(poseButton);
        Place(resetView);
        Place(takePhoto);
        Place(visibility);
        visibility.image.color=hidden?(InTide?SeaGlass:Ink):Color.clear;
    }
}

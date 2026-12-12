using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

internal sealed class CharacterRosterPanel : IDisposable
{
    [Serializable] sealed class Catalog { public string[] ids; }
    readonly RectTransform root;
    readonly Button[] buttons;
    readonly AtelierPortrait[] motion;
    readonly Sprite[] portraits;
    readonly string[] ids;
    readonly Text status;
    const float Size=52, Step=64;

    public CharacterRosterPanel(WardrobePanel owner,Transform parent,CameraController controller)
    {
        var data=Resources.Load<TextAsset>("StarRail/Catalog");
        var catalog=data?JsonUtility.FromJson<Catalog>(data.text):null;
        if (catalog?.ids==null || catalog.ids.Length==0) return;
        ids=new string[catalog.ids.Length+1];
        ids[0]="Keqing";
        Array.Copy(catalog.ids,0,ids,1,catalog.ids.Length);
        root=WardrobePanel.Box(parent,"CharacterRoster",0,0,0,72);
        WardrobePanel.GlassCard(root);
        buttons=new Button[ids.Length];
        motion=new AtelierPortrait[ids.Length];
        portraits=new Sprite[ids.Length];
        for(int i=0;i<ids.Length;i++)
        {
            int index=i;
            var tile=WardrobePanel.Box(root,ids[i],0,0,Size,Size);
            tile.pivot=Vector2.one*.5f;
            var hit=WardrobePanel.Dot(tile,Color.clear);
            buttons[i]=WardrobePanel.AddButton(hit,()=>controller.SelectCharacter(ids[index]));
            owner.ToolHint(buttons[i],()=>Name(ids[index]));
            var rim=WardrobePanel.Ring(tile,"Halo",-2,-2,Size+4,Size+4,Color.white);
            var texture=Resources.Load<Texture2D>("StarRail/Portraits/"+ids[i]);
            var face=WardrobePanel.Box(tile,"Portrait",1,1,Size-2,Size-2);
            Image portrait=null;
            if (texture)
            {
                portraits[i]=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f);
                portrait=WardrobePanel.Fill(face,Color.white,false);
                portrait.sprite=portraits[i];
                portrait.raycastTarget=false;
                portrait.preserveAspect=true;
            }
            else WardrobePanel.Label(face,Name(ids[i]),12);
            var glow=WardrobePanel.Dot(WardrobePanel.Box(tile,"Star inset",36,36,19,19),new Color32(41,31,61,255));
            glow.raycastTarget=false;
            WardrobePanel.Star(glow.transform,1.5f,1.5f,16,Theme(ids[i]));
            motion[i]=tile.gameObject.AddComponent<AtelierPortrait>();
            motion[i].Bind(rim,portrait,glow,Theme(ids[i]));
        }
        var loading=WardrobePanel.Box(root,"Loading character",0,77,132,32);
        WardrobePanel.Plate(loading);
        loading.GetComponent<Image>().raycastTarget=false;
        status=WardrobePanel.Label(WardrobePanel.Box(loading,"Text",0,0,132,32),"加载角色…",16);
        SetSelected("Keqing");
    }

    internal static string Name(string id)=>id=="HuangQuan"?"黄泉":id=="JinLiu"?"镜流":id=="Keqing"?"刻晴":id=="YaeMiko"?"八重神子":id;
    internal static Color Theme(string id)
    {
        switch(id)
        {
            case "YaeMiko": return new Color32(255,195,207,255);
            case "HuangQuan": return new Color32(224,186,255,255);
            case "JinLiu": return new Color32(163,234,255,255);
            default: return new Color32(255,221,171,255);
        }
    }

    public void Layout(float width,bool compact,float height)
    {
        if(!root)return;
        float w=(ids.Length-1)*Step+Size+28;
        float scale=Mathf.Min(1,(width-140)/w,height/800);
        root.sizeDelta=new Vector2(w,72);
        root.localScale=Vector3.one*scale;
        root.anchoredPosition=new Vector2((width-w*scale)/2,compact?-16:height<680?-12:-22);
        for(int i=0;i<ids.Length;i++)
            buttons[i].image.rectTransform.anchoredPosition=new Vector2(14+Size/2+i*Step,-36);
        ((RectTransform)status.transform.parent).anchoredPosition=new Vector2((w-132)/2,-77);
    }

    public void SetLoading(bool loading)
    {
        if(!root)return;
        status.transform.parent.gameObject.SetActive(loading);
        foreach(var button in buttons)button.interactable=!loading;
    }

    public void SetSelected(string id)
    {
        if(!root)return;
        SetLoading(false);
        for(int i=0;i<ids.Length;i++)motion[i].Select(ids[i]==id);
    }

    public void Dispose()
    {
        if(portraits!=null)foreach(var sprite in portraits)if(sprite)UnityEngine.Object.Destroy(sprite);
    }
}

internal sealed class AtelierPortrait : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    Image rim,face,star;
    Color accent;
    bool selected,hovered;
    float focus,velocity;
    public void Bind(Image halo,Image portrait,Image marker,Color theme)
    {
        rim=halo;face=portrait;star=marker;accent=theme;
    }
    public void Select(bool value){ selected=value; star.gameObject.SetActive(value); enabled=true; }
    public void OnPointerEnter(PointerEventData e){hovered=true;enabled=true;}
    public void OnPointerExit(PointerEventData e){hovered=false;enabled=true;}
    void OnDisable(){if(!gameObject.activeInHierarchy)hovered=false;}
    void Update()
    {
        float target=selected?1:hovered?.77f:0;
        focus=Mathf.SmoothDamp(focus,target,ref velocity,.085f,20,Time.unscaledDeltaTime);
        if(Mathf.Abs(focus-target)<.002f){focus=target;velocity=0;enabled=false;}
        transform.localScale=Vector3.one*(.91f+.16f*focus);
        if(face)face.color=Color.Lerp(new Color(.90f,.87f,.97f,.85f),Color.white,focus);
        rim.color=Color.Lerp(new Color(1,1,1,.13f),accent,focus);
        star.transform.localScale=Vector3.one*Mathf.Sqrt(focus);
    }
}

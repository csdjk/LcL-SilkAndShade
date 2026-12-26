using UnityEngine;
using UnityEngine.UI;

// Shade just the edges of the stage. The photograph and hidden-UI modes
// disable the canvas, so the actual render and character lighting stay intact.
internal sealed class AtelierShade : MaskableGraphic
{
    bool compact;
    public void SetCompact(bool value)
    {
        if(compact==value)return;
        compact=value; SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var rect=rectTransform.rect;
        const int nx=24,ny=16;
        for(int j=0;j<=ny;j++)
        for(int i=0;i<=nx;i++)
        {
            float x=i/(float)nx,y=j/(float)ny;
            float side=compact?0:.81f*(1-Mathf.SmoothStep(0,1,x/.36f));
            float top=.46f*Mathf.Pow(y,7), low=.52f*Mathf.Pow(1-y,6);
            float shade=1-(1-top-low)*(1-side)*(1-.26f*Mathf.Pow(x,6));
            var pos=new Vector3(rect.xMin+rect.width*x,rect.yMin+rect.height*y);
            vh.AddVert(pos,(Color32)new Color(.045f,.027f,.119f,shade),Vector2.zero);
            if(i==0||j==0)continue;
            int k=j*(nx+1)+i;
            vh.AddTriangle(k-nx-2,k-1,k);
            vh.AddTriangle(k,k-nx-1,k-nx-2);
        }
    }
}

// A 24-unit line icon matching the rest of the tool dock. Keep the ankle
// strap and the gap under the heel readable at the smallest portrait scale.
internal sealed class AtelierSandal : Image
{
    static readonly Vector2[] Outline = {
        new Vector2(3.9f,4.3f),new Vector2(7.9f,5.7f),new Vector2(10.6f,10.3f),
        new Vector2(12.7f,12.8f),new Vector2(14.9f,13.7f),new Vector2(17,13.3f),
        new Vector2(20.8f,14.8f),new Vector2(22,16.6f),new Vector2(21.5f,18.1f),
        new Vector2(19.5f,19),new Vector2(12.2f,19),new Vector2(9,14.4f),
        new Vector2(6.4f,12),new Vector2(5.3f,12.2f),new Vector2(4.9f,19),
        new Vector2(3.6f,19),new Vector2(3.4f,12),new Vector2(2.3f,8.6f)
    };

    static readonly Vector2[] Chain = {
        new Vector2(2,10),new Vector2(2.6f,7.7f),new Vector2(4.6f,5.7f),
        new Vector2(8,4.4f),new Vector2(12,4),new Vector2(16,4.4f),
        new Vector2(19.4f,5.7f),new Vector2(21.4f,7.7f),new Vector2(22,10),
        new Vector2(21.4f,12.2f),new Vector2(19.1f,14.2f),new Vector2(16,15.5f),
        new Vector2(14,15.8f),new Vector2(12,20.5f),new Vector2(10,15.8f),
        new Vector2(8,15.5f),new Vector2(4.9f,14.2f),new Vector2(2.6f,12.2f)
    };
    bool anklet;
    internal void SetAnklet(bool value)
    {
        if(anklet==value) return;
        anklet=value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = rectTransform.rect;
        float scale = rect.width / 24;
        var path = anklet ? Chain : Outline;
        int n = path.Length;
        for (int i = 0; i < n; i++)
        {
            var p = path[i];
            var a = (p-path[(i+n-1)%n]).normalized;
            var b = (path[(i+1)%n]-p).normalized;
            var normal = Vector2.Perpendicular((a+b).normalized);
            normal /= Mathf.Max(.7f,Vector2.Dot(normal,Vector2.Perpendicular(a)));
            for (int j = 0; j < 4; j++)
            {
                float d = j == 0 ? -1.29f : j == 1 ? -.44f : j == 2 ? .44f : 1.29f;
                var v = p + normal*d;
                var tint = color;
                if (j == 0 || j == 3) tint.a = 0;
                mesh.AddVert(new Vector3(rect.xMin+scale*v.x,rect.yMax-scale*v.y),tint,Vector2.zero);
            }
        }
        for (int i = 0; i < n; i++)
        for (int j = 0; j < 3; j++)
        {
            int a = i*4+j, b = ((i+1)%n)*4+j;
            mesh.AddTriangle(a,b,b+1);
            mesh.AddTriangle(a,b+1,a+1);
        }
    }
}

// A single shared material for discs, panels, strokes and texture masks.
// Distances are in canvas units, with a transparent guard band around each
// primitive. The pixel shader computes the final antialias width after scaling.
internal sealed class AtelierShape : Image
{
    float radius = 11, outline, style, interaction;
    bool selected;
    public void Shape(float curve, float line = 0, bool glass = false)
    {
        radius = curve;
        outline = line;
        style = glass ? 1 : 0;
        SetVerticesDirty();
    }

    public void Select(bool value)
    {
        if (value == selected) return;
        selected = value;
        SetVerticesDirty();
    }

    internal void Respond(float value)
    {
        if (Mathf.Abs(interaction-value)<.001f) return;
        interaction=value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh) =>
        Quad(vh, rectTransform.rect, color, new Rect(0,0,1,1), radius, outline, sprite ? 2 : style, (selected?2:0)+interaction);

    internal static void Quad(VertexHelper vh, Rect rect, Color32 tint, Rect uv, float radius, float line, float mode, float state)
    {
        vh.Clear();
        if(rect.width<=0 || rect.height<=0)return;
        var half = rect.size * .5f;
        var vertex = UIVertex.simpleVert;
        vertex.color = tint;
        vertex.uv2 = new Vector4(Mathf.Min(radius, Mathf.Min(half.x,half.y)), line, mode, state);
        for(int i=0;i<4;i++)
        {
            float x = (i>=2 ? 1 : -1)*(half.x+2);
            float y = (i==0 || i==3 ? -1 : 1)*(half.y+2);
            vertex.position = rect.center+new Vector2(x,y);
            vertex.uv0 = new Vector2(uv.center.x + x*uv.width/rect.width, uv.center.y + y*uv.height/rect.height);
            vertex.uv1 = new Vector4(x,y,half.x,half.y);
            vh.AddVert(vertex);
        }
        vh.AddTriangle(0,1,2);
        vh.AddTriangle(2,3,0);
    }
}

internal sealed class AtelierPreview : RawImage
{
    protected override void OnPopulateMesh(VertexHelper vh) =>
        AtelierShape.Quad(vh,rectTransform.rect,color,uvRect,8,0,2,0);
}

internal sealed class WardrobeReveal : MonoBehaviour
{
    CanvasGroup group;
    RectTransform rect;
    bool entering,vertical;
    float elapsed,initial;
    Vector2 previous;

    public void Show(bool visible,bool drawer)
    {
        if(!visible&&(!gameObject.activeSelf||!entering))return;
        if(!group)
        {
            rect=(RectTransform)transform;
            group=gameObject.AddComponent<CanvasGroup>();
            group.alpha=0;
        }
        if(visible&&!gameObject.activeSelf)gameObject.SetActive(true);
        vertical=drawer;
        entering=visible;
        initial=visible?0:group.alpha;
        group.alpha=initial;
        group.blocksRaycasts=visible;
        elapsed=0;
        previous=Vector2.zero;
        enabled=true;
    }

    void Update()
    {
        elapsed+=Mathf.Min(Time.unscaledDeltaTime,.052f);
        float t=Mathf.Clamp01(elapsed/(entering?.26f:.15f));
        float ease=1-Mathf.Pow(1-t,3);
        group.alpha=Mathf.Lerp(initial,entering?1:0,ease);
        float offset=entering ? (1-t)*(1-t)*Mathf.Cos(3.65f*t) : t*t;
        Vector2 slide=(vertical?Vector2.down*30:Vector2.left*22)*offset;
        rect.anchoredPosition+=slide-previous;
        previous=slide;
        if(t<1)return;
        rect.anchoredPosition-=previous;
        previous=Vector2.zero;
        enabled=false;
        if(!entering)gameObject.SetActive(false);
    }

    void OnDisable()
    {
        if(!gameObject.activeInHierarchy && group && entering)
        {
            group.alpha=1;
            rect.anchoredPosition-=previous;
            previous=Vector2.zero;
        }
    }

    void Awake(){enabled=false;}
}

internal sealed class AtelierCheck : MonoBehaviour
{
    float phase;
    void OnEnable()
    {
        phase=0;
        transform.localScale=Vector3.one*.66f;
    }
    void Update()
    {
        if(phase>=1)return;
        phase=Mathf.Min(1,phase+Time.unscaledDeltaTime*4.7f);
        float k=1-phase;
        transform.localScale=Vector3.one*(1-.34f*k*k*Mathf.Cos(phase*5.5f));
    }
}

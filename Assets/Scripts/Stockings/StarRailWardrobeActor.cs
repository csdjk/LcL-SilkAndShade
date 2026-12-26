using System;
using System.Collections.Generic;
using UnityEngine;

// Shared wardrobe for imported skeletons and skinned Star Rail captures.
public sealed class StarRailWardrobeActor : MonoBehaviour
{
    public Transform chest, head;
    public SkinnedMeshRenderer[] fabricRenderers;
    public string characterId;
    public Shader fabricShader;
    public bool authoredRig;
    public SkinnedMeshRenderer longHair;
    public Material[] whiteOutfit;
    Material[] blueOutfit;
    public bool HasWhiteOutfit => whiteOutfit != null && whiteOutfit.Length > 0;
    public bool WearingWhite { get; private set; }

    public void SetWhiteOutfit(bool white)
    {
        if (!HasWhiteOutfit) return;
        if (white != WearingWhite)
        {
            var body = fabricRenderers[0];
            if (blueOutfit == null) blueOutfit = body.sharedMaterials;
            var slots = white ? whiteOutfit : blueOutfit;
            if (Stockings?.Footwear.Sandals != null) Stockings.Footwear.ChangeOutfit((Material[])slots.Clone());
            else body.sharedMaterials = slots;
            WearingWhite = white;
        }
        SetLongHair(white);
    }

    public void SetLongHair(bool visible)
    {
        if (!longHair || longHair.enabled == visible) return;
        CancelGrip();
        longHair.enabled = visible;
    }

    public TextAsset stockingData;
    public int stockingSlot;
    public Material knitMaterial;
    public Vector2 bootTops;
    public Transform[] idleArms;
    Material[] originalOutfit, knitOutfit;
    public StockingInteraction Stockings { get; private set; }
    public bool WearingStockings => Stockings != null && StyleIndex >= 0;
    readonly List<Renderer> faceParts = new List<Renderer>();
    MaterialPropertyBlock faceBlock;
    Vector3 headAxis;
    static readonly int Forward = Shader.PropertyToID("_HeadForward");

    internal void AttachStockings(Camera camera, FabricAudio audio)
    {
        if (!stockingData || Stockings != null) return;
        SkinnedMeshRenderer face = null;
        if (authoredRig)
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.name == "Face") { face = r; break; }
        var body = fabricRenderers[0];
        SkinnedMeshRenderer[] outfit = null;
        if (knitMaterial)
        {
            outfit = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            originalOutfit = body.sharedMaterials;
            knitOutfit = (Material[])originalOutfit.Clone();
            knitOutfit[stockingSlot] = knitMaterial;
            body.sharedMaterials = knitOutfit;
        }
        if (HasWhiteOutfit && blueOutfit == null) blueOutfit = body.sharedMaterials;
        var surface = new StockingSurface(transform, body, stockingData, stockingSlot, face, outfit, longHair);
        var rig = new CharacterDrag(transform, GetComponentsInChildren<Transform>(true), surface);
        Stockings = new StockingInteraction(camera, surface, rig, audio, bootTops: bootTops);
        SelectStyle(HosieryDefaults.Resolve(Styles, null));
    }


    public void UpdateFace()
    {
        if (faceParts.Count == 0 || !head) return;
        if (faceBlock == null) faceBlock = new MaterialPropertyBlock();
        var forward = head.TransformDirection(headAxis);
        foreach (var face in faceParts)
        {
            face.GetPropertyBlock(faceBlock);
            faceBlock.SetVector(Forward, new Vector4(forward.x,forward.y,forward.z,1));
            face.SetPropertyBlock(faceBlock);
        }
    }
    // StarRailWardrobeBake writes the same normalized height chart for both
    // captured rigs. Legacy prefabs deserialize new float fields as zero.
    const float fabricStart = .16f, thighTop = .44f * HosieryStyle.ThighHemFit, fullTop = .54f;
    public Transform[] idleHair;
    Quaternion chestRest, headRest;
    BodiceMotion bodice;
    Quaternion[] hairRest;
    bool restCaptured;
    readonly Dictionary<SkinnedMeshRenderer, Material[]> originals = new Dictionary<SkinnedMeshRenderer, Material[]>();
    readonly Dictionary<SkinnedMeshRenderer, Material[]> fabricMaterials = new Dictionary<SkinnedMeshRenderer, Material[]>();
    public bool Idle { get; private set; } = true;
    public int StyleIndex { get; private set; } = -1;
    public float Gloss { get; private set; } = .45f;
    HosieryStyle[] styles;
    MaterialPropertyBlock block;
    float time, idleBlend = 1;
    bool HasArmRig => idleArms != null && idleArms.Length == 4;
    Vector2 hems, previousHems, pointerStart;
    Vector4 grip;
    Vector2 gripTarget, gripVelocity;
    float gripSide;
    bool held, heldHem;
    float dragScale;
    StockingSurface.Part[] parts;
    readonly List<Vector4> fabricChart = new List<Vector4>();
    StockingSurface.Hit contact;
    Camera gripCamera;
    float gripDepth;
    internal bool HoldingBodice => bodice?.Held == true;

    public HosieryStyle[] Styles
    {
        get
        {
            if (styles == null)
            {
                var collection = Resources.Load<HosieryCollection>("Stockings/Wardrobe");
                styles = collection ? collection.styles : Array.Empty<HosieryStyle>();
            }
            return styles;
        }
    }

    HosieryStyle Current => StyleIndex >= 0 && StyleIndex < Styles.Length ? Styles[StyleIndex] : null;
    float Top => Current != null && Current.HasHem ? thighTop : fullTop;
    float Hem(float side) => Top + (side < 0 ? hems.x : hems.y);

    public void SelectStyle(int index)
    {
        if (index < -1 || index >= Styles.Length) return;
        if (Stockings != null)
        {
            if (index < 0) Stockings.Cancel();
            else
            {
                Stockings.SelectStyle(index);
                Gloss = Stockings.wardrobe.Gloss;
            }
            if (knitMaterial && (StyleIndex < 0) != (index < 0))
                fabricRenderers[0].sharedMaterials = index < 0 ? originalOutfit : knitOutfit;
            StyleIndex = index;
            Stockings.SetFabricVisible(WearingStockings);
            return;
        }
        CancelGrip();
        StyleIndex = index;
        if (index >= 0) Gloss = Styles[index].gloss;
        hems = previousHems = Vector2.zero;
        ApplyFabric();
    }

    public void SetGloss(float value)
    {
        if (Stockings != null)
        {
            if (WearingStockings)
            {
                Stockings.wardrobe.SetGloss(value);
                Gloss=Stockings.wardrobe.Gloss;
            }
            return;
        }
        Gloss = Mathf.Clamp01(value);
        ApplyFabric();
    }

    public void BindSharedStage()
    {
        CaptureRest();
        if (!authoredRig && !stockingData && bodice == null)
        {
            bool tall = characterId == "HuangQuan";
            bodice = new BodiceMotion(transform, chest, tall ? 1.24f : 1.20f, tall ? .096f : .080f, tall ? 22 : 25);
            var skins = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            parts = new StockingSurface.Part[skins.Length];
            for (int i = 0; i < skins.Length; i++)
            {
                var skin = skins[i];
                var part = parts[i] = new StockingSurface.Part(null, transform, skin.name, skin);
                if (skin.name == "Body" || skin.name == "Body2") bodice.Bind(part);
            }
            var mesh = fabricRenderers[0].sharedMesh;
            mesh.GetUVs(2, fabricChart);
            if (fabricChart.Count != mesh.vertexCount) throw new InvalidOperationException("Missing fabric chart: " + characterId);
        }
        bodice?.Reset();
        faceParts.Clear();
        if(head) headAxis=head.InverseTransformDirection(transform.forward);
        int actorLayer = LayerMask.NameToLayer("Actor");
        if (actorLayer < 0) throw new InvalidOperationException("Shared Actor layer missing");
        gameObject.layer = actorLayer;
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
        {
            renderer.gameObject.layer = actorLayer;
            var material = renderer.sharedMaterial;
            if (material && material.HasProperty(Forward)) faceParts.Add(renderer);
        }
        if (!authoredRig) SetLookStrength(1f);
        UpdateFace();
    }

    // Also used by the deterministic before/after capture tool.
    public void SetLookStrength(float strength)
    {
        var properties = new MaterialPropertyBlock();
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            StarRailLookProfile.Apply(renderer, characterId, properties, Mathf.Clamp01(strength));
    }

    void ApplyFabric()
    {
        if (stockingData) return;
        if (block == null) block = new MaterialPropertyBlock();
        var style = Current;
        foreach (var renderer in fabricRenderers)
        {
            if (!renderer) continue;
            if (!originals.TryGetValue(renderer, out var source))
            {
                source = renderer.sharedMaterials;
                originals.Add(renderer, source);
            }
            if (style == null)
            {
                renderer.sharedMaterials = source;
                renderer.GetPropertyBlock(block);
                block.SetVector("_SRFabricParams", Vector4.zero);
                renderer.SetPropertyBlock(block);
                block.Clear();
                continue;
            }
            if (!fabricMaterials.TryGetValue(renderer, out var variants))
            {
                variants = new Material[source.Length];
                for (int i = 0; i < source.Length; i++)
                    variants[i] = authoredRig ? new Material(source[i]) : new Material(source[i]) { shader = fabricShader };
                fabricMaterials.Add(renderer, variants);
            }
            renderer.sharedMaterials = variants;
            renderer.GetPropertyBlock(block);
            block.SetVector("_SRFabricParams", style == null ? Vector4.zero :
                new Vector4(1, (int)style.pattern, style.density, Gloss));
            block.SetColor("_SRFabricColor", style == null ? Color.white : style.dye);
            block.SetColor("_SRFabricTrim", style == null ? Color.white : style.trim);
            block.SetFloat("_SRFabricTop", Top);
            if(authoredRig) block.SetFloat("_SRFabricStart", fabricStart);
            WriteGrip();
            renderer.SetPropertyBlock(block);
            block.Clear();
        }
    }

    // Use the visible skinned triangle, not a collider frozen at the bind pose.
    // Body2 can be in front of Body, and the hair must occlude both.
    internal StockingSurface.Hit Pick(Camera camera, Vector2 pixel) => Stockings != null ?
        Stockings.Pick(pixel) : StockingSurface.PickNearest(camera.ScreenPointToRay(pixel), parts);


    public bool TryPick(Camera camera, Vector2 pixel, out Vector3 point)
    {
        var hit = Pick(camera, pixel);
        point = hit.world;
        return hit.hit;
    }

    public bool TryBegin(Camera camera, Vector2 pixel) => TryBegin(camera, pixel, Pick(camera, pixel));

    internal bool CanGrab(StockingSurface.Hit hit) => hit.hit &&
        (Stockings != null ? Stockings.CanGrab(hit) : bodice.CanGrab(hit) || TryFabricGrip(hit,out _,out _));

    bool TryFabricGrip(StockingSurface.Hit hit, out Vector4 chart, out float top)
    {
        chart = default;
        top = 0;
        if (Current == null || hit.part.renderer != fabricRenderers[0]) return false;
        int t = hit.triangle;
        var ids = hit.part.triangles;
        chart = fabricChart[ids[t]] * hit.bary.x + fabricChart[ids[t+1]] * hit.bary.y
              + fabricChart[ids[t+2]] * hit.bary.z;
        top = Hem(chart.w < 0 ? -1 : 1);
        return Mathf.Abs(chart.w) >= .5f && chart.y >= fabricStart && chart.y <= top + .015f;
    }

    internal bool TryBegin(Camera camera, Vector2 pixel, StockingSurface.Hit hit)
    {
        if (Stockings != null)
        {
            if (!Stockings.CanGrab(hit)) return false;
            Stockings.Begin(hit,pixel);
            return true;
        }
        if (!hit.hit) return false;
        var point = hit.world;
        if (bodice.TryBegin(hit))
        {
            contact = hit;
            gripCamera = camera;
            gripDepth = camera.WorldToScreenPoint(point).z;
            return true;
        }
        if (!TryFabricGrip(hit,out var chart,out var top)) return false;
        float side = chart.w < 0 ? -1 : 1;
        held = true;
        heldHem = Current.HasHem && Mathf.Abs(chart.y - top) < .035f;
        previousHems = hems;
        pointerStart = pixel;
        gripTarget = gripVelocity = Vector2.zero;
        grip = new Vector4(chart.x, chart.y, 0, 0);
        gripSide = side;
        float depth = Mathf.Max(.2f, Vector3.Dot(point - camera.transform.position, camera.transform.forward));
        float vertical = camera.orthographic ? 2 * camera.orthographicSize : 2 * depth * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f);
        dragScale = vertical / Mathf.Max(1, camera.pixelHeight) / Mathf.Max(.1f, transform.lossyScale.y * 1.64f);
        return true;
    }

    public void Drag(Vector2 pixel, bool pressed)
    {
        if (Stockings != null) { Stockings.Drag(pixel,pressed); return; }
        if (HoldingBodice)
        {
            if (!pressed) bodice.Release();
            else bodice.Drag(gripCamera.ScreenToWorldPoint(new Vector3(pixel.x, pixel.y, gripDepth)) - contact.world);
            return;
        }
        if (!held) return;
        if (!pressed)
        {
            held = false;
            gripTarget = Vector2.zero;
            if (heldHem) CancelGrip();
            return;
        }
        Vector2 delta = (pixel - pointerStart) * dragScale;
        if (heldHem)
        {
            float offset = Mathf.Clamp((gripSide < 0 ? previousHems.x : previousHems.y) + delta.y, fabricStart + .03f - Top, 0);
            if (gripSide < 0) hems.x = offset;
            else hems.y = offset;
            ApplyGrip();
            return;
        }
        // Limit radial displacement smoothly, including on diagonal drags.
        delta.x *= .6f;
        gripTarget = delta / Mathf.Sqrt(1 + delta.sqrMagnitude / (.08f * .08f));
    }

    void ApplyGrip()
    {
        foreach (var renderer in fabricRenderers)
        {
            if (!renderer) continue;
            renderer.GetPropertyBlock(block);
            WriteGrip();
            renderer.SetPropertyBlock(block);
            block.Clear();
        }
    }

    void WriteGrip()
    {
        block.SetVector("_SRFabricHems", new Vector4(hems.x, hems.y, gripSide, 0));
        block.SetVector("_SRFabricGrip", grip);
    }

    void TickGrip(float dt)
    {
        if (gripSide == 0 || heldHem || dt <= 0) return;
        // Analytic damped spring. Preserve velocity across release and
        // direction changes, even with irregular desktop frame times.
        float decay = held ? 33 : 18;
        float frequency = held ? 19 : 21;
        float envelope = Mathf.Exp(-decay * dt);
        float cosine = Mathf.Cos(frequency * dt);
        float sine = Mathf.Sin(frequency * dt) / frequency;
        var error = new Vector2(grip.z, grip.w) - gripTarget;
        var travel = gripTarget + envelope * ((cosine + decay * sine) * error + sine * gripVelocity);
        gripVelocity = envelope * ((cosine - decay * sine) * gripVelocity
                     - (frequency * frequency + decay * decay) * sine * error);
        if ((travel - gripTarget).sqrMagnitude < 1e-9f && gripVelocity.sqrMagnitude < 1e-6f)
        {
            travel = gripTarget;
            gripVelocity = Vector2.zero;
            if (!held) { gripSide = 0; grip = Vector4.zero; }
            else if (grip.z == travel.x && grip.w == travel.y) return;
        }
        grip.z = travel.x;
        grip.w = travel.y;
        ApplyGrip();
    }

    public void CancelGrip()
    {
        if (Stockings != null) { Stockings.Cancel(); return; }
        bodice?.Reset();
        held = heldHem = false;
        gripTarget = gripVelocity = Vector2.zero;
        grip = Vector4.zero;
        gripSide = 0;
        ApplyFabric();
    }

    public void ResetFabric()
    {
        if (Stockings != null) { if (WearingStockings) Stockings.Repair(); else Stockings.Cancel(); return; }
        hems = previousHems = Vector2.zero;
        CancelGrip();
    }

    public void UndoHem()
    {
        if (Stockings != null) { if (WearingStockings) Stockings.Undo(); else Stockings.Cancel(); return; }
        hems = previousHems;
        CancelGrip();
    }

    public void ToggleIdle()
    {
        Stockings?.body.BeforeAnimation();
        bodice?.Reset();
        Stockings?.body.Bodice?.Reset();
        Idle = !Idle;
        if (!Idle && !HasArmRig) ApplyPose(0, 0);
        Stockings?.Footwear.Tick(0,false);
    }

    void CaptureRest()
    {
        if(restCaptured) return;
        restCaptured=true;
        chestRest=authoredRig && chest ? chest.localRotation : Quaternion.identity;
        headRest=authoredRig && head ? head.localRotation : Quaternion.identity;
        if(idleHair!=null)
        {
            hairRest=new Quaternion[idleHair.Length];
            for(int i=0;i<idleHair.Length;i++)hairRest[i]=idleHair[i]?idleHair[i].localRotation:Quaternion.identity;
        }
    }

    void ApplyPose(float breathe, float sway, float weight = 1)
    {
        CaptureRest();
        if (chest) chest.localRotation = chestRest * Quaternion.Euler(breathe, sway, sway * .3f);
        if (head) head.localRotation = headRest * Quaternion.Euler(-breathe * .45f, -sway * .65f, sway * .25f);
        if (HasArmRig)
        {
            // The captured rigs have identity local rest rotations. A slower
            // shoulder shift and a delayed wrist lead keep the feet planted.
            float shift = Mathf.Sin(time * .57f) * weight;
            float reach = Mathf.Sin(time * .57f - .4f) * weight;
            // Alternate a short glance with the relaxed forward gaze. The
            // pointer layer is added later by CameraController in actor space.
            float glance = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,Mathf.Sin(time*.59f)));
            head.localRotation *= Quaternion.Euler(new Vector3(1.5f,-6,2.2f) * (glance * weight));
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                idleArms[i * 2].localRotation = Quaternion.Euler(side * shift * 2, 0, side * breathe);
                idleArms[i * 2 + 1].localRotation = Quaternion.Euler(-side * reach * 2, sway, 0);
            }
        }
        if(idleHair!=null)
            for(int i=0;i<idleHair.Length;i++)
                if(idleHair[i])idleHair[i].localRotation=hairRest[i]*Quaternion.Euler(.30f*breathe,.28f*sway,.22f*sway);
    }

    void OnDestroy()
    {
        bodice?.Dispose();
        Stockings?.Dispose();
        Stockings=null;
        foreach (var materials in fabricMaterials.Values)
            foreach (var material in materials) if (material) { if (Application.isPlaying) Destroy(material); else DestroyImmediate(material); }
        fabricMaterials.Clear();
    }

    public void Tick(float dt)
    {
        if (Stockings == null) TickGrip(dt);
        Stockings?.body.BeforeAnimation();
        if (Idle || (HasArmRig && idleBlend > 0))
        {
            float step = Mathf.Min(dt,.05f);
            if (Idle) time += step;
            // Keep the phase when reversing a pause half-way through a blend.
            if (HasArmRig) idleBlend = Mathf.MoveTowards(idleBlend,Idle ? 1 : 0,step * 4);
            float weight = Mathf.SmoothStep(0,1,idleBlend);
            ApplyPose(Mathf.Sin(time * 1.6f) * .8f * weight, Mathf.Sin(time * .78f) * 1.35f * weight, weight);
        }
        // Apply the seated torso and hand contacts on top of the idle pose.
        Stockings?.Footwear.Tick(dt,Idle);
        bodice?.Tick(dt);
    }
}

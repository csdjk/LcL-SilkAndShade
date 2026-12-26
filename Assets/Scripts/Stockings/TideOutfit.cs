using System;
using UnityEngine;

// The drape writes its constraints at -100. Unwind the spring layer first,
// then let legacy Animation and DisplayDrape rebuild the pose before solving.
[DefaultExecutionOrder(-150)]
internal sealed class TideOutfit : MonoBehaviour
{
    const int Up = (int)StarTide.KatixiyaPart.Up;
    const float HemScale = .568f / HosieryStyle.ReferenceThighHem;
    const float FootHeight = .17f;
    SkinnedMeshRenderer actor;
    Camera viewCamera;
    Mesh source, bodyMesh;
    CharacterDrag motion;
    Vector4[] chart;
    Vector2 flex;
    Leg left, right;
    float kneeHeight;
    internal StockingInteraction Interaction { get; private set; }
    internal TideFootwear Footwear { get; private set; }
    internal TideStockings Stockings { get; private set; }
    internal bool Damaged => Index >= 0 && Interaction.Count > 0;
    internal int Index { get; private set; } = -1;
    internal float Gloss => Index < 0 ? 0 : Interaction.wardrobe.Gloss;
    internal bool Held => Interaction?.Held == true || Footwear?.Held == true || Stockings?.Held == true;
    internal bool Bare => Footwear?.Bare ?? false;
    internal bool CanTakeOffShoes => Footwear?.Supported ?? false;
    internal float Wind { set => motion.OutfitWind = value; }

    readonly struct Leg
    {
        public readonly Transform hip, knee, ankle;
        public Leg(Transform hip, Transform knee, Transform ankle)
        {
            this.hip = hip;
            this.knee = knee;
            this.ankle = ankle;
        }
        public float Bend => Mathf.Clamp01(3f * (1f - Vector3.Dot(
            (knee.position - hip.position).normalized, (ankle.position - knee.position).normalized)));
    }

    internal void Bind(SkinnedMeshRenderer renderer, Camera eye, FabricAudio audio)
    {
        actor = renderer;
        viewCamera = eye;
        source = actor.sharedMesh;
        if (actor.sharedMaterials[Up].shader.name != "WuwaURP/Up" || !source.isReadable)
            throw new InvalidOperationException("Tide wardrobe requires the readable Tide mesh and Up material.");
        bool fleur = actor.name == "Fleurdelys";
        // "body" keeps the bind normals needed for relief and picking.
        var rig = eye.GetComponent<WuwaURP.WuwaCamera>();
        bodyMesh = Instantiate(source);
        bodyMesh.name = actor.name + " / body";
        actor.sharedMesh = bodyMesh;
        Footwear = new TideFootwear(actor, rig, fleur);
        var part = Footwear.Body;
        motion = new CharacterDrag(transform, part);
        var toeFabric = WuwaURP.TideFabricMesh.Attach(rig, fleur);
        float scale = BuildChart(fleur, part);
        var surface = new StockingSurface(part, chart, Up, scale);
        surface.toeFabric = toeFabric;
        Stockings = new TideStockings(rig, eye, Footwear, right.knee, left.knee, chart);
        surface.tideStockings = Stockings;
        Interaction = new StockingInteraction(eye, surface, motion, audio, HemScale);
        Interaction.SetFabricVisible(false);
    }

    float BuildChart(bool fleur, StockingSurface.Part part)
    {
        chart = new Vector4[source.vertexCount];
        var bones = actor.bones;
        Transform Find(string name) => Array.Find(bones, b => b.name == name);
        left = new Leg(Find("Bip001LThigh"), Find("Bip001LCalf"), Find("Bip001LFoot"));
        right = new Leg(Find("Bip001RThigh"), Find("Bip001RCalf"), Find("Bip001RFoot"));
        if (!left.knee || !right.knee || !left.ankle || !right.ankle)
            throw new InvalidOperationException("Missing Tide leg bones on " + actor.name);
        var bind = part.poses[Array.IndexOf(bones, left.knee)].inverse;
        float scale = fleur ? .44885f / bind.m13 : 1;
        kneeHeight = bind.m13 * scale;
        if (bind.m03 < 0) (left, right) = (right, left);
        // This rig skins the instep to two auxiliary children of each foot.
        var leg = Array.ConvertAll(bones, t =>
            (fleur && (t.parent == left.ankle || t.parent == right.ankle || t.name.StartsWith("Bone_Other011"))) ||
            t.name.StartsWith("Bip001") &&
            (t.name.Contains("Thigh") || t.name.Contains("Calf") || t.name.Contains("Knee") ||
             t.name.EndsWith("Foot") || t.name.EndsWith("Toe0") || (fleur && t.name.Contains("Toe")) || t.name.Contains("_Leg_")));
        // Only the retained Up skin receives fabric. Shoe and ornament bones
        // follow the feet too, but their triangles have their own materials.
        foreach (int i in actor.sharedMesh.GetTriangles(Up))
        {
            if (chart[i].w != 0) continue;
            var p = part.BindPosition(i) * scale;
            if (!leg[part.weights[i].boneIndex0] || p.y > .82f) continue;
            chart[i] = WuwaURP.TideFabricMesh.Chart(p, fleur);
        }
        return scale;
    }

    internal void Select(int index)
    {
        if (index == Index) return;
        if (index < 0) Interaction.Cancel();
        Index = index;
        Interaction.SelectStyle(index);
        Interaction.SetFabricVisible(index >= 0);
        if (index >= 0) Interaction.SetTidePose(kneeHeight, flex);
    }

    internal void RestoreWardrobe(Wardrobe.Memory saved, bool worn)
    {
        if (saved == null)
        {
            Select(HosieryDefaults.Resolve(Interaction.wardrobe.styles, null));
            return;
        }

        // Reselecting a saved style would put fully removed stockings back on.
        Interaction.wardrobe.Restore(saved);
        Index = worn ? Interaction.wardrobe.Index : -1;
        Interaction.SetFabricVisible(worn);
        if (worn) Interaction.SetTidePose(kneeHeight, flex);
    }

    internal void SetGloss(float value)
    {
        if (Index < 0) return;
        Interaction.wardrobe.SetGloss(value);
    }

    internal bool ToggleFootwear()
    {
        if (!CanTakeOffShoes) return false;
        Footwear.SetRemoved(Bare ? 0 : 3);
        return true;
    }

    internal StockingSurface.Hit Pick(Vector2 pixel)
    {
        var hit = Interaction.Pick(pixel);
        var ray = viewCamera.ScreenPointToRay(pixel);
        if (CanTakeOffShoes) hit = Footwear.Pick(ray, hit);
        return Stockings.Pick(ray,hit);
    }

    internal StockingSurface.Hit PickGrip(Vector2 pixel, bool touch)
    {
        var hit = Pick(pixel);
        float shortSide = Mathf.Min(viewCamera.pixelWidth,viewCamera.pixelHeight);
        if (Footwear.Anklet)
            hit = Footwear.ClaspGrip(viewCamera,pixel,touch ? Mathf.Clamp(shortSide*.021f,8,16) : 3,hit);
        if (hit.hit) return hit;
        float radius = touch ? Mathf.Clamp(shortSide*.038f,14,48) : 4;
        var grip = new StockingSurface.FloorGrip(viewCamera,pixel,radius);
        Stockings.Folded.Consider(ref grip);
        Footwear?.Consider(ref grip);
        return grip.best;
    }

    internal int FootSide(StockingSurface.Hit hit)
    {
        if (!CanTakeOffShoes || !hit.hit || hit.hem) return 0;
        if (hit.sandalSide != 0) return hit.sandalSide;
        if (Footwear.Anklet || hit.part != Footwear.Body || Mathf.Abs(hit.bind.w) < .5f || hit.bind.y >= FootHeight) return 0;
        return hit.bind.w < 0 ? -1 : 1;
    }

    internal bool CanGrab(Vector2 pixel)
    {
        var hit = PickGrip(pixel,false);
        Stockings.Folded.Highlight(hit.foldedSide);
        return hit.foldedSide != 0 || FootSide(hit) != 0 || Interaction.CanGrab(hit);
    }

    internal void ResetMotion()
    {
        Footwear?.Cancel();
        Interaction.Cancel();
    }

    void Update() => motion?.BeforeAnimation();

    // When the idle loop crosses the feet, make room for the unfastened
    // straps on the inside. Pivot at the hip and keep the animated foot
    // orientation. CharacterDrag unwinds the offset before the next sample.
    void ClearFastenings()
    {
        float a = Footwear.Opening(1), b = Footwear.Opening(-1);
        float tips = Footwear.ToeClearance();
        if (a+b <= 0 && tips <= 0) return;
        Vector3 across = transform.right;
        Vector3 gap = left.ankle.position-right.ankle.position;
        float lateral = Vector3.Dot(gap,across);
        float room = Mathf.Clamp(.170f-lateral,0,.113f)
            * Mathf.SmoothStep(1,0,Mathf.InverseLerp(.105f,.288f,gap.magnitude));
        if (room <= 0 && tips <= 0) return;
        room /= Mathf.Max(1,a+b);
        void Step(Leg leg,float amount)
        {
            if (amount == 0) return;
            var span = leg.ankle.position-leg.hip.position;
            var orientation = leg.ankle.rotation;
            var turn = Quaternion.FromToRotation(span,span+across*amount);
            motion.Turn(leg.hip,turn*leg.hip.rotation);
            motion.Turn(leg.ankle,orientation);
        }
        Step(left,Mathf.Max(tips,room*a));
        Step(right,-Mathf.Max(tips,room*b));
    }

    // Resolve the animated legs before TideFloor measures their contact.
    // Moving the hips after alignment would briefly sink a crossing sole.
    void LateUpdate()
    {
        if (Footwear != null && !Footwear.Anklet) ClearFastenings();
    }

    internal void Solve(float dt, Vector2 pixel)
    {
        Stockings.Prepare();
        Interaction.Update(pixel, false);
        Footwear?.Tick(dt,Stockings);
        Stockings.UpdateContacts();
        if (Index >= 0)
        {
            flex = Vector2.Lerp(flex, new Vector2(left.Bend, right.Bend), 1f - Mathf.Exp(-18f * dt));
            Interaction.SetTidePose(kneeHeight, flex);
        }
    }

    void OnDisable()
    {
        if (Interaction != null) ResetMotion();
    }
    void OnDestroy()
    {
        if (Interaction != null) Interaction.Dispose();
        Stockings?.Dispose();
        Footwear?.Dispose();
        if (bodyMesh) Destroy(bodyMesh);
        if (actor && source) actor.sharedMesh = source;
    }
}

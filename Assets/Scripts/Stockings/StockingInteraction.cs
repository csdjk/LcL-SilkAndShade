using System;
using UnityEngine;

public sealed class StockingInteraction : IDisposable
{
    readonly Camera camera;
    readonly StockingSurface surface;
    internal readonly Footwear Footwear;
    internal void ToggleFootwear() => panel.ToggleFootwear();
    readonly StockingDamage damage = new StockingDamage();
    readonly StockingPatch patch;
    readonly TornYarn yarn;
    readonly StockingHemDrag hem;
    YaePickup detachedHem;
    internal YaeFoldedStockings Folded => surface.fitted?.Folded ?? surface.tideStockings?.Folded;
    internal readonly FabricAudio audio;
    readonly WardrobePanel panel;
    public readonly Wardrobe wardrobe;
    public readonly CharacterDrag body;
    Vector2 origin, last;
    Plane dragPlane;
    Vector3 start, stockingDrag;
    float nextHover, highlightAfter, hemPointerSpeed;
    internal StockingSurface.Hit HoverHit { get; private set; }
    Vector4 hemGrip;
    bool suppressHighlight;
    bool fabricVisible = true;
    internal int StyleIndex => fabricVisible ? wardrobe.Index : -1;

    internal void CaptureScreenshot() => panel.Capture();
    internal bool CloseOpenPanel() => panel.CloseOpenPanel();
    internal void ToggleInterface() => panel.ToggleVisibility();
    internal void SetCharacterLoading(bool value) => panel.SetCharacterLoading(value);
    internal void SetCharacter(string id, StarRailWardrobeActor alternate, ShowcaseActor exhibit) => panel.SetCharacter(id, alternate, exhibit);
    internal void TickPanel() => panel?.Tick();
    internal void SetWallpaperPresentation(bool interactive) => panel.SetWallpaperPresentation(interactive);
    internal void CaptureWallpaperControls(WallpaperSnapshot state) => panel.CaptureWallpaperControls(state);
    internal void RestoreWallpaperControls(WallpaperSnapshot state) => panel.RestoreWallpaperControls(state);

    internal void SuppressHighlight(bool value)
    {
        suppressHighlight = value;
        if (value) Footwear.Sandals?.Highlight(default);
    }
    public void UnlockAudio() => audio.Unlock();
    internal void SetTidePose(float knee, Vector2 bend) => patch.SetTidePose(knee, bend);
    public int Count => damage.Count;
    public bool Held => hem.Held || patch.Held || body.Held;

    internal YaePickup TakeDetachedHem()
    {
        var pickup=detachedHem;
        detachedHem=null;
        return pickup;
    }

    public StockingInteraction(Camera camera, Transform actor, CharacterDrag character = null)
        : this(camera, new StockingSurface(actor), character ?? new CharacterDrag(actor), null)
    {
        panel = new WardrobePanel(camera, this, actor.Find("Lining").GetComponent<SkinnedMeshRenderer>());
    }

    internal StockingInteraction(Camera camera, StockingSurface surface, CharacterDrag character, FabricAudio sharedAudio, float hemScale = 1f, Vector2 bootTops = default)
    {
        this.camera = camera;
        this.surface = surface;
        Footwear = new Footwear(surface, character);
        character.BindBodice(surface);
        Footwear.InstallYaeLegs();
        var fabric = surface.fitted != null ? surface.fitted.Fabric : surface;
        patch = new StockingPatch(fabric, damage);
        yarn = new TornYarn(fabric, damage);
        audio = sharedAudio ?? new FabricAudio(camera);
        wardrobe = new Wardrobe(damage, patch, hemScale, bootTops, surface.fitted, surface.tideStockings);
        surface.tideStockings?.Bind(this);
        surface.fitted?.Bind(wardrobe,patch);
        hem = new StockingHemDrag(camera, patch, wardrobe, yarn);
        body = character;
    }

    internal void ToggleTPose()
    {
        Cancel();
        body.ToggleTPose();
    }

    public void SelectStyle(int index)
    {
        Folded?.CompleteReturns();
        Cancel();
        if (index == -1)
        {
            if (Footwear.Bare) Footwear.SetBare(true);
            SetFabricVisible(false);
            panel?.Refresh();
            return;
        }
        wardrobe.Select(index);
        if (panel != null && !fabricVisible) SetFabricVisible(true);
        yarn.SetHemCoverage(wardrobe.Current.Top, wardrobe.HemOffsets);
        yarn.Update(0, patch);
        panel?.Refresh();
    }

    internal void SetFabricVisible(bool visible)
    {
        fabricVisible = visible;
        yarn.SetVisible(visible);
        if (visible) patch.Sync();
        else
        {
            Folded?.CompleteReturns();
            surface.body.SetHemCoverage(1, default, default, false);
            if (surface.NeedsLegShading && surface.fitted==null) patch.ShowBareLegs();
            else surface.ApplyFabricBlock(null);
        }
    }

    public void ReleaseAll() => body.skirt.Clear();
    public void ReleasePin(int index)
    {
        if (index < body.skirt.Count)
            body.skirt.Unpin(body.skirt.PinId(index));
    }

    public bool CanGrab(StockingSurface.Hit hit)
    {
        return (fabricVisible && (hit.hem || hit.cloth)) || body.CanGrabGarment(hit);
    }

    public void Pin()
    {
        if (body.Pin())
        {
            audio.End(false,true);
        }
    }

    // During a drop the held item is in front of the target by design.
    internal StockingSurface.Hit PickLeg(Vector2 pixel) =>
        surface.Pick(camera.ScreenPointToRay(pixel),damage,wardrobe.HemOffsets,hemGrip);

    public StockingSurface.Hit Pick(Vector2 pixel)
    {
        var ray=camera.ScreenPointToRay(pixel);
        var hit=surface.Pick(ray,damage,wardrobe.HemOffsets,hemGrip);
        if (StyleIndex < 0) hit.cloth=hit.hem=false;
        if(Footwear.Sandals!=null && Footwear.Sandals.TryPick(ray,ref hit,Footwear.IsYaeFoot(hit))) return hit;
        if(surface.fitted!=null && !surface.fitted.IsCloth(hit.part))
        {
            // An unmapped costume edge can move the cuff, but must never
            // send its original triangle index to the cloth solver.
            hit.cloth=false;
            hit.hem &= hit.part==surface.body && wardrobe.Current.FullLength && hit.bind.y>=YaeLegMesh.Hem;
        }
        return hit;
    }

    void SyncHem()
    {
        float lift = hem.EdgeOffset;
        hemGrip = lift == 0 && hem.Tension == 0 ? Vector4.zero :
            new Vector4(hem.GripU, hem.Bind.w, lift, hem.Tension);
        patch.SetHemState(wardrobe.HemOffsets, hemGrip);
        yarn.SetHemGrip(hemGrip);
    }
    Vector3 PlanePoint(Vector2 pixel)
    {
        var ray = camera.ScreenPointToRay(pixel);
        return dragPlane.Raycast(ray, out float d) ? ray.GetPoint(d) : start;
    }

    internal void CatchToe(int index,Vector2 pixel)
    {
        int side=index==0 ? -1 : 1;
        var grip=surface.Tide ? surface.tideStockings.ToeGrip(side) : surface.fitted.ToeGrip(side);
        Begin(grip,pixel,true);
    }

    public void Begin(StockingSurface.Hit hit, Vector2 pixel) => Begin(hit,pixel,false);

    void Begin(StockingSurface.Hit hit, Vector2 pixel,bool catchingToe)
    {
        if (!CanGrab(hit))
            return;

        bool stocking = hit.hem || hit.cloth;
        origin = last = pixel;
        dragPlane = new Plane(camera.transform.forward, hit.world);
        start = PlanePoint(pixel);
        if (hit.hem) Folded?.Begin(hit.bind.w,camera,hit.world);
        if (hit.hem)
        {
            patch.Stop();
            hemPointerSpeed = 0;
            hem.Begin(hit, pixel,catchingToe);
        }
        else if (hit.cloth)
        {
            stockingDrag = Vector3.zero;
            patch.Begin(hit);
        }
        else
        {
            if (fabricVisible) patch.Stop();
            body.Begin(hit);
        }

        audio.Begin(stocking);
    }

    public void Drag(Vector2 pixel, bool pressed)
    {
        if (!Held) return;
        if (hem.Held && pressed) Folded?.Sample(hem.Bind.w,pixel-origin);
        if (hem.Held && hem.Drag(pressed ? pixel : hem.ReleasePixel(last)))
        {
            SyncHem();
            stockingDrag = Vector3.zero;
            patch.Begin(hem.Grip);
        }
        if (!pressed)
        {
            if (hem.Held)
            {
                hem.Release(false);
                SyncHem();
                body.stockingLegs.Release(false);
            }
            else if (body.Held) body.Release();
            else
            {
                patch.Release();
                body.stockingLegs.Release(false);
            }
            audio.End(false);
            return;
        }

        float dt = Mathf.Max(Time.unscaledDeltaTime,.001f);
        float speed = (pixel-last).magnitude/(dt*camera.pixelHeight);
        last = pixel;
        Vector3 delta = PlanePoint(pixel)-start;
        if (body.Held) body.Drag(delta);
        else if (patch.Held) stockingDrag = delta;
        if (hem.Held) hemPointerSpeed = speed;
        else audio.Drag(speed, patch.Held ? patch.Tension : 0, dt);
    }

    public void Update(Vector2 pixel, bool allowHover)
    {
        // Match the fixed-step solver budget during slow frames and offline capture.
        float frameTime = Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
        float dt = Mathf.Min(.05f, frameTime);
        if (fabricVisible) TickStockings(dt, frameTime);
        else body.Tick(dt, frameTime);
        audio.Tick(dt,Held);
        UpdateHover(pixel, allowHover);
        panel?.Tick();
    }

    void TickStockings(float dt, float frameTime)
    {
        hem.Tick(Mathf.Min(.2f, frameTime));
        if(hem.ClearedToe)
        {
            float side=hem.Bind.w;
            hem.Release(true);
            body.stockingLegs.Release(false);
            audio.End(false);
            wardrobe.RemoveStocking(side);
            SyncHem();
            int index=side<0 ? 0 : 1;
            if(surface.tideStockings!=null) surface.tideStockings.TakeOff(index,last);
            else detachedHem=surface.fitted?.Folded.TakeOff(this,camera,index,last);
        }
        Folded?.Tick(dt,hem.MovingSide);
        if(surface.fitted!=null)
        {
            float side=hem.Held ? hem.Bind.w : 0;
            Footwear.Sandals.SetCuff(side,wardrobe.HemHeight(side));
        }
        SyncHem();
        if (hem.Held)
            audio.Drag(Mathf.Max(.20f * hemPointerSpeed, hem.SlipSpeed), hem.Tension, dt);
        bool bracing = patch.Held && !body.ShowingTPose;
        Vector3 baseContact = Vector3.zero;
        if (bracing)
        {
            baseContact = patch.SkinContact;
            body.stockingLegs.Pull(patch.BindPoint, stockingDrag, patch.RelativeTension(stockingDrag.magnitude));
        }
        else if (hem.Held && !body.ShowingTPose)
            body.stockingLegs.Pull(hem.Bind, hem.LegTravel, .62f * hem.Tension);
        body.Tick(dt, frameTime);
        if (patch.Active)
        {
            patch.Follow(body.ShowingTPose);
            if (patch.Held)
            {
                // The drag already displaced this part of the leg. Only the
                // remaining screen-plane travel stretches the fabric itself.
                Vector3 motion = bracing ? Vector3.ProjectOnPlane(patch.Anchor - baseContact, dragPlane.normal) : Vector3.zero;
                if (patch.Pull(stockingDrag - motion, stockingDrag.magnitude, frameTime))
                {
                    body.stockingLegs.Release(true);
                    audio.End(true);
                    highlightAfter = Time.unscaledTime + .24f;
                }
            }
            patch.Tick(dt);
        }
        else
        {
            if (surface.body.HasPressure) patch.ApplyBody();
            if (!body.Held && !hem.Held)
            {
                patch.PrepareIdle();
                yarn.PrepareIdle();
            }
        }

        yarn.SetHemCoverage(wardrobe.Current.Top, wardrobe.HemOffsets);
        yarn.Update(dt, patch);
    }

    void UpdateHover(Vector2 pixel, bool allowHover)
    {
        var shoes = Footwear.Sandals;
#if !UNITY_WEBGL || UNITY_EDITOR
        if (shoes == null) return;
#endif
        if (!allowHover || Held)
        {
            HoverHit = default;
            nextHover = 0;
            shoes?.Highlight(default);
        }
        else if (Time.unscaledTime >= nextHover)
        {
            // Share the skinned mesh pick between the cursor and shoe highlight.
            HoverHit = Pick(pixel);
            shoes?.Highlight(suppressHighlight || patch.Active || Time.unscaledTime < highlightAfter ? default : HoverHit);
            nextHover = Time.unscaledTime + .055f;
        }
    }

    public void Cancel()
    {
        TakeDetachedHem()?.Drop(Vector3.zero);
        surface.tideStockings?.Cancel();
        hem.Release(true);
        Footwear.Sandals?.SetCuff(0,0);
        if (fabricVisible) SyncHem();
        body.BeforeAnimation();
        body.stockingLegs.Clear();
        if (!surface.Tide) Footwear.Tick(0,false);
        body.Release();
        body.ResetOutfit();
        if (fabricVisible) patch.Stop();
        audio.Cancel();
        Footwear.Sandals?.Highlight(default);
        HoverHit = default;
        nextHover = highlightAfter = 0;
    }

    public void Undo()
    {
        if (StyleIndex < 0) return;
        Cancel();
        damage.Undo();
        yarn.Update(0, patch);
        patch.Sync();
        panel?.Tick();
    }

    public void Repair()
    {
        if (StyleIndex < 0) return;
        Cancel();
        damage.Repair();
        yarn.Update(0, patch);
        patch.Sync();
        panel?.Tick();
    }

    public void Dispose()
    {
        hem.Release(true);
        Footwear.Dispose();
        yarn.Dispose();
        body.Bodice?.Dispose();
        patch.Dispose();
        damage.Dispose();
        body.BeforeAnimation();
        if (panel != null) { panel.Dispose(); audio.Dispose(); }
    }
}

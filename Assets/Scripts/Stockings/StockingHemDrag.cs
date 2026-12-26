using UnityEngine;

// Keep ownership of the cuff from pointer-down until release. Passing over
// the other leg, a hole, or bare skin during the drag cannot start a tear.
internal sealed class StockingHemDrag
{
    readonly Camera camera;
    readonly StockingPatch patch;
    readonly Wardrobe wardrobe;
    readonly TornYarn yarn;
    Vector2 origin, screenUp, lastPixel;
    Vector3 radial;
    float knee, upperScale, lowerScale, minimumScale, gripHeight, gripMaterial, rollDepth;
    float contactTarget, projectionOffset, rawTop, previousTarget, startContact;
    float band, velocity, slipDirection, slipSpeed, previousDt = 1f / 60f;
    float releaseTime, releasedBand, releasedOffset, releasedTension, releaseTravel, toeTime;
    bool settling, clearingToe, guided, hiddenGrip;
    float hiddenDepth;
    float heldStretch;
    bool AroundFoot => wardrobe.Tide!=null || (wardrobe.Fitted!=null && wardrobe.Fitted.Unshod(Bind.w));
    bool Seating => guided && (wardrobe.Fitted?.Folded ?? wardrobe.Tide?.Folded)?.Seating(Bind.w)==true;
    internal float MovingSide => Held || settling ? Bind.w : 0;

    public float GripU { get; private set; }
    public float LocalOffset { get; private set; }
    // The fingers hold a few courses of cloth even after the rest catches
    // up. This affects the rim, never the pointer position or saved height.
    internal float EdgeOffset => LocalOffset + heldStretch * Mathf.Clamp01(1-Mathf.Abs(LocalOffset)/.045f);
    public float Tension { get; private set; }
    public float SlipSpeed => Held ? slipSpeed : 0;
    public bool Held { get; private set; }
    internal bool ClearedToe => Held && toeTime>0 && (rawTop<-.014f || toeTime>=.11f);
    bool sliding, rolledGrip;
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void LcLTrackHemRelease(int active);
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern int LcLReadHemRelease(out float x, out float y);
#endif

    void SetHeld(bool value)
    {
        if (Held == value) return;
        Held = value;
#if UNITY_WEBGL && !UNITY_EDITOR
        LcLTrackHemRelease(value ? 1 : 0);
#endif
    }

    public Vector2 ReleasePixel(Vector2 lastHeld)
    {
        // The input system may have coalesced a release and a later cursor move.
#if UNITY_WEBGL && !UNITY_EDITOR
        if (LcLReadHemRelease(out float x, out float y) != 0)
            return new Vector2(x * Screen.width, y * Screen.height);
#endif
        return lastHeld;
    }

    public StockingSurface.Hit Grip { get; private set; }
    public Vector4 Bind => Grip.bind;

    public StockingHemDrag(Camera camera, StockingPatch patch, Wardrobe wardrobe, TornYarn yarn)
    {
        this.camera = camera;
        this.patch = patch;
        this.wardrobe = wardrobe;
        this.yarn = yarn;
    }

    public void Begin(StockingSurface.Hit hit, Vector2 pixel,bool catchingToe=false)
    {
        float nextU = StockingDamage.U(hit.bind);
        float carry = settling && !catchingToe
            ? HosieryStyle.GripOffset(hit.bind.w, nextU, new Vector4(GripU, Bind.w, EdgeOffset, Tension))
            : 0;
        clearingToe = settling = sliding = false;
        toeTime=0;
        velocity = slipDirection = slipSpeed = heldStretch = 0;
        Grip = hit;
        GripU = nextU;
        origin = lastPixel = pixel;
        gripHeight = contactTarget = hit.bind.y;
        band = catchingToe ? YaeStockings.ToePocket : wardrobe.HemHeight(Bind.w);
        hiddenGrip=wardrobe.Current.FullLength && band>=(wardrobe.Tide!=null ? TideStockings.Tucked : YaeLegMesh.Hem);
        guided = wardrobe.Tide!=null || catchingToe || hiddenGrip || (AroundFoot && band < wardrobe.Current.Top-.001f);
        float startingContact = band + carry;
        rawTop = previousTarget = startingContact;
        gripMaterial = HosieryStyle.MaterialHeight(gripHeight, wardrobe.Current.Top, startingContact);
        rolledGrip = wardrobe.Current.Top - gripMaterial > wardrobe.Current.GripLength;
        // A thick bundle is held through its layers. Keep the same place in its
        // cross section while it rolls out, rather than changing to a lower yarn.
        rollDepth = (startingContact - gripHeight) / HosieryStyle.FoldWidth(wardrobe.Current.Top - startingContact);
        hiddenDepth=startingContact-gripHeight;
        startContact = ContactHeight(startingContact);
        knee = patch.KneeHeight(Bind.w);
        LocalOffset = carry;
        Tension = Mathf.Clamp01(Mathf.Abs(carry) / Breakaway(band, Mathf.Sign(carry)));
        radial = hit.world - patch.LegCenter(Bind.w, gripHeight);
        // Measure the projected pixels per metre on each bone at the grip depth.
        // This also works after camera zoom, rotation and a change of pose.
        const float span = .1f;
        Vector2 center = Project(knee);
        Vector2 upper = (Project(knee + span) - center) / span;
        Vector2 lower = (center - Project(knee - span)) / span;
        Vector2 direction = upper.normalized + lower.normalized;
        screenUp = direction.sqrMagnitude > .01f ? direction.normalized : Vector2.up;
        Vector2 screenSpan = camera.WorldToScreenPoint(hit.world + camera.transform.up * span);
        Vector2 projectedContact=camera.WorldToScreenPoint(hit.world);
        minimumScale = Mathf.Max(1f, (screenSpan - projectedContact).magnitude / span * .35f);
        upperScale = Mathf.Max(minimumScale, Vector2.Dot(upper, screenUp));
        lowerScale = Mathf.Max(minimumScale, Vector2.Dot(lower, screenUp));
        projectionOffset = Vector2.Dot(Project(gripHeight) - pixel, screenUp);
        SetHeld(true);
    }

    Vector2 Project(float height)
    {
        if(wardrobe.Tide!=null && height<.05f)
            return camera.WorldToScreenPoint(wardrobe.Tide.ToePoint(Bind.w,GripU,height));
        if(wardrobe.Fitted!=null)
            return camera.WorldToScreenPoint(wardrobe.Fitted.Contact(Bind.w,GripU,height));
        // Resample the current leg surface: a thigh radius or world-space
        // radial captured at mouse-down is wrong once the cuff reaches the calf.
        if (!yarn.TryHemContact(Bind.w, GripU, height, out Vector3 world))
            world = patch.LegCenter(Bind.w, height) + radial;
        return camera.WorldToScreenPoint(world);
    }

    float ContactHeight(float hem)
    {
        float top = wardrobe.Current.Top;
        // Gradually gather the material above the hand. This map is
        // monotone so the same solver also handles immediate reversals.
        if(hiddenGrip)
        {
            float drop=gripHeight+hiddenDepth-hem;
            return hem-hiddenDepth*Mathf.Clamp01(1-drop/(hiddenDepth+.075f));
        }
        float contact=rolledGrip ? hem - rollDepth * HosieryStyle.FoldWidth(top - hem)
                                 : HosieryStyle.WornHeight(gripMaterial, top, hem);
        // The last rolled courses run out of room at the toe seam.
        return AroundFoot ? Mathf.Lerp(hem,contact,Mathf.SmoothStep(0,1,hem/.15f)) : contact;
    }

    float HemAtContact(float height)
    {
        // Solve the same material mapping used to draw the cuff. Moving H by
        // the pointer's distance directly made compressed courses lag the hand.
        const float low = 0;
        float high = Mathf.Max(.85f, wardrobe.HighHem + .01f);
        float bottom = ContactHeight(low), top = ContactHeight(high);
        if (height < bottom)
            return low + (height - bottom) * .01f / Mathf.Max(.00001f, ContactHeight(low + .01f) - bottom);
        if (height > top)
            return high + (height - top) * .01f / Mathf.Max(.00001f, top - ContactHeight(high - .01f));
        float a = low, b = high;
        for (int i = 0; i < 20; ++i)
        {
            float middle = .5f * (a + b);
            if (ContactHeight(middle) < height) a = middle;
            else b = middle;
        }
        return .5f * (a + b);
    }

    float PointerHeight(Vector2 pixel)
    {
        float desired = Vector2.Dot(pixel, screenUp) + projectionOffset;
        if(AroundFoot)
        {
            // A vertical projection folds back on itself on the sole. Once
            // past the ankle, accept travel either down or towards the toes.
            const float ankle=.15f;
            Vector2 pivot=Project(ankle);
            Vector2 heading=Project(YaeStockings.Toe)-pivot;
            Vector2 pull=pixel+screenUp*projectionOffset-pivot;
            float down=Vector2.Dot(pivot,screenUp)-desired;
            float span=Mathf.Max(.114f*lowerScale,heading.magnitude);
            if(gripHeight<ankle)
            {
                // Resuming a roll on the instep must preserve its depth,
                // even when the toe is foreshortened in the camera.
                Vector2 delta=pixel-origin;
                float travel=-Vector2.Dot(delta,screenUp);
                if(travel>=0) travel=Mathf.Max(travel,Vector2.Dot(delta,heading.normalized));
                float scale=span/ankle;
                if(guided && travel<0 && startContact<ankle)
                {
                    // The instep can fill most of the vertical distance to
                    // the ankle. Measure the remaining rise at the grabbed
                    // course, with a lower bound for a foreshortened view.
                    float rise=Vector2.Dot(pivot-Project(startContact),screenUp);
                    scale=Mathf.Max(.65f*lowerScale,rise/(ankle-startContact));
                }
                float h=startContact-travel/scale;
                if(h<=ankle) return h;
                desired=Vector2.Dot(pivot,screenUp)+(h-ankle)*(guided ? scale : lowerScale);
            }
            else if(down>=0)
            {
                float along=Mathf.Max(down,Vector2.Dot(pull,heading.normalized));
                return ankle*(1-along/span);
            }
        }
        float height = contactTarget;
        // A few local projection corrections account for perspective, calf
        // taper and the leg reaction. Outside the foot, extrapolate the end
        // tangent so a final release can still complete the removal gesture.
        for (int i = 0; i < 3; ++i)
        {
            float sample = Mathf.Clamp(height, .06f, .81f);
            Vector2 projected = Project(sample);
            float error = desired - Vector2.Dot(projected, screenUp);
            if (Mathf.Abs(error) < .025f) return sample;
            float step = error > 0 ? .006f : -.006f;
            float scale = Vector2.Dot(Project(sample + step) - projected, screenUp) / step;
            if (scale < minimumScale * .5f) scale = sample >= knee ? upperScale : lowerScale;
            height = sample + error / scale;
        }
        return height;
    }

    // Returns true once when a sideways pull starts on actual fabric. Wait for
    // a centimetre of travel before choosing, then keep the gesture locked.
    public bool Drag(Vector2 pixel)
    {
        // A hovering leg moves even while the mouse is still. Stick to the
        // last requested course until the user actually moves the pointer.
        if(guided && pixel==lastPixel) return false;
        lastPixel=pixel;
        Vector2 travel = pixel - origin;
        float along = Vector2.Dot(travel, screenUp);
        if(Seating)
        {
            // Count upward travel during the short alignment, without
            // letting the incoming downward stroke immediately unseat it.
            if(along<0) origin+=screenUp*along;
            along=Mathf.Max(0,along);
            contactTarget=along==0 ? startContact : AroundFoot ? PointerHeight(pixel) : startContact+along/lowerScale;
            rawTop=HemAtContact(contactTarget);
            sliding=along>2;
            return false;
        }
        float startScale = gripHeight >= knee ? upperScale : lowerScale;
        contactTarget = PointerHeight(pixel);
        rawTop = HemAtContact(contactTarget);
        if (!sliding)
        {
            float threshold = Mathf.Max(2f, startScale * (hiddenGrip ? .012f : guided ? .004f : .012f));
            if (travel.sqrMagnitude < threshold * threshold)
            {
                if(!hiddenGrip) SetGripShape(BoundedTarget);
                return false;
            }
            float across = Mathf.Abs(travel.x * screenUp.y - travel.y * screenUp.x);
            bool lateral=hiddenGrip ? along>=0 || across > -along : across > 1.7f * Mathf.Abs(along);
            if(hiddenGrip && lateral && !Grip.cloth) return false;
            if (Grip.cloth && (!AroundFoot || gripHeight>.175f) && lateral)
            {
                Release(true);
                return true;
            }
            sliding = true;
        }
        return false;
    }

    // Static friction holds the far side of the opening until the grip has
    // stretched the knit. Running friction is lower, so the band can catch up.
    float Breakaway(float height, float direction)
    {
        float overKnee = Mathf.Clamp01(1f - Mathf.Abs(height - knee) / .083f);
        float overCalf = Mathf.Clamp01(1f - Mathf.Abs(height - (knee - .14f)) / .095f);
        float rolled = Mathf.InverseLerp(wardrobe.Current.Top, wardrobe.LowerHem(Bind.w), height);
        if(AroundFoot && height<.23f)
        {
            float heel=1-Mathf.SmoothStep(0,1,Mathf.Abs(height-.085f)/.048f);
            return Mathf.Lerp(.005f,.044f,Mathf.SmoothStep(0,1,height/.23f))+.009f*heel;
        }
        return .037f + .022f * Mathf.SmoothStep(0, 1, overKnee)
            + (direction > 0 ? .014f : .007f) * Mathf.SmoothStep(0, 1, overCalf) + .007f * rolled;
    }

    float BoundedTarget => Mathf.Clamp(rawTop, wardrobe.LowerHem(Bind.w) - .065f, wardrobe.HighHem + .05f);

    void AdvanceBand(float target, float h)
    {
        float stretch = target - band;
        float direction = Mathf.Sign(stretch);
        float staticStretch = Breakaway(band, direction);
        if (slipDirection * stretch <= 0f)
        {
            velocity = 0;
            if (Mathf.Abs(stretch) < staticStretch)
            {
                slipDirection = 0;
                return;
            }
            slipDirection = direction;
        }

        // Integrate the spring and viscous damping with small substeps. As
        // soon as friction arrests this slip, the opening sticks again.
        float kineticStretch = .36f * staticStretch;
        float spring = 850f * (stretch - slipDirection * kineticStretch);
        velocity = (velocity + spring * h) / (1f + 21f * h);
        if (velocity * slipDirection <= 0)
        {
            velocity = slipDirection = 0;
            return;
        }

        float next = band + velocity * h;
        if ((target - next) * slipDirection <= 0)
        {
            next = target;
            velocity = slipDirection = 0;
        }
        // At the yarn's extension limit a fast hand has to carry the band.
        next = Mathf.Clamp(next, target - .078f, target + .078f);
        band = Mathf.Clamp(next, wardrobe.LowerHem(Bind.w), wardrobe.HighHem);
        if (band != next) velocity = slipDirection = 0;
    }

    void AdvanceHeld(float dt)
    {
        float target = BoundedTarget;
        float previousBand = band;
        int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 180f), 1, 36);
        float h = dt / steps;
        for (int i = 1; i <= steps; ++i)
            AdvanceBand(Mathf.Lerp(previousTarget, target, (float)i / steps), h);
        previousTarget = target;
        slipSpeed = Mathf.Abs(band - previousBand) / Mathf.Max(.0001f, dt);
        wardrobe.SlideHem(Bind.w, band);
        SetGripShape(target);
    }

    void SetGripShape(float target)
    {
        float stretch = target - band;
        LocalOffset = Mathf.Clamp(stretch, wardrobe.LowerHem(Bind.w) - .013f - band, wardrobe.HighHem + .01f - band);
        if(AroundFoot && band<.16f)
        {
            float give=Mathf.Lerp(.004f,.038f,Mathf.SmoothStep(0,1,band/.16f));
            LocalOffset=Mathf.Clamp(LocalOffset,Mathf.Max(-give,-band+.0001f),give);
        }
        Tension = Mathf.Clamp01(Mathf.Abs(stretch) / Breakaway(band, Mathf.Sign(stretch)));
    }

    // Move the pinched course before the far side of the elastic. The pull
    // spreads around the leg through HemArc. Reduce both delay and extension
    // near the toes, where only a few courses are available to stretch.
    void Guide(float dt)
    {
        bool waiting=(sliding || settling) && wardrobe.Tide!=null && wardrobe.Tide.PreparePull(Bind.w,rawTop);
        float target=Mathf.Clamp(rawTop,wardrobe.LowerHem(Bind.w),wardrobe.HighHem);
        float previous=band;
        float pinch=band+LocalOffset;
        if((target-band)*velocity<0) velocity=0;
        float leg=Mathf.SmoothStep(0,1,band/.22f);
        float speed=Mathf.Lerp(1.16f,2.05f,leg);
        float delay=Mathf.Lerp(.047f,.082f,leg);
        band=Mathf.SmoothDamp(band,target,ref velocity,delay,speed,dt);
        if(Mathf.Abs(target-band)<.00025f)
        {
            band=target;
            velocity=0;
        }
        slipSpeed=Mathf.Abs(band-previous)/dt;
        wardrobe.SlideHem(Bind.w,band);
        if(Held)
        {
            float limit=Mathf.Lerp(.009f,.045f,leg);
            pinch=Mathf.MoveTowards(pinch,target,1.4f*speed*dt);
            SetGripShape(band+Mathf.Clamp(pinch-band,-limit,limit));
            // Reverse by unloading the previous pinch first. Both the toe
            // seam and the fully stretched top run out of slack.
            float slack=.015f*Mathf.SmoothStep(0,1,(band-.065f)/.135f)
                *Mathf.SmoothStep(0,1,(wardrobe.Current.Top-band)/.08f);
            heldStretch=Mathf.Clamp(heldStretch+.44f*(target-previousTarget),-slack,slack);
            previousTarget=target;
            Tension=Mathf.Max(Tension,Mathf.Abs(heldStretch)/.04f);
        }
        else
        {
            // As the back catches up, let go of the pinch without letting
            // the front edge travel beyond the last requested course.
            LocalOffset=Mathf.Clamp(pinch-band,Mathf.Min(0,target-band),Mathf.Max(0,target-band));
            heldStretch=Mathf.MoveTowards(heldStretch,0,.104f*dt);
            Tension=Mathf.MoveTowards(Tension,0,8*dt);
            settling=waiting || band!=target || LocalOffset!=0 || Tension!=0 || heldStretch!=0;
            if(!settling && clearingToe)
            {
                wardrobe.RemoveStocking(Bind.w);
                clearingToe=false;
            }
        }
    }

    public void Tick(float dt)
    {
        if (dt <= 0) return;
        previousDt = Mathf.Min(dt, .2f);
        if(Seating) return;
        if (Held && sliding)
        {
            if(guided) Guide(previousDt);
            else AdvanceHeld(previousDt);
            // Leave a short reversal window at the very last course. A
            // continued pull clears it immediately, without waiting for up.
            toeTime=AroundFoot && band<=YaeStockings.Toe+.0005f && rawTop<.009f
                ? toeTime+previousDt : 0;
        }
        else if(settling && guided) Guide(previousDt);
        else if (settling)
        {
            // The pinch relaxes almost completely in a quarter of a second.
            // Only a few millimetres of residual garment motion survive release.
            releaseTime += dt;
            float t = (clearingToe ? 32f : 23f) * releaseTime;
            float remaining = t < 8f ? (1f + t) * Mathf.Exp(-t) : 0;
            band = releasedBand + releaseTravel * (1f - remaining);
            wardrobe.SlideHem(Bind.w, band);
            LocalOffset = releasedOffset * remaining;
            Tension = releasedTension * remaining;
            settling = remaining > 0;
            if(clearingToe && !settling)
            {
                wardrobe.RemoveStocking(Bind.w);
                clearingToe=false;
            }
        }
    }

    public Vector2 HandPixel
    {
        get
        {
            return Project(ContactHeight(band + LocalOffset));
        }
    }
    public Vector3 LegTravel => patch.LegCenter(Bind.w, ContactHeight(band + LocalOffset))
                              - patch.LegCenter(Bind.w, ContactHeight(band));

    public void Release(bool cancel)
    {
        if (!Held && !cancel) return;
        clearingToe=settling=false;
        if (Held && !cancel)
        {
            if(guided)
            {
                clearingToe=sliding && AroundFoot && rawTop<.009f;
                if(clearingToe) rawTop=YaeStockings.Toe;
                settling=sliding || LocalOffset!=0 || Tension!=0;
            }
            else if (sliding && wardrobe.Fitted==null && rawTop < wardrobe.LowerHem(Bind.w) - .075f)
                wardrobe.RemoveStocking(Bind.w);
            else
            {
                // A touch may report its last movement only at finger-up.
                if (sliding && !Mathf.Approximately(previousTarget, BoundedTarget))
                    AdvanceHeld(previousDt);
                releasedBand = band;
                releasedOffset = LocalOffset;
                releasedTension = Tension;
                float coast = Mathf.Min(Mathf.Abs(velocity) * .018f, Mathf.Min(Mathf.Abs(LocalOffset) * .4f, .012f));
                releaseTravel = velocity * LocalOffset > 0 ? Mathf.Sign(velocity) * coast : 0;
                releaseTravel = Mathf.Clamp(releaseTravel, wardrobe.LowerHem(Bind.w) - band, wardrobe.HighHem - band);
                releaseTime = 0;
                clearingToe=sliding && AroundFoot && rawTop<.009f;
                if(clearingToe) releaseTravel=YaeStockings.Toe-releasedBand;
                settling = clearingToe || Mathf.Abs(LocalOffset) > .0001f || Tension > .001f;
            }
        }
        SetHeld(false);
        sliding = false;
        if (!settling) LocalOffset = Tension = heldStretch = 0;
    }
}

using UnityEngine;

// One press owns the item through the slide, the free grip and fitting.
// A stocking hands that press back to the cuff as soon as it catches the toe.
internal sealed class YaePickup
{
    readonly StockingInteraction outfit;
    readonly YaeSandals sandals;
    readonly Camera camera;
    readonly TideStockings tide;
    readonly Transform floor;
    readonly int index;
    readonly bool ring,stocking,wornRing,wornShoe;
    Vector3 contact;
    Vector2 pointer;
    float depth;
    YaeThrow hand;
    YaeFloorPhysics.Prop rigid;
    YaeLooseCloth cloth;
    bool dragging,sliding,canFit,fitting;
    internal bool TappedWornShoe => wornShoe && !dragging;
    internal bool CaughtToe => fitting && stocking && dragging;

    internal YaePickup(StockingInteraction outfit,Camera camera,StockingSurface.Hit hit)
    {
        this.outfit=outfit;
        this.camera=camera;
        sandals=outfit.Footwear.Sandals;
        tide=outfit.wardrobe.Tide;
        floor=tide!=null ? tide.Floor : sandals.Floor;
        ring=hit.anklet;
        wornRing=ring && !sandals.Anklet.Detached;
        stocking=hit.foldedSide!=0;
        index=ring ? sandals.Anklet.Index : hit.foldedSide<0 || hit.sandalSide<0 ? 0 : 1;
        wornShoe=hit.sandalSide!=0 && !sandals.Detached(index);
        contact=floor.InverseTransformPoint(hit.world);
        depth=camera.WorldToScreenPoint(hit.world).z;
        hand.Begin(camera,floor,hit.world);
        if(tide!=null) tide.Folded.Highlight(0);
        else sandals.Highlight(default);
    }

    internal YaePickup(StockingInteraction outfit,Camera camera,int index,YaeLooseCloth cloth,YaeThrow history,Vector2 pixel)
    {
        this.outfit=outfit;
        this.camera=camera;
        this.index=index;
        this.cloth=cloth;
        sandals=outfit.Footwear.Sandals;
        tide=outfit.wardrobe.Tide;
        floor=tide!=null ? tide.Floor : sandals.Floor;
        stocking=dragging=true;
        hand=history;
        pointer=pixel;
        Follow(cloth.Pin);
    }

    bool Near(Vector2 pixel,float radius) => tide!=null ? tide.NearToe(index,pixel,radius)
        : sandals.NearFoot(index,camera,pixel,radius,ring,stocking);

    bool InReach(Vector2 pixel) => tide!=null ? tide.CanCatch(index,pixel)
        : sandals.InReach(index,camera,pixel,ring,stocking);

    internal void Move(Vector2 pixel,Vector2 travel,float threshold,bool ui,float dt)
    {
        if(fitting) return;
        hand.Sample(travel);
        // A floor pickup can sweep straight across the ankle in a throw.
        // Let a fast pass continue until the pointer slows near its target.
        bool passing=(stocking || ring) && Vector2.Distance(pointer,pixel)>camera.pixelHeight*dt*.72f;
        pointer=pixel;
        if(!dragging)
        {
            if(travel.sqrMagnitude<=threshold*threshold) return;
            dragging=true;
            if(wornRing)
            {
                sliding=true;
                sandals.Anklet.Begin(this,contact);
            }
            else if(wornShoe)
            {
                sliding=true;
                sandals.Begin(index,camera,floor.TransformPoint(contact),this);
            }
            else if(stocking)
            {
                cloth=outfit.Folded.Grab(index);
                cloth.Grab(contact);
            }
            else
            {
                rigid=ring ? sandals.Anklet.Prop : sandals.ShoeProp(index);
                rigid.Grab(contact);
            }
            if(!sliding) canFit=!Near(pixel-travel,1);
        }
        if(sliding && wornShoe)
        {
            sandals.Drag(travel);
            return;
        }
        if(!ui)
        {
            // A grip may start beside its own foot. Let it leave before
            // enabling attraction, so lifting it never immediately re-dresses it.
            if(!canFit) canFit=!Near(pixel,1.18f);
            else if(!passing && InReach(pixel))
            {
                Fit();
                return;
            }
        }
        if(!sliding) Aim();
    }

    internal void Carry(YaeFloorPhysics.Prop prop,Vector3 point)
    {
        sliding=false;
        rigid=prop;
        rigid.Grab(point);
        Follow(point);
    }

    void Follow(Vector3 point)
    {
        contact=point;
        depth=camera.WorldToScreenPoint(floor.TransformPoint(point)).z;
        canFit|=!Near(pointer,1);
        Aim();
    }

    void Aim()
    {
        var point=camera.ScreenToWorldPoint(new Vector3(pointer.x,pointer.y,depth));
        var target=floor.InverseTransformPoint(point);
        float lift=Mathf.Clamp01((target-contact).magnitude/.085f);
        var towards=floor.InverseTransformDirection(-camera.transform.forward);
        towards.y=0;
        // Carry in front of the legs, along the pointer ray. In a close
        // view the same floor depth as the initial hit may be behind them.
        float safe=tide!=null ? tide.CarryDepth(depth,.108f) : sandals.CarryDepth(camera);
        if(depth>safe)
        {
            var z=Mathf.Lerp(depth,safe,lift);
            target=floor.InverseTransformPoint(camera.ScreenToWorldPoint(new Vector3(pointer.x,pointer.y,z)));
        }
        float clearance=stocking ? .046f : ring ? .022f : .045f;
        target+=towards.normalized*Mathf.Clamp(clearance-target.y,0,.42f)*.64f;
        target=Vector3.ClampMagnitude(target,3);
        target.y=Mathf.Clamp(target.y,clearance,2.55f);
        rigid?.Move(target);
        cloth?.Move(target);
    }

    internal void Release(Vector2 pixel,bool ui)
    {
        if(fitting || TappedWornShoe) return;
        if(sliding)
        {
            if(wornRing && !ui && canFit && sandals.InReach(index,camera,pixel,true,false))
                sandals.Anklet.Cancel();
            else if(wornRing) sandals.Anklet.Remove(hand.Impulse(.36f));
            else sandals.End(false,hand.Impulse(.44f));
            sliding=false;
            return;
        }
        if(wornRing && !dragging)
        {
            if(!ui) sandals.Anklet.Remove(hand.Impulse(.36f));
            return;
        }
        if(!ui && (!dragging || (canFit && InReach(pixel))
            || (!stocking && outfit.Footwear.IsReturnTarget(index,outfit.PickLeg(pixel)))))
        {
            Fit();
            return;
        }
        var speed=hand.Speed;
        var v=floor.InverseTransformDirection(camera.transform.right*speed.x+camera.transform.up*speed.y);
        v+=floor.InverseTransformDirection(camera.transform.forward)*Mathf.Min(0,speed.y)*.55f;
        Drop(Vector3.ClampMagnitude(v*.87f,2.3f));
    }

    void Fit()
    {
        fitting=true;
        rigid=null;
        cloth=null;
        if(ring)
        {
            if(sliding)
            {
                // The pointer returned before the clasp finished opening.
                sandals.Anklet.Cancel();
                sliding=false;
                return;
            }
            sandals.Anklet.Wear();
            sandals.Cloth.WakeAll();
        }
        else if(stocking)
        {
            if(dragging) outfit.CatchToe(index,pointer);
            outfit.Folded.Wear(index,dragging);
            sandals?.Highlight(default);
        }
        else sandals.Wear(index);
    }

    internal void Drop(Vector3 velocity)
    {
        if(sliding)
        {
            if(wornRing) sandals.Anklet.Cancel();
            else sandals.End(true,Vector3.zero);
            sliding=false;
        }
        rigid?.LetGo(velocity);
        cloth?.LetGo(velocity);
        rigid=null;
        cloth=null;
    }
}

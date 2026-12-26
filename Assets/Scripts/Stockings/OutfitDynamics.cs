using System.Collections.Generic;
using UnityEngine;

// Additive spring chains on an authored skinned mesh. The contact is evaluated
// on the actual three vertices. No proxy colliders or per-frame mesh baking.
internal sealed class OutfitDynamics
{
    enum Group { None, Mane, Lock, Fringe, Earring, Train, Hem, Sleeve, Cuff, Bow, Tassel, Pendant, Trim }
    readonly struct Profile
    {
        public readonly Group group;
        public readonly float frequency, damping, cone, travel, slide, breeze;
        public Profile(Group group, float frequency, float damping, float degrees, float travel, float slide, float breeze)
        {
            this.group = group;
            this.frequency = frequency;
            this.damping = damping;
            cone = degrees * Mathf.Deg2Rad;
            this.travel = travel;
            this.slide = slide;
            this.breeze = breeze;
        }
    }

    // Limits in metres on the normalized rig. Keep arm, head, face and torso
    // joints out of the picker even when a garment shares their skin weights.
    static Profile ProfileFor(string name)
    {
        switch (name.Split(' ')[0])
        {
            case "+HairB": return new Profile(Group.Mane, 12, .51f, 32, .40f, .004f, .039f);
            case "+HairF":
            case "+HairS": return new Profile(Group.Lock, 17, .52f, 27, .076f, .004f, .011f);
            case "+Fringe": return new Profile(Group.Fringe, 21, .60f, 14, .032f, .002f, .0035f);
            case "+EardropS": return new Profile(Group.Earring, 21, .32f, 52, .055f, 0, .004f);
            case "+HemB":
            case "+SkirtS": return new Profile(Group.Train, 13, .57f, 58, .36f, .006f, .032f);
            case "+SkirtB": return new Profile(Group.Bow, 16, .56f, 23, .105f, .003f, .009f);
            case "+HemF": return new Profile(Group.Hem, 15, .58f, 87, .103f, .009f, .008f);
            case "+SleeveB": return new Profile(Group.Sleeve, 15, .57f, 31, .19f, .006f, .017f);
            case "+ForearmArmTwist": return new Profile(Group.Cuff, 22, .68f, 9, .035f, .017f, .002f);
            case "+UpperArmTwist":
                if (name.EndsWith("A02")) return new Profile(Group.Cuff, 25, .70f, 6, .021f, .010f, .001f);
                break;
            case "+BowknotB": case "+BowknotF":
            case "+BowknotS": return new Profile(Group.Bow, 17, .51f, 33, .144f, .005f, .013f);
            case "+LetF": case "+LetB": return new Profile(Group.Tassel, 20, .39f, 46, .055f, .001f, .007f);
            case "+PendantF": return new Profile(Group.Pendant, 21, .48f, 24, .032f, .002f, .001f);
            case "+ArmLetsS": case "+LegBagS": case "+WaistBagB":
                return new Profile(Group.Trim, 27, .72f, 8, .018f, .006f, .0005f);
        }
        return default;
    }

    // The Tide rig faces -Z. Keep the authored front drape correction and
    // constrain its secondary motion to short, mostly lateral excursions.
    static Profile TideProfile(string name, bool fleur)
    {
        if (name.StartsWith(fleur ? "Bone_Skirt" : "Bone_Skirt00"))
            return new Profile(Group.Bow, 21, .78f, 6, .025f, .001f, .002f);
        if (name.Length < 14 || !int.TryParse(name.Substring(9, 3), out int id)) return default;
        if (name.StartsWith("Bone_Hair"))
        {
            if (id >= (fleur ? 61 : 23)) return new Profile(Group.Mane, 14, .62f, 23, .19f, .001f, .024f);
            if (id >= 11) return new Profile(Group.Lock, 19, .68f, 12, .042f, .001f, .006f);
            return new Profile(Group.Fringe, 23, .74f, 6, .012f, 0, .002f);
        }
        if (!name.StartsWith("Bone_Piao")) return default;
        if (fleur)
        {
            if (id >= 91) return new Profile(Group.Pendant, 19, .62f, 14, .032f, 0, .004f);
            if (id >= 51) return new Profile(Group.Train, 17, .71f, 14, .078f, .002f, .01f);
            if (id >= 31 && id <= 37) return new Profile(Group.Bow, 21, .78f, 6, .022f, .001f, .002f);
            return default;
        }
        if (id >= 1 && id <= 3) return new Profile(Group.Earring, 23, .70f, 8, .014f, 0, .002f);
        if (id == 31) return new Profile(Group.Sleeve, 22, .79f, 6, .028f, 0, .003f);
        if (id == 41 || id == 42) return new Profile(Group.Train, 23, .80f, 5, .018f, 0, .002f);
        if (id == 51 || id == 52) return new Profile(Group.Pendant, 17, .62f, 14, .032f, 0, .005f);
        if (id >= 32 && id <= 37) return new Profile(Group.Sleeve, 13, .61f, 26, .21f, .002f, .03f);
        if (id >= 43 && id <= 48) return new Profile(Group.Train, 16, .69f, 16, .095f, .002f, .015f);
        if (id >= 23 && id <= 26) return new Profile(Group.Bow, 20, .74f, 7, .034f, .001f, .003f);
        if (id == 27 || id == 28) return new Profile(Group.Pendant, 19, .52f, 22, .042f, 0, .004f);
        if (id >= 11 && id <= 15) return new Profile(Group.Earring, 20, .51f, 18, .023f, 0, .003f);
        return default;
    }

    sealed class Joint
    {
        public Transform bone;
        public Profile profile;
        public Joint chain, panel;
        public Vector2 fold, foldSpeed;
        public int depth;
        public int side;
        public Vector3 tip, rest, pivot, previous, offset, velocity;
        public float mass, phase, pick, follow;
        public bool initialized;
    }

    struct Capsule
    {
        public Transform a, b;
        public Vector3 start, end, shift;
        public float radius;
        public void Sample(float scale)
        {
            var center = a.TransformDirection(shift) * scale;
            start = a.position + center;
            end = b.position + center;
        }
    }

    readonly Transform root;
    readonly StarRailWardrobeActor raiden;
    readonly Transform chestLeft, chestRight;
    readonly SkinnedMeshRenderer longHair;
    readonly bool tide;
    readonly Dictionary<StockingSurface.Part, Joint[]> palettes = new Dictionary<StockingSurface.Part, Joint[]>();
    readonly List<Joint> joints = new List<Joint>();
    readonly Capsule[] capsules;
    StockingSurface.Hit grip;
    Joint selected;
    Vector3 travel;
    float time, windGain;

    public OutfitDynamics(Transform root, Dictionary<string, Transform> rig, StockingSurface surface, StockingSurface.Part tidePart = null)
    {
        this.root = root;
        if (root.TryGetComponent<StarRailWardrobeActor>(out var actor) && actor.characterId == "Raiden")
        {
            raiden = actor;
            chestLeft = rig["+Breast L A01"];
            chestRight = rig["+Breast R A01"];
        }
        tide = tidePart != null;
        bool fleur = tide && root.name == "Fleurdelys";
        longHair = actor ? actor.longHair : null;
        var parts = tidePart != null ? new[] { tidePart } :
            surface.outfitParts ?? (longHair ? new[] {surface.body, surface.hair} : new[] {surface.body});
        var map = new Dictionary<Transform, Joint>();
        foreach (var part in parts)
        {
            // Bone indices belong to a renderer. Share the solver joint only when
            // two slots reference the same transform.
            var bones = part.renderer.bones;
            var palette = new Joint[bones.Length];
            palettes.Add(part, palette);
            for (int i = 0; i < bones.Length; i++)
            {
                var bone = bones[i];
                if (!bone) continue;
                if (map.TryGetValue(bone, out var existing)) { palette[i] = existing; continue; }
                var profile = tidePart != null ? TideProfile(bone.name, fleur) : ProfileFor(bone.name);
                if (profile.group == Group.None) continue;
                // On Raiden the +SleeveB chains are the two crossed back panels.
                // Exclude them from the solver and hit voting, including wind.
                if (raiden && profile.group == Group.Sleeve) continue;
                var joint = new Joint { bone = bone, profile = profile,
                    side = tidePart != null ? (bone.name.EndsWith("_L") ? 1 : bone.name.EndsWith("_R") ? -1 : 0) :
                           bone.name.Contains(" L ") ? -1 : bone.name.Contains(" R ") ? 1 : 0 };
                palette[i] = joint;
                map.Add(bone, joint);
            }
            // A terminal bone often has no tip transform. Use its weighted centre
            // in bone space so a pendant swings from its attachment, not its middle.
            for (int i = 0; i < part.weights.Length; i++)
            {
                var w = part.weights[i];
                Add(w.boneIndex0, w.weight0);
                Add(w.boneIndex1, w.weight1);
                Add(w.boneIndex2, w.weight2);
                Add(w.boneIndex3, w.weight3);
                void Add(int id, float amount)
                {
                    if (amount <= 0 || palette[id] == null) return;
                    var node = palette[id];
                    node.mass += amount;
                    node.tip += part.poses[id].MultiplyPoint3x4(part.BindPosition(i)) * amount;
                }
            }
        }
        // Hierarchy order matters. Sample all undisturbed tips first, then
        // let each child's socket inherit the parent's solved rotation.
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (!map.TryGetValue(t, out var j) || j.mass <= .001f) continue;
            j.tip /= j.mass;
            j.chain = j;
            if (map.TryGetValue(t.parent, out var parent) && parent.mass > .001f && parent.profile.group == j.profile.group)
            {
                j.chain = parent.chain;
                j.depth = parent.depth + 1;
                parent.tip = t.localPosition;
            }
            if (j.profile.group == Group.Hem || j.profile.group == Group.Train)
                j.panel = j.chain;
            else if (j.profile.group == Group.Tassel && parent != null)
                j.panel = parent.panel;
            j.phase = (float)j.profile.group * 1.81f + j.side * .44f + joints.Count * .09f;
            if (raiden)
            {
                // Keep the braid anchored at the nape and let its six links
                // return progressively later, all the way to the tassel.
                if (j.profile.group == Group.Mane)
                    j.profile = new Profile(Group.Mane, Mathf.Lerp(14f,7.6f,j.depth/5f), .44f, 36, .46f, .002f, .078f);
                else if (j.profile.group == Group.Lock)
                    j.profile = new Profile(Group.Lock, Mathf.Lerp(15f,11f,j.depth/2f), .46f, 31, .092f, .003f, .018f);
                else if (j.profile.group == Group.Fringe)
                    j.profile = new Profile(Group.Fringe, 16, .54f, 8, .018f, .001f, .005f);
                else if (j.profile.group == Group.Cuff)
                    j.profile = new Profile(Group.Cuff, 27, .78f, 5, .020f, .006f, .0008f);
            }
            if (longHair && j.profile.group == Group.Mane)
                j.profile = new Profile(Group.Mane, Mathf.Lerp(15,9,j.depth/3f), .56f, 28, .27f, .001f, .061f);
            joints.Add(j);
        }
        capsules = BuildCapsules(rig, tidePart != null);
    }

    Capsule[] BuildCapsules(Dictionary<string,Transform> rig, bool tide)
    {
        var barriers = new List<Capsule>();
        void Guard(string a, string b, float radius, float up = 0)
        {
            string Key(string joint) => tide ? "Bip001" + joint.Replace(" ", "") : "Bip001 " + joint;
            if (!rig.TryGetValue(Key(a), out var start) || !rig.TryGetValue(Key(b), out var end))
            {
                if (tide) throw new System.InvalidOperationException("Missing Tide capsule: " + a + "/" + b);
                return;
            }
            barriers.Add(new Capsule { a = start, b = end, radius = radius,
                shift = start.InverseTransformDirection(root.up * up) });
        }
        Guard("Head", "Head", .108f, .084f);
        Guard("Neck", "Head", .064f);
        Guard("Spine1", "Neck", .121f);
        Guard("Pelvis", "Spine1", .133f);
        foreach (var prefix in new[] {"L ", "R "})
        {
            Guard(prefix+"Thigh", prefix+"Calf", .079f);
            Guard(prefix+"Calf", prefix+"Foot", .053f);
            Guard(prefix+"UpperArm", prefix+"Forearm", .044f);
            Guard(prefix+"Forearm", prefix+"Hand", .035f);
        }
        return barriers.ToArray();
    }

    Joint Resolve(StockingSurface.Hit hit)
    {
        var part = hit.part;
        if (!hit.hit || part == null || hit.cloth || hit.hem || !palettes.TryGetValue(part, out var palette) || !part.renderer.enabled) return null;
        foreach (var j in joints) j.pick = 0;
        float total = 0;
        for (int corner = 0; corner < 3; corner++)
        {
            var w = part.weights[part.triangles[hit.triangle + corner]];
            float b = hit.bary[corner];
            Vote(w.boneIndex0, w.weight0 * b);
            Vote(w.boneIndex1, w.weight1 * b);
            Vote(w.boneIndex2, w.weight2 * b);
            Vote(w.boneIndex3, w.weight3 * b);
        }
        void Vote(int id, float value)
        {
            if (value <= 0 || palette[id] == null) return;
            palette[id].pick += value;
            total += value;
        }
        if (total < .16f) return null;
        Joint best = null;
        foreach (var j in joints)
            if (j.pick > 0 && (best == null || j.pick > best.pick)) best = j;
        return best;
    }

    public bool CanGrab(StockingSurface.Hit hit) => Resolve(hit) != null;

    public bool Begin(StockingSurface.Hit hit)
    {
        selected = Resolve(hit);
        if (selected == null) return false;
        grip = hit;
        travel = Vector3.zero;
        var group = selected.profile.group;
        foreach (var j in joints)
        {
            float gain = 0;
            foreach (var other in joints)
                if (other.pick > 0 && j.chain == other.chain)
                    gain = Mathf.Max(gain, Mathf.Sqrt(other.pick / selected.pick));
            // Adjacent rails of a continuous panel share tension. Loose ends,
            // metal pieces and the opposite sleeve remain independent.
            if (j.profile.group == group)
            {
                if (group == Group.Fringe)
                {
                    bool opposite = j.side * selected.side < 0;
                    gain = Mathf.Max(gain, raiden ? (opposite ? .28f : .64f) : (opposite ? .08f : .3f));
                }
                if (group == Group.Sleeve && j.side == selected.side) gain = Mathf.Max(gain, .55f);
            }
            if (group == Group.Cuff && j.profile.group == Group.Sleeve && j.side == selected.side)
                gain = Mathf.Max(gain, .60f);
            var socket = j.chain.bone.position;
            float fraction = Vector3.Distance(socket, j.bone.TransformPoint(j.tip)) /
                Mathf.Max(.018f, Vector3.Distance(socket, hit.world));
            j.follow = gain * Mathf.Clamp(fraction, .08f, 1.28f);
            if (raiden && (group == Group.Mane || group == Group.Lock))
                j.follow *= Mathf.Lerp(.48f, 1f, fraction);
            if (selected.panel != null && j.panel != null && j.profile.group == selected.panel.profile.group)
            {
                // Pull both rails at the centre seam, but let the opposite
                // corner lag an off-centre grab. A hanging ornament loads its rail too.
                float adjacent = j.profile.group == Group.Hem ? .67f : j.side == selected.side ? .64f : .14f;
                j.follow = j.chain == selected.panel ? 1 : Mathf.Lerp(adjacent, 1, Mathf.Clamp01(gain));
            }
        }
        return true;
    }

    public void Drag(Vector3 delta) => travel = delta;
    public void Release() => selected = null;

    public void Reset()
    {
        Release();
        foreach (var j in joints)
        {
            j.initialized = false;
            j.velocity = j.offset = Vector3.zero;
            j.foldSpeed = j.fold = Vector2.zero;
        }
    }

    // Stay outside a body capsule unless the original model is already inside
    // it. In that case allow the authored fit but no additional inward travel.
    Vector3 Separate(Vector3 point, Vector3 rest, float scale)
    {
        foreach (var capsule in capsules)
        {
            var ab = capsule.end - capsule.start;
            float inv = 1f / Mathf.Max(1e-8f, ab.sqrMagnitude);
            var d = point - capsule.start;
            d -= ab * Mathf.Clamp01(Vector3.Dot(d,ab) * inv);
            float radius = capsule.radius * scale;
            if (d.sqrMagnitude >= radius * radius) continue;
            var initial = rest - capsule.start;
            initial -= ab * Mathf.Clamp01(Vector3.Dot(initial,ab) * inv);
            var n = initial.normalized;
            float floor = Mathf.Min(radius, initial.magnitude);
            // Using the rest-side normal also prevents snapping through a limb
            // when a pointer crosses the capsule axis in a single frame.
            point += n * Mathf.Max(0, floor - Vector3.Dot(d,n));
        }
        return point;
    }

    // The long front lock must stay on the front side even if a turn crosses
    // the chest in one frame. Sample the animated joints after BodiceMotion.
    Vector3 ClearChest(Vector3 tip, float scale)
    {
        var front = root.forward;
        var down = root.up * (.020f * scale);
        float radius = .107f * scale;
        float Clearance(Transform bone)
        {
            var delta = tip - (bone.position - down);
            float z = Vector3.Dot(delta, front);
            float square = radius * radius - (delta - z*front).sqrMagnitude;
            return square > 0 ? Mathf.Max(0, Mathf.Sqrt(square) - z) : 0;
        }
        return tip + front * Mathf.Max(Clearance(chestLeft), Clearance(chestRight));
    }

    // Bend around the waistband instead of translating a tip straight into
    // its socket. Fold angles are absolute relative to the sampled rest pose:
    // adding the full hand displacement at each child would stretch the panel.
    Vector3 Fold(Joint j, Vector3 arm, Vector3 pull, Vector3 reference, float scale, int steps, float h)
    {
        bool front = j.profile.group == Group.Hem;
        var up = root.up;
        var outward = front ? root.forward : Vector3.ProjectOnPlane(j.chain.pivot - root.position, up).normalized;
        var tangent = Vector3.Cross(up, outward);
        Vector2 target = Vector2.zero;
        bool held = selected != null && j.follow > 0;
        if (held)
        {
            float drop = Mathf.Max(.12f * scale, Vector3.Dot(j.chain.pivot - reference, up));
            float rise = Mathf.Max(0, Vector3.Dot(pull, up));
            float forward = Vector3.Dot(pull, outward);
            float bend = Mathf.Atan((1.65f * rise + forward) / drop) * 1.55f;
            float side = Mathf.Atan(Vector3.Dot(pull, tangent) / (1.12f * drop));
            float share = front ? (j.depth == 0 ? .71f : 1.31f) : .48f + .25f * j.depth;
            target = new Vector2(Mathf.Max(-.075f, bend) * share, side) * j.follow;
        }
        float omega = held ? 33f : j.profile.frequency;
        float damping = 2 * omega * (held ? .81f : j.profile.damping);
        for (int i = 0; i < steps; i++)
        {
            j.foldSpeed += ((target - j.fold) * (omega * omega) - j.foldSpeed * damping) * h;
            j.fold += j.foldSpeed * h;
        }
        // Gravity returns the fold to its hanging pose. Limit the inward
        // overshoot, not the outward travel, before capsule projection.
        return Quaternion.AngleAxis(-Mathf.Max(-.08f,j.fold.x) * Mathf.Rad2Deg, tangent) *
               Quaternion.AngleAxis(j.fold.y * Mathf.Rad2Deg, outward) * arm;
    }

    public void Tick(CharacterDrag owner, float dt, float wind)
    {
        float scale = Mathf.Max(.01f, Mathf.Abs(root.lossyScale.y));
        dt = Mathf.Min(.05f, dt);
        int steps = Mathf.Max(1, Mathf.CeilToInt(dt * 120));
        float h = dt / steps;
        windGain = Mathf.MoveTowards(windGain, wind, dt * 1.7f);
        time += dt;
        var breeze = root.right * (.66f * Mathf.Sin(time * 1.83f) + .29f * Mathf.Sin(time * 3.16f)) +
                     root.forward * (.36f * Mathf.Cos(time * 2.06f));
        for (int k = 0; k < capsules.Length; k++) capsules[k].Sample(scale);
        Vector3 pull = Vector3.zero, panelPull = Vector3.zero, reference = Vector3.zero;
        if (selected != null)
        {
            reference = grip.part.Contact(grip.triangle, grip.bary);
            pull = panelPull = travel + grip.world - reference;
            // Smooth saturation rather than a hard stop at maximum tension.
            float limit = selected.profile.travel * scale;
            pull /= Mathf.Sqrt(1 + pull.sqrMagnitude / (limit * limit));
        }
        bool hideLocks = longHair && !longHair.enabled;
        foreach (var j in joints)
        {
            if (hideLocks && j.profile.group == Group.Mane) continue;
            j.rest = j.bone.TransformPoint(j.tip);
            j.pivot = j.bone.position;
        }
        foreach (var j in joints)
        {
            var p = j.profile;
            if (hideLocks && p.group == Group.Mane) continue;
            Vector3 arm = j.rest - j.pivot;
            float length = arm.magnitude;
            if (length < .0001f) continue;
            bool driven = selected != null && j.follow > 0;
            float distance = (j.rest - j.chain.pivot).magnitude;
            float softness = Mathf.Clamp01(distance / Mathf.Max(.01f, p.travel * scale * 1.8f));
            float lag = .12f + .52f * softness;
            bool hair = raiden && (p.group == Group.Mane || p.group == Group.Lock || p.group == Group.Fringe);
            if (hair) lag = .10f + .75f * softness;
            if (raiden && p.group == Group.Cuff) lag = .04f;
            // Relative motion lets the free end lag a turn. A camera reset or
            // reactivation should never cause a full revolution of the chain.
            if (j.initialized)
                j.offset -= Vector3.ClampMagnitude(j.rest - j.previous, .085f * scale) * lag;
            j.previous = j.rest;
            j.initialized = true;
            Vector3 target = (breeze + root.right * (.29f * Mathf.Sin(time * 2.76f + j.phase)))
                * (scale * p.breeze * softness * windGain);
            if (hair && raiden.Idle)
            {
                float wave = Mathf.Sin(time * 1.6f + j.chain.phase - j.depth * .38f);
                target += root.right * (wave * scale * p.breeze * softness * .34f);
            }
            bool panel = p.group == Group.Hem || p.group == Group.Train;
            if (driven && panel)
            {
                // A fully hanging panel can still give slightly under tension.
                // Share the slide between sockets without scaling any bone.
                float down = Mathf.Max(0, -Vector3.Dot(panelPull, root.up));
                target -= root.up * (j.follow * .023f * scale * down / (down + .10f * scale));
            }
            else if (driven)
            {
                target = Vector3.ClampMagnitude(pull * j.follow, p.travel * scale);
                // An axial lift bends fabric out of the body instead of folding
                // a nearly straight joint through 180 degrees.
                float compression = Mathf.Max(0, -Vector3.Dot(target,arm) / length);
                var outward = Vector3.ProjectOnPlane(j.rest - root.position, root.up);
                target += outward.normalized * (.62f * compression);
            }
            float omega = driven ? 39 : p.frequency;
            if (driven && hair)
                omega = Mathf.Max(14f, 34f - 6f * Mathf.Max(0, j.depth - selected.depth));
            float damping = 2 * omega * (driven ? .87f : p.damping);
            for (int i = 0; i < steps; i++)
            {
                j.velocity += ((target - j.offset) * (omega * omega) - j.velocity * damping) * h;
                j.offset += j.velocity * h;
            }
            var t = j.bone;
            var pivot = t.position;
            if (hair) j.offset = Vector3.ClampMagnitude(j.offset, p.travel * scale);
            if ((raiden || longHair || tide) && p.group == Group.Mane)
            {
                // The rigid panels extend far beyond the torso capsules. Keep
                // the braid behind their sloping edge during a rapid reversal
                // while leaving lateral and outward travel unrestricted.
                var front = tide ? -root.forward : root.forward;
                float clearance = Mathf.Max(0, Vector3.Dot(root.position - j.rest, front));
                float inward = Vector3.Dot(j.offset, front) - (longHair ? .12f : .24f) * clearance;
                if (inward > 0)
                {
                    j.offset -= front * inward;
                    j.velocity -= front * Mathf.Max(0, Vector3.Dot(j.velocity, front));
                }
            }
            var baseArm = t.TransformPoint(j.tip) - pivot;
            // Narrow fabric bands may shift a few millimetres at their socket.
            // The armature and segment lengths are never scaled.
            var shift = Vector3.ClampMagnitude(j.offset * .43f, p.slide * scale);
            var goal = Vector3.Lerp(j.rest + j.offset, pivot + baseArm + j.offset, driven ? .12f : .29f);
            var start = pivot + shift;
            var direction = goal - start;
            if (panel && (driven || j.fold.sqrMagnitude > 1e-10f || j.foldSpeed.sqrMagnitude > 1e-8f))
                direction = Fold(j, arm, panelPull, reference, scale, steps, h) + j.offset - shift;
            if (direction.sqrMagnitude < 1e-10f) direction = baseArm;
            for (int pass = 0; pass < 2; pass++)
            {
                direction = Vector3.RotateTowards(baseArm, direction.normalized * length, p.cone, 0);
                var tip = start + direction;
                var safe = Separate(tip, j.rest, scale);
                if (raiden && p.group == Group.Lock && j.side < 0)
                    safe = ClearChest(safe, scale);
                if ((safe - tip).sqrMagnitude < 1e-10f) break;
                direction = safe - start;
            }
            direction = Vector3.RotateTowards(baseArm, direction.normalized * length, p.cone, 0);
            owner?.Save(t);
            if (p.slide > 0) t.position = start;
            t.rotation = Quaternion.FromToRotation(baseArm, direction) * t.rotation;
        }
    }
}

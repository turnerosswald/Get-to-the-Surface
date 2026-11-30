using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// GTS > Build Full Climb
// Builds Assets/Scenes/FullClimb.unity from code, the same way SurfaceLevelBuilder does:
// the finished background + its animated overlays, every platform/wall/hazard from
// ClimbLayoutData, NPCs with dialogue, the secret lab, ambient life, the smaller Rock Elemental
// with charge-jump + animation + magnet FX, the follow camera, and the rocket ending.
// Re-run it any time; it rebuilds the scene from scratch.
public static class ClimbLevelBuilder
{
    public const string ScenePath = "Assets/Scenes/FullClimb.unity";
    public const string Art = "Assets/GTS Climb/Art/";
    public const string PlayerPrefabPath = "Assets/GTS Climb/Rock Guy (player).prefab";
    private const string WindSpritePath = "Assets/Sprites/Surface/Wind.png";
    private const string IceMaterialPath = "Assets/GTS Climb/Ice (no friction).physicsMaterial2D";

    public const float CameraSize = 5.4f;

    private static float WX(float px) => (px - 240f) / 16f;
    private static float WY(float py) => (3600f - py) / 16f;
    private static float U(float px) => px / 16f;

    [MenuItem("GTS/Build Full Climb", priority = 1)]
    public static void BuildMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
    }

    public static void Build()
    {
        flintTop = null;
        GtsArtImport.ConfigureAll();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------------- camera + light
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = CameraSize;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.03f, 0.1f);
        camGo.transform.position = new Vector3(0f, WY(3124f) + 2f, -10f);
        camGo.AddComponent<AudioListener>();
        var climbCam = camGo.AddComponent<ClimbCamera>();
        climbCam.minX = -15f; climbCam.maxX = 15f; climbCam.minY = 0f; climbCam.maxY = 225f;

        var lightGo = new GameObject("Global Light 2D");
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.intensity = 1f;

        // ---------------- background + animated overlays
        var world = new GameObject("World").transform;
        var bg = Spr("Background/GTTS_Background_Final");
        var bgGo = MakeSR("Background (finished)", bg, new Vector2(0f, 112.5f), -100, world);

        var overlays = new GameObject("Background Animation").transform;
        overlays.SetParent(world, false);
        foreach (var o in ClimbLayoutData.Overlays)
        {
            Sprite[] frames = Frames("Anim/" + o.name);
            if (frames.Length == 0) continue;
            var go = MakeSR(o.name, frames[0], new Vector2(WX(o.x + o.w / 2f), WY(o.y + o.h / 2f)), o.sort, overlays);
            var fa = go.AddComponent<FrameAnimator>();
            fa.frames = frames;
            fa.fps = o.fps;
            fa.activeRange = 12f;
        }

        // ---------------- hazards, walls, zones
        var physics = new GameObject("Level Physics").transform;
        physics.SetParent(world, false);
        BuildLiquidFx(physics);   // lava is scenery now: no hazards, no checkpoints

        // side barriers traced from the drawn sides of each layer (the only barriers besides platforms)
        // v6: below the magma caves the side walls are lava columns - touching them melts you
        SideChainSplit("Side Barrier (left, follows the art)", ClimbLayoutData.LeftSide, physics);
        SideChainSplit("Side Barrier (right, follows the art)", ClimbLayoutData.RightSide, physics);

        // the spawn platform: the boulder pile at the bottom of the Core, traced tightly from the art
        foreach (float[] poly in ClimbLayoutData.SolidPolys)
        {
            var pg = new GameObject("Core Boulders (spawn, solid)");
            pg.transform.SetParent(physics, false);
            var pc = pg.AddComponent<PolygonCollider2D>();
            var pts = new List<Vector2>();
            for (int i = 0; i + 1 < poly.Length; i += 2) pts.Add(new Vector2(WX(poly[i]), WY(poly[i + 1])));
            pc.SetPath(0, pts);
        }

        // lava you can touch: the pools beside the boulders, the lava lake under the rafts
        foreach (float[] r in ClimbLayoutData.LavaKill)
        {
            var lh = Box(r[4] > 0f ? "Lava Lake (deadly if you fall in)" : "Lava (deadly)", r, physics, trigger: true).AddComponent<LavaHazard>();
            lh.message = "Melted in the lava";
            lh.onlyWhenFalling = r[4] > 0f;
        }

        // dripping lava from the crust, and blobs flung up out of the lake
        Sprite[] lavaDropFx = Frames("FX/LavaDrop");
        Sprite[] glowFx = Frames("CharFX/ChargeGlow");
        Sprite warnGlow = glowFx.Length > 0 ? glowFx[glowFx.Length - 1] : null;
        foreach (float[] d in ClimbLayoutData.LavaDrips) AddDripper("Lava Drip (deadly)", d, LavaDripper.Mode.Drip, lavaDropFx, warnGlow, physics);
        foreach (float[] d in ClimbLayoutData.LavaSpurts) AddDripper("Lava Spurt (deadly)", d, LavaDripper.Mode.Spurt, lavaDropFx, warnGlow, physics);

        // the Surface ground: the one real plateau (the decoy 'ending'), solid dirt either side of the sinkhole
        foreach (float[] r in ClimbLayoutData.Solids)
            Box("Surface Ground (solid)", r, physics, trigger: false);
        var sign = MakeSR("You Made It! (sign)", Spr("Platforms/SurfaceSign"),
            new Vector2(WX(ClimbLayoutData.SurfaceSign[0]), WY(ClimbLayoutData.SurfaceSign[1]) + U(18f)), 3, world);

        foreach (float[] r in ClimbLayoutData.Water)
            Box("Water", r, physics, trigger: true).AddComponent<WaterZone>();

        foreach (float[] r in ClimbLayoutData.WaterfallPush)
        {
            var go = Box("Waterfall Current (pushes down)", r, physics, trigger: true);
            go.GetComponent<BoxCollider2D>().usedByEffector = true;
            var eff = go.AddComponent<AreaEffector2D>();
            eff.forceAngle = 270f;
            eff.forceMagnitude = r[4];
            eff.useGlobalAngle = true;
        }

        Sprite windSprite = AssetDatabase.LoadAssetAtPath<Sprite>(WindSpritePath);
        foreach (float[] r in ClimbLayoutData.Wind)
        {
            bool right = Mathf.Abs(r[4]) < 1f;
            var go = Box(right ? "Wind Gust (pushes right)" : "Wind Gust (pushes left)", r, physics, trigger: true);
            go.GetComponent<BoxCollider2D>().usedByEffector = true;
            var eff = go.AddComponent<AreaEffector2D>();
            eff.forceAngle = r[4];
            eff.forceMagnitude = r[5];
            eff.useGlobalAngle = true;
            if (windSprite != null)
                go.AddComponent<WindStreaks>().Setup(windSprite, new Vector2(U(r[2] - r[0]), U(r[3] - r[1])), right ? 8f : -8f);
        }

        // ---------------- platforms
        var plats = new GameObject("Platforms").transform;
        plats.SetParent(world, false);
        var ice = IceMaterial();
        foreach (var p in ClimbLayoutData.Platforms) BuildPlatform(p, plats, ice);

        // icicles hanging under some ice ledges
        Sprite icicle = Spr("Platforms/Icicle");
        foreach (float[] r in ClimbLayoutData.Icicles)
        {
            var go = MakeSR("Falling Icicle", icicle, new Vector2(WX(r[0]), WY(r[1] + 11f) - U(9f)), 4, plats);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var c = go.AddComponent<BoxCollider2D>();
            c.isTrigger = true;
            c.size = new Vector2(U(6f), U(16f));
            go.AddComponent<FallingIcicle>();
        }

        // bouncy mushrooms on the riverbank
        Sprite m0 = Spr("Platforms/Mushroom_0"), m1 = Spr("Platforms/Mushroom_1");
        foreach (float[] r in ClimbLayoutData.Mushrooms)
        {
            var go = MakeSR("Bounce Mushroom", m0, new Vector2(WX(r[0]), WY(r[1]) + U(7f)), 6, plats);
            var c = go.AddComponent<BoxCollider2D>();
            c.size = new Vector2(U(16f), U(8f));
            c.offset = new Vector2(0f, U(2f));
            var b = go.AddComponent<BouncePad>();
            b.idle = m0;
            b.squashed = m1;
        }

        // bubble vents (lifts) in the sea
        Sprite vent = Spr("Platforms/BubbleVent");
        Sprite[] bubbles = Frames("FX/Bubble").Concat(Frames("FX/BubbleSmall")).ToArray();
        foreach (float[] r in ClimbLayoutData.BubbleVents)
        {
            var go = MakeSR("Bubble Vent", vent, new Vector2(WX(r[0]), WY(r[1]) + U(5f)), 4, plats);
            var lift = new GameObject("Bubble Lift (pushes up)");
            lift.transform.SetParent(go.transform, false);
            lift.transform.position = new Vector3(WX(r[0]), WY(r[1]) + U(r[2]) * 0.5f, 0f);
            var c = lift.AddComponent<BoxCollider2D>();
            c.isTrigger = true;
            c.usedByEffector = true;
            c.size = new Vector2(U(22f), U(r[2]));
            var eff = lift.AddComponent<AreaEffector2D>();
            eff.forceAngle = 90f;
            eff.forceMagnitude = 9f;
            eff.useGlobalAngle = true;
            lift.AddComponent<BreathRefill>();   // swimming through the bubbles refills your air
            var ap = lift.AddComponent<AmbientParticles>();
            ap.sprites = bubbles;
            ap.mode = AmbientParticles.Mode.Rise;
            ap.area = new Rect(WX(r[0] - 10f), WY(r[1]), U(20f), U(r[2]));
            ap.ratePerSecond = 10f;
            ap.speedRange = new Vector2(1.2f, 2.2f);
            ap.lifeRange = new Vector2(U(r[2]) / 2.2f, U(r[2]) / 1.4f);
            ap.wobble = 0.25f;
            ap.sortingOrder = 30;
        }

        Sprite[] fire = Frames("FX/Flame");

        // ---------------- torches in the ruins (painted brackets, animated flames)
        foreach (float[] t in new[] { new[] { 98f, 2330f }, new[] { 312f, 2330f }, new[] { 62f, 2092f }, new[] { 428f, 2104f } })
        {
            var tg = MakeSR("Torch Flame", fire.Length > 0 ? fire[0] : null, new Vector2(WX(t[0] + 0.5f), WY(t[1] - 9f)), -70, world);
            tg.transform.localScale = Vector3.one * 0.75f;
            var tfa = tg.AddComponent<FrameAnimator>();
            tfa.frames = fire;
            tfa.fps = 10f;
        }

        // ---------------- secret lab
        var labFrames = Frames("Background/Lab");
        float[] lo = ClimbLayoutData.LabOverlay;
        var lab = MakeSR("Secret Lab (hidden until you're inside)", labFrames.Length > 0 ? labFrames[0] : null,
            new Vector2(WX(lo[0] + lo[2] / 2f), WY(lo[1] + lo[3] / 2f)), 2, world);
        var labSr = lab.GetComponent<SpriteRenderer>();
        labSr.color = new Color(1f, 1f, 1f, 0f);
        var lfa = lab.AddComponent<FrameAnimator>();
        lfa.frames = labFrames;
        lfa.fps = 3f;
        float[] room = ClimbLayoutData.LabRoom;
        var labTrigger = Box("Lab Room", room, lab.transform, trigger: true);
        var secret = labTrigger.AddComponent<SecretRoom>();

        // ---------------- NPCs
        var npcs = new GameObject("NPCs").transform;
        npcs.SetParent(world, false);
        Sprite bubble = Spr("UI/Bubble");
        Sprite tail = Spr("UI/BubbleTail");
        bubbleSpriteForPlayer = bubble;
        tailSpriteForPlayer = tail;
        Texture2D font = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "UI/PixelFont.png");
        Sprite[] talkIcon = Frames("NPC/TalkIcon");
        SpriteRenderer marrowSr = null;
        foreach (var n in ClimbLayoutData.Npcs)
        {
            string folder = NpcFolder(n.id);
            Sprite[] frames = Frames("NPC/" + folder);
            if (frames.Length == 0) continue;
            float hUnits = frames[0].rect.height / frames[0].pixelsPerUnit;
            Vector2 pos = new Vector2(WX(n.x), WY(n.y));
            var go = MakeSR("NPC " + folder + " (" + n.id + ")", frames[0], pos, 9, npcs);
            var fa = go.AddComponent<FrameAnimator>();
            fa.frames = frames;
            // every NPC is an elemental on the rock guy's model, so they share his 10-frame idle
            fa.fps = 8f;
            fa.pingPong = false;
            if (folder == "Pebble" || folder == "Pip")
            {
                go.transform.localScale = Vector3.one * 0.75f;
                hUnits *= 0.75f;
            }
            var actor = go.AddComponent<NpcActor>();
            actor.npcId = n.id;
            if (n.id == "flint3") flintTop = actor;
            actor.bubbleSprite = bubble;
            actor.tailSprite = tail;
            actor.fontAtlas = font;
            actor.talkIcon = talkIcon;
            actor.bubbleOffset = new Vector2(0f, hUnits + 0.15f);
            actor.talkRadius = n.id == "archivist" ? 2.3f : 1.9f;
            actor.annoying = IsAnnoying(n.id);
            if (actor.annoying) actor.talkRadius = 2.6f;   // they spot you from further away
            actor.facePlayer = true;
            if (n.id == "marrow")
            {
                marrowSr = go.GetComponent<SpriteRenderer>();
                marrowSr.color = new Color(1f, 1f, 1f, 0f);
                marrowSr.sortingOrder = 3;
            }
        }
        var reveal = new List<SpriteRenderer> { labSr };
        if (marrowSr != null) reveal.Add(marrowSr);

        // ---------------- v6: things to use with Enter (ruins lever + bridge, rune tablet, lab terminal, gravity button)
        var inter = new GameObject("Interactables (Enter)").transform;
        inter.SetParent(world, false);
        foreach (var it in ClimbLayoutData.Interactables) BuildInteractable(it, inter, reveal);
        secret.reveal = reveal.ToArray();

        // ---------------- story: the family at the launch pad (memories now come back as thoughts - v8)
        var story = new GameObject("Story").transform;
        story.SetParent(world, false);
        var familyTransforms = new List<Transform>();
        foreach (var b in ClimbLayoutData.Family)
        {
            Sprite bs = Spr("Story/" + b.sprite + "_Dead");
            float bh = bs != null ? bs.rect.height / bs.pixelsPerUnit : 1f;
            var go = MakeSR(b.title + " (frozen)", bs, new Vector2(WX(b.x), WY(b.y) + bh / 2f), 7, story);
            var bodyLore = go.AddComponent<LoreObject>();
            bodyLore.title = b.title;
            bodyLore.pages = b.pages;
            bodyLore.label = "Look at " + b.title;
            bodyLore.radius = 1.2f;
            familyTransforms.Add(go.transform);
        }

        // ---------------- ambient life
        var life = new GameObject("Ambient Life").transform;
        life.SetParent(world, false);
        foreach (var a in ClimbLayoutData.Ambients) BuildAmbient(a, life);

        foreach (var k in ClimbLayoutData.Kelp)
        {
            Sprite[] frames = Frames("FX/" + k.sprite);
            if (frames.Length == 0) continue;
            float h = frames[0].rect.height / 16f;
            var go = MakeSR("Kelp", frames[0], new Vector2(WX(k.x), WY(k.y) + h / 2f), k.sort, life);
            var fa = go.AddComponent<FrameAnimator>();
            fa.frames = frames;
            fa.fps = k.fps;
        }
        foreach (var f in ClimbLayoutData.Fish)
        {
            Sprite[] frames = Frames("FX/" + f.sprite);
            if (frames.Length == 0) continue;
            var go = MakeSR("Fish", frames[0], new Vector2(WX((f.x0 + f.x1) / 2f), WY(f.y)), -60, life);
            var fa = go.AddComponent<FrameAnimator>();
            fa.frames = frames;
            fa.fps = 4f;
            var d = go.AddComponent<DriftingDecor>();
            d.minX = WX(f.x0); d.maxX = WX(f.x1); d.speed = f.speed; d.bobAmount = 0.12f;
        }
        Sprite[] birdFrames = Frames("FX/Bird");
        foreach (float[] b in ClimbLayoutData.Birds)
        {
            if (birdFrames.Length == 0) break;
            var go = MakeSR("Bird", birdFrames[0], new Vector2(Random.Range(-10f, 10f), WY(b[0])), -60, life);
            var fa = go.AddComponent<FrameAnimator>();
            fa.frames = birdFrames;
            fa.fps = 5f;
            var d = go.AddComponent<DriftingDecor>();
            d.minX = -16f; d.maxX = 16f; d.speed = b[1]; d.bobAmount = 0.25f; d.bobSpeed = 2f;
        }
        foreach (var c in ClimbLayoutData.Clouds)
        {
            Sprite s = Spr("FX/" + c.sprite + "/" + c.sprite + "_00");
            if (s == null) continue;
            var go = MakeSR("Drifting Cloud", s, new Vector2(Random.Range(-14f, 14f), WY(c.y)), -95, life);
            var d = go.AddComponent<DriftingDecor>();
            d.mode = DriftingDecor.Mode.Wrap;
            d.minX = WX(c.x0); d.maxX = WX(c.x1); d.speed = c.speed; d.bobAmount = 0.05f; d.bobSpeed = 0.4f;
        }

        // ---------------- player (the team's Rock Elemental, half size)
        GameObject player = BuildPlayer(climbCam, out Movement movement, out RockBody rock);

        // ---------------- rocket at the top
        var rocketGo = MakeSR("Dr. Marrow's Rocket", Spr("Platforms/Rocket"),
            new Vector2(WX(ClimbLayoutData.Rocket[0]), WY(ClimbLayoutData.Rocket[1]) + U(24f)), 6, world);
        var rc = rocketGo.AddComponent<BoxCollider2D>();
        rc.isTrigger = true;
        rc.size = new Vector2(U(30f), U(48f));
        var ending = rocketGo.AddComponent<EndingRocket>();
        ending.climbCamera = climbCam;
        Sprite[] flame = new[] { Spr("Platforms/RocketFlame_0"), Spr("Platforms/RocketFlame_1"), Spr("Platforms/RocketFlame_2") };
        var fl = MakeSR("Flame", flame[0], Vector2.zero, 5, rocketGo.transform);
        fl.transform.localPosition = new Vector3(0f, -U(24f) - U(7f), 0f);
        var flfa = fl.AddComponent<FrameAnimator>();
        flfa.frames = flame;
        flfa.fps = 14f;
        ending.flame = fl.GetComponent<SpriteRenderer>();

        // ---------------- v8 ending: land on the pad -> walk past the family -> Flint -> board -> launch
        ending.waitForCutscene = true;
        var padZone = new GameObject("Ending Cutscene (lands on the pad)");
        padZone.transform.SetParent(world, false);
        padZone.transform.position = new Vector3(WX(ClimbLayoutData.Rocket[0]), WY(84f) + 0.5f, 0f);
        var pz = padZone.AddComponent<BoxCollider2D>();
        pz.isTrigger = true;
        pz.size = new Vector2(U(136f), 1f);
        var cut = padZone.AddComponent<EndingCutscene>();
        cut.rocket = ending;
        cut.family = familyTransforms.ToArray();
        cut.flint = flintTop;
        cut.familyThoughts = new[]
        {
            "Mom. You smiled at me when the hatch opened. Was that the only time you meant it?",
            "Shale. You carried me all the way up here. Then you just watched.",
            "'One less seat to worry about.' ...Now there are three, Dad.",
        };

        // ---------------- manager
        var mgr = new GameObject("Climb Game").AddComponent<ClimbGame>();
        mgr.player = player != null ? player.GetComponent<Rigidbody2D>() : null;
        mgr.movement = movement;
        mgr.rockBody = rock;
        mgr.climbCamera = climbCam;
        mgr.worldBottomY = WY(ClimbLayoutData.Spawn[1]);
        mgr.breath = player != null ? player.GetComponent<Breath>() : null;
        mgr.deathShards = Frames("CharFX/Dust");
        mgr.animator = player != null ? player.GetComponent<PlayerAnimator>() : null;
        mgr.meltDrips = Frames("FX/LavaDrop");
        mgr.surfaceY = WY(ClimbLayoutData.Solids[0][1]);
        mgr.surfaceMinX = -15f;
        mgr.surfaceMaxX = WX(330f);
        int nl = ClimbLayoutData.LayerStarts.Length;
        mgr.layerStart = new Vector2[nl];
        mgr.layerBottomY = new float[nl];
        for (int i = 0; i < nl; i++)
        {
            float[] ls = ClimbLayoutData.LayerStarts[i];
            mgr.layerStart[i] = new Vector2(WX(ls[0]), WY(ls[1]) + 0.55f);
            mgr.layerBottomY[i] = WY(ls[2]);
        }
        int nb = ClimbLayoutData.Banners.Length;
        mgr.bannerLineY = new float[nb];
        mgr.bannerTitle = new string[nb];
        mgr.bannerSubtitle = new string[nb];
        for (int i = 0; i < nb; i++)
        {
            mgr.bannerLineY[i] = WY(ClimbLayoutData.Banners[i].lineY);
            mgr.bannerTitle[i] = ClimbLayoutData.Banners[i].title;
            mgr.bannerSubtitle[i] = ClimbLayoutData.Banners[i].subtitle;
        }

        AddMenuAndAmbience(true, -1);

        EditorSceneManager.SaveScene(scene, ScenePath);
        GtsBuildSettings.Ensure();
        if (player != null) Selection.activeGameObject = player;
        Debug.Log("Full Climb built and saved to " + ScenePath + "  (press Play to try it)");
    }

    // ------------------------------------------------------------------ pieces
    private static void BuildPlatform(ClimbLayoutData.Plat p, Transform parent, PhysicsMaterial2D ice)
    {
        float w = U(p.w), h = U(p.h);
        string label = string.IsNullOrEmpty(p.name) ? p.kind : p.name;
        var go = new GameObject(label + (p.crumble ? " (crumbles)" : p.sink ? " (sinks)" : p.speed > 0f ? " (moves)" : p.blinkOn > 0f ? " (blinks)" : ""));
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(WX(p.cx), WY(p.y) - h / 2f, 0f);

        if (p.art)
        {
            var sr = go.AddComponent<SpriteRenderer>();
            Sprite baked = string.IsNullOrEmpty(p.baked) ? null : AssetDatabase.LoadAssetAtPath<Sprite>(Art + "Platforms/" + p.baked + ".png");
            if (baked != null)
            {
                // v5: one hand-shaped sprite per ledge (irregular underside, colours matched to the art
                // behind it, contact shadow) - see ArtSource~/bake_platforms.py
                sr.sprite = baked;
            }
            else
            {
                sr.sprite = Spr("Platforms/" + p.sprite);
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = new Vector2(w, h);
            }
            sr.sortingOrder = 5;
            if (WY(p.y) > WY(ClimbLayoutData.FaintAboveY) && p.blinkOn <= 0f)
                go.AddComponent<FaintReveal>();   // the hidden route above the Surface
        }

        Collider2D col;
        if (p.oneWay && Mathf.Abs(p.slope) > 0.5f)
        {
            // v8: a slanted ledge - the top edge follows the pixel-sheared art
            var poly = go.AddComponent<PolygonCollider2D>();
            float sl = U(p.slope), hw = w / 2f - 0.03f, top = h / 2f;
            poly.SetPath(0, new[]
            {
                new Vector2(-hw, top - sl / 2f), new Vector2(hw, top + sl / 2f),
                new Vector2(hw, top + sl / 2f - 0.25f), new Vector2(-hw, top - sl / 2f - 0.25f),
            });
            poly.usedByEffector = true;
            col = poly;
            var effS = go.AddComponent<PlatformEffector2D>();
            effS.useOneWay = true;
            effS.surfaceArc = 170f;
            effS.useSideFriction = false;
        }
        else if (p.oneWay)
        {
            var box = go.AddComponent<BoxCollider2D>();
            col = box;
            box.size = new Vector2(w - 0.06f, 0.25f);
            box.offset = new Vector2(0f, h / 2f - 0.125f);
            box.usedByEffector = true;
            var eff = go.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 170f;
            eff.useSideFriction = false;
        }
        else
        {
            var box = go.AddComponent<BoxCollider2D>();
            col = box;
            box.size = new Vector2(w, Mathf.Max(h, 0.4f));
            box.offset = new Vector2(0f, h / 2f - box.size.y / 2f);
        }
        if (p.slippery) col.sharedMaterial = ice;

        if (p.kind == "mantle")
        {
            // the stalactite teeth under these ledges are deadly - you can't pass up through them
            var spikes = new GameObject("Spikes (deadly)");
            spikes.transform.SetParent(go.transform, false);
            spikes.transform.localPosition = new Vector3(0f, -h / 2f + U(4.5f), 0f);
            var sc = spikes.AddComponent<BoxCollider2D>();
            sc.isTrigger = true;
            sc.size = new Vector2(w - U(6f), U(6f));
            spikes.AddComponent<SpikeHazard>();
        }

        if (p.sink)
        {
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            go.AddComponent<SinkingPlatform>();
        }
        if (p.crumble && p.art)
        {
            go.AddComponent<CrumblingPlatform>().dust = Frames("CharFX/Dust");   // only triggers when you LAND on it
        }
        if (p.speed > 0f)
        {
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            go.AddComponent<MovingPlatform>().Setup(new Vector2(U(p.moveX), -U(p.moveY)), p.speed, Random.Range(0f, 6f));
        }
        if (p.blinkOn > 0f && p.art)
        {
            go.AddComponent<BlinkPlatform>().Setup(p.blinkOn, p.blinkOff, p.blinkOffset);
        }
    }

    // Lava bubbles and spurts, waterfall foam and spray, pool ripples, ocean ripples.
    private static void BuildLiquidFx(Transform parent)
    {
        Sprite[] lavaDrops = Frames("FX/LavaDrop");
        Sprite[] waterDrops = Frames("FX/WaterDrop");
        Sprite[] ripple = Frames("FX/Ripple");
        Sprite[] foam = Frames("FX/Foam");

        var lake = Fx("Lava Lake (bubbles + spurts)", parent, 24f, 462f, 3146f, 3140f);
        lake.frames = Frames("FX/LavaBubble");
        lake.fps = 9f;
        lake.interval = new Vector2(0.15f, 0.5f);
        lake.drops = lavaDrops;
        lake.burstInterval = new Vector2(0.8f, 2.4f);
        lake.burstCount = new Vector2Int(6, 14);
        lake.burstSpeed = new Vector2(3f, 8f);
        lake.burstSound = true;
        lake.sortingOrder = -80;

        var deep = Fx("Lava Body (bubbles)", parent, 10f, 470f, 3420f, 3230f);
        deep.frames = Frames("FX/LavaBubble");
        deep.interval = new Vector2(0.2f, 0.6f);
        deep.sortingOrder = -85;

        var splash = Fx("Lava Splashes", parent, 24f, 462f, 3144f, 3140f);
        splash.frames = Frames("FX/LavaSplash");
        splash.interval = new Vector2(0.3f, 0.9f);
        splash.sortingOrder = -80;

        // waterfalls: churning foam at the bottom + spray
        foreach (float[] f in new[] { new[] { 210f, 2416f }, new[] { 262f, 2824f }, new[] { 148f, 1116f } })
        {
            var fg = MakeSR("Waterfall Foam", foam.Length > 0 ? foam[0] : null, new Vector2(WX(f[0]), WY(f[1])), -70, parent);
            var ffa = fg.AddComponent<FrameAnimator>();
            ffa.frames = foam;
            ffa.fps = 12f;
            var spray = Fx("Waterfall Spray", parent, f[0] - 22f, f[0] + 22f, f[1] + 2f, f[1] - 2f);
            spray.drops = waterDrops;
            spray.burstInterval = new Vector2(0.12f, 0.3f);
            spray.burstCount = new Vector2Int(2, 5);
            spray.burstSpeed = new Vector2(1.5f, 4f);
            spray.burstSpread = 55f;
            spray.gravity = 10f;
            spray.sortingOrder = -60;
        }
        // drips from the crack onto the spire
        var crack = Fx("Crack Drips", parent, 250f, 262f, 3006f, 3002f);
        crack.drops = waterDrops;
        crack.burstInterval = new Vector2(0.6f, 1.4f);
        crack.burstCount = new Vector2Int(2, 4);
        crack.burstSpeed = new Vector2(1f, 2.5f);
        crack.burstSpread = 60f;
        crack.sortingOrder = -60;

        // ripples on the pools and the ocean surface
        foreach (float[] p in new[] { new[] { 60f, 440f, 2426f }, new[] { 60f, 410f, 2834f }, new[] { 0f, 480f, 1110f } })
        {
            var r = Fx("Ripples", parent, p[0], p[1], p[2] + 2f, p[2] - 2f);
            r.frames = ripple;
            r.interval = new Vector2(0.15f, 0.5f);
            r.sortingOrder = -70;
        }
    }

    private static SurfaceFx Fx(string name, Transform parent, float x0px, float x1px, float yBottomPx, float yTopPx)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var fx = go.AddComponent<SurfaceFx>();
        fx.minX = WX(x0px);
        fx.maxX = WX(x1px);
        fx.minY = WY(yBottomPx);
        fx.maxY = WY(yTopPx);
        return fx;
    }

    public static void AddMenuAndAmbience(bool inClimb, int fixedBand)
    {
        var go = new GameObject("Settings Menu (Esc) + Ambience");
        var menu = go.AddComponent<SettingsMenu>();
        menu.inClimb = inClimb;
        var amb = go.AddComponent<GtsAmbience>();
        amb.fixedBand = fixedBand;
    }

    private static void BuildAmbient(ClimbLayoutData.Ambient a, Transform parent)
    {
        Sprite[] frames = Frames("FX/" + a.sprite);
        if (frames.Length == 0) return;
        var go = new GameObject("Ambient " + a.sprite);
        go.transform.SetParent(parent, false);
        var ap = go.AddComponent<AmbientParticles>();
        ap.sprites = frames;
        ap.area = Rect.MinMaxRect(WX(a.x0), WY(a.y1), WX(a.x1), WY(a.y0));
        ap.ratePerSecond = a.rate;
        switch (a.sprite)
        {
            case "Ember":
                ap.mode = AmbientParticles.Mode.Rise; ap.speedRange = new Vector2(0.5f, 1.4f); ap.lifeRange = new Vector2(2f, 4.5f);
                ap.sortingOrder = -50; ap.wobble = 0.35f; break;
            case "Bubble":
            case "BubbleSmall":
                ap.mode = AmbientParticles.Mode.Rise; ap.speedRange = new Vector2(0.6f, 1.4f); ap.lifeRange = new Vector2(3f, 7f);
                ap.sortingOrder = 25; ap.wobble = 0.2f; break;
            case "Snow":
                ap.mode = AmbientParticles.Mode.Fall; ap.speedRange = new Vector2(0.4f, 0.9f); ap.lifeRange = new Vector2(6f, 12f);
                ap.sortingOrder = 30; ap.wobble = 0.4f; ap.maxParticles = 90; break;
            case "Drip":
                ap.mode = AmbientParticles.Mode.Fall; ap.speedRange = new Vector2(4f, 6f); ap.lifeRange = new Vector2(0.8f, 1.6f);
                ap.sortingOrder = -40; ap.wobble = 0f; break;
            case "Spray":
                ap.mode = AmbientParticles.Mode.Drift; ap.speedRange = new Vector2(1.5f, 3f); ap.lifeRange = new Vector2(0.4f, 0.9f);
                ap.sortingOrder = -40; ap.wobble = 0.8f; break;
            case "Firefly":
                ap.mode = AmbientParticles.Mode.Drift; ap.speedRange = new Vector2(0.3f, 0.8f); ap.lifeRange = new Vector2(3f, 6f);
                ap.sortingOrder = -40; ap.wobble = 0.3f; break;
            case "Twinkle":
                ap.mode = AmbientParticles.Mode.Twinkle; ap.speedRange = Vector2.zero; ap.lifeRange = new Vector2(0.8f, 1.6f);
                ap.sortingOrder = -95; ap.wobble = 0f; break;
            case "Spark":
                ap.mode = AmbientParticles.Mode.Along; ap.alongDirection = new Vector2(185f, 545f);
                ap.speedRange = new Vector2(2f, 4f); ap.lifeRange = new Vector2(0.6f, 1.4f); ap.sortingOrder = -60; break;
            default:
                ap.mode = AmbientParticles.Mode.Drift; ap.speedRange = new Vector2(0.1f, 0.3f); ap.lifeRange = new Vector2(4f, 8f);
                ap.sortingOrder = -45; ap.wobble = 0.15f; break;
        }
    }

    // Builds the player from the team's new rock guy sprites (Sprites/rock_guy, cut up by the art tools):
    // a root with Rigidbody2D + collider + Movement, a Body sprite, and four limb objects Movement throws.
    private static GameObject BuildPlayer(ClimbCamera climbCam, out Movement movement, out RockBody rock)
    {
        var player = new GameObject("Rock Guy (player)");
        player.tag = "Player";
        player.transform.position = new Vector3(WX(ClimbLayoutData.Spawn[0]), WY(ClimbLayoutData.Spawn[1]) + 0.55f, 0f);

        var rb = player.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.gravityScale = 1.6f;
        // v12: fast pulls could tunnel through the thin side barriers - sweep the collisions instead
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var box = player.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.5f, 0.9f);
        box.offset = new Vector2(0f, -0.03f);
        box.edgeRadius = 0.02f;

        Sprite[] idle = Frames("Rock/Idle");
        var bodyGo = MakeSR("Body", idle.Length > 0 ? idle[0] : null, Vector2.zero, 10, player.transform);
        bodyGo.transform.localPosition = Vector3.zero;

        string[] limbNames = { "HandL", "HandR", "FootL", "FootR" };
        Vector2[] home =
        {
            new Vector2(-0.3594f, -0.25f), new Vector2(0.3125f, -0.0938f),
            new Vector2(-0.1406f, -0.4219f), new Vector2(0.2344f, -0.4062f),
        };
        var limbs = new Transform[4];
        var normal = new Sprite[4];
        var glowing = new Sprite[4];
        var thrown = new Sprite[4];
        for (int i = 0; i < 4; i++)
        {
            normal[i] = Spr("Rock/Parts/" + limbNames[i]);
            glowing[i] = Spr("Rock/Parts/" + limbNames[i] + "_Glow");
            thrown[i] = Spr("Rock/Parts/" + limbNames[i] + "_Thrown");
            var lg = MakeSR(limbNames[i], normal[i], Vector2.zero, 11, player.transform);
            lg.transform.localPosition = home[i];
            lg.GetComponent<SpriteRenderer>().enabled = false;   // drawn into the body frames while attached
            var lrb = lg.AddComponent<Rigidbody2D>();
            lrb.gravityScale = 0f;
            lrb.simulated = false;
            lrb.interpolation = RigidbodyInterpolation2D.Interpolate;
            lrb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            // v5: thrown limbs are real little rocks - they land on ledges and slide down walls
            var lc = lg.AddComponent<CircleCollider2D>();
            lc.radius = 0.09f;
            lc.sharedMaterial = LimbMaterial();
            limbs[i] = lg.transform;
        }

        movement = player.AddComponent<Movement>();
        var so = new SerializedObject(movement);
        SetRef(so, "leftArm", limbs[0]);
        SetRef(so, "rightArm", limbs[1]);
        SetRef(so, "leftLeg", limbs[2]);
        SetRef(so, "rightLeg", limbs[3]);
        Set(so, "magneticStrengthPerUnit", 3.4f);
        Set(so, "maxAddedVelocity", 10f);          // v11: arms back to 10; all four = 15 (x1.5, at the top of the charge swing)
        Set(so, "throwSpawnDistance", 0.2f);
        Set(so, "limbGravityScale", 1f);
        var dbg = so.FindProperty("showDebugDirections");
        if (dbg != null) dbg.boolValue = false;
        var cc = so.FindProperty("chargeControls");
        if (cc != null) cc.boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();

        rock = player.AddComponent<RockBody>();
        rock.movement = movement;
        rock.waterDrops = Frames("FX/WaterDrop");
        rock.foam = Frames("FX/Foam");
        rock.coreY = 0f;                       // bottom of the background strip = the core
        rock.surfaceY = WY(1000f);             // the riverbank ground
        rock.topY = WY(84f);                   // the launch pad: gravity fades to 0.7 on the way up

        var anim = player.AddComponent<PlayerAnimator>();
        anim.body = bodyGo.GetComponent<SpriteRenderer>();
        anim.movement = movement;
        anim.rockBody = rock;
        anim.climbCamera = climbCam;
        anim.idle = idle;
        anim.charge = Frames("Rock/Charge");
        anim.handless = Frames("Rock/Handless");
        anim.limbless = Frames("Rock/Limbless");
        anim.limbNormal = normal;
        anim.limbGlow = glowing;
        anim.limbThrown = thrown;
        anim.limbHalo = Frames("CharFX/LimbHalo");
        anim.dust = Frames("CharFX/Dust");
        anim.chargeGlow = Frames("CharFX/ChargeGlow");

        var fx = player.AddComponent<MagnetFX>();
        fx.movement = movement;
        fx.climbCamera = climbCam;
        fx.ringFrames = Frames("CharFX/MagnetRing");
        fx.tetherDot = Spr("CharFX/TetherDot/TetherDot_00");

        var thoughts = player.AddComponent<PlayerThoughts>();
        thoughts.bubbleSprite = bubbleSpriteForPlayer != null ? bubbleSpriteForPlayer : Spr("UI/Bubble");
        thoughts.tailSprite = tailSpriteForPlayer != null ? tailSpriteForPlayer : Spr("UI/BubbleTail");
        thoughts.fontAtlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "UI/PixelFont.png");

        var breath = player.AddComponent<Breath>();
        breath.rockBody = rock;
        breath.tintTarget = null;   // PlayerAnimator mixes the breath tint with the heat glow
        breath.smallBubbles = Frames("FX/BubbleSmall");
        breath.bigBubbles = Frames("FX/Bubble");
        breath.thinAirAboveY = WY(460f);     // the upper atmosphere
        breath.thinAirSeconds = 40f;

        anim.breath = breath;
        anim.moltenDrips = Frames("FX/LavaDrop");
        anim.hotBelowY = WY(ClimbLayoutData.HotBelow);
        anim.coreY = 0f;
        anim.coldTopY = WY(1590f);
        anim.coldBottomY = WY(2030f);

        var aim = player.AddComponent<AimPreview>();
        aim.movement = movement;
        aim.body = rb;
        aim.dot = Spr("CharFX/TetherDot/TetherDot_00");

        climbCam.target = player.transform;
        climbCam.targetBody = rb;
        climbCam.rockBody = rock;
        climbCam.movement = movement;

        // also save him as a prefab the team can drop into other scenes
        PrefabUtility.SaveAsPrefabAssetAndConnect(player, PlayerPrefabPath, InteractionMode.AutomatedAction);
        return player;
    }

    private static void SetRef(SerializedObject so, string field, Object value)
    {
        var p = so.FindProperty(field);
        if (p != null) p.objectReferenceValue = value;
    }

    private static void Set(SerializedObject so, string field, float value)
    {
        var p = so.FindProperty(field);
        if (p != null) p.floatValue = value;
    }

    private static NpcActor flintTop;
    private static Sprite bubbleSpriteForPlayer, tailSpriteForPlayer;

    private static bool IsAnnoying(string id) =>
        id.StartsWith("chip") || id.StartsWith("gravelle") || id.StartsWith("mica") || id == "rubble" || id == "slate";

    private static void SideChainSplit(string name, float[] pts, Transform parent)
    {
        // points run bottom to top; the first ones (below LavaWallBelow) are the Core's lava columns
        var lava = new List<float>();
        var rock = new List<float>();
        int i = 0;
        for (; i + 1 < pts.Length && pts[i + 1] >= ClimbLayoutData.LavaWallBelow; i += 2) { lava.Add(pts[i]); lava.Add(pts[i + 1]); }
        if (lava.Count >= 2) { rock.Add(lava[lava.Count - 2]); rock.Add(lava[lava.Count - 1]); }
        for (; i + 1 < pts.Length; i += 2) { rock.Add(pts[i]); rock.Add(pts[i + 1]); }
        if (lava.Count >= 4)
            SideChain(name + " - LAVA (deadly)", lava.ToArray(), parent).AddComponent<LavaHazard>().message = "Touched the lava wall";
        if (rock.Count >= 4) SideChain(name, rock.ToArray(), parent);
    }

    private static void AddDripper(string name, float[] d, LavaDripper.Mode mode, Sprite[] drops, Sprite glow, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(WX(d[0]), WY(d[1]), 0f);
        var dr = go.AddComponent<LavaDripper>();
        dr.mode = mode;
        dr.dropFrames = drops;
        dr.glow = glow;
        dr.period = d[2];
        dr.phase = d[3];
    }

    private static void BuildInteractable(ClimbLayoutData.Interact it, Transform parent, List<SpriteRenderer> reveal)
    {
        Vector2 feet = new Vector2(WX(it.x), WY(it.y));
        switch (it.kind)
        {
            case "lever":
            {
                Sprite up = Spr("Interact/Lever_0"), down = Spr("Interact/Lever_1");
                var go = MakeSR("Old Lever (Enter)", up, feet + new Vector2(0f, U(8f)), 8, parent);
                var lever = go.AddComponent<Lever>();
                lever.up = up;
                lever.down = down;
                lever.label = "Pull the lever";
                // the bridge it controls
                Sprite bs = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "Platforms/Baked/Bridge.png");
                float bh = U(12f);
                var b = MakeSR("Sliding Bridge (lever)", bs, new Vector2(WX(it.bx), WY(it.by) - bh / 2f), 5, parent);
                var rb = b.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                var c = b.AddComponent<BoxCollider2D>();
                c.size = new Vector2(U(it.bw) - 0.06f, 0.25f);
                c.offset = new Vector2(0f, bh / 2f - 0.125f);
                c.usedByEffector = true;
                var eff = b.AddComponent<PlatformEffector2D>();
                eff.useOneWay = true;
                eff.surfaceArc = 170f;
                var sb = b.AddComponent<SlidingBridge>();
                sb.slide = U(it.slide);
                lever.bridge = sb;
                break;
            }
            case "tablet":
            {
                var go = new GameObject("Rune Tablet (Enter)");
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(feet.x, feet.y + U(7f), 0f);
                var lore = go.AddComponent<LoreObject>();
                lore.radius = 2.2f;
                lore.label = "Read the runes";
                lore.glowFrames = Frames("Interact/Runes");
                lore.title = "The Rune Tablet";
                lore.pages = new[]
                {
                    "WE WHO LIVED BELOW THE SEA OF STONE BUILT THIS HALL, AND THE BRIDGE THAT HIDES IN ITS WALL.",
                    "WHEN THE DARK BEGINS TO EAT THE STARS, A VESSEL OF FIRE WILL WAIT ABOVE THE LAST CLOUD.",
                    "ONLY THE CHOSEN STONE CAN WAKE IT. THOSE WHO TAKE THE STONE'S PLACE WILL NOT RISE.",
                    "THE SURFACE IS NOT THE END. DO NOT STOP AT THE SIGN.",
                };
                break;
            }
            case "terminal":
            {
                Sprite[] fr = Frames("Interact/Terminal");
                var go = MakeSR("Dr. Marrow's Terminal (Enter)", fr.Length > 0 ? fr[0] : null, feet + new Vector2(0f, U(11f)), 3, parent);
                var lore = go.AddComponent<LoreObject>();
                lore.frames = fr;
                lore.fps = 5f;
                lore.needsVisible = true;
                lore.label = "Use the terminal";
                lore.title = "PROJECT SURFACE  -  Dr. Marrow";
                var bp = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Interact/Blueprint.png");
                lore.picture = bp;
                lore.pages = new[]
                {
                    "MK-I 'SURFACE'. One seat. Hatch keyed to the subject's magnetic field. Black hole ETA: days. Status: FUELLED.",
                    "LOG: Hatch opened by subject. Subject ejected by passengers. LOCKDOWN ENGAGED from this terminal.",
                    "LOG: Passengers remain at the pad. Air pressure at that altitude: critical. ...Life signs: none.",
                    "Personal note: the lock still answers to his magnet. If he makes it back up there, let him go.",
                };
                go.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0f);
                reveal.Add(go.GetComponent<SpriteRenderer>());
                break;
            }
            case "gravity":
            {
                Sprite idle = Spr("Interact/GravityButton_0"), on = Spr("Interact/GravityButton_1");
                var go = MakeSR("Gravity Damper Button (Enter)", idle, feet + new Vector2(0f, U(7f)), 3, parent);
                var gb = go.AddComponent<GravityButton>();
                gb.idle = idle;
                gb.pressed = on;
                gb.seconds = it.seconds;
                gb.needsVisible = true;
                gb.label = "Press the big button";
                go.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0f);
                reveal.Add(go.GetComponent<SpriteRenderer>());
                break;
            }
        }
    }

    private static string NpcFolder(string id)
    {
        switch (id)
        {
            case "cinder": return "Cinder";
            case "pip": return "Pip";
            case "flint1":
            case "flint2": return "Flint";
            case "flint3": return "FlintScarf";
            case "archivist": return "Archivist";
            case "flopsworth": return "Flopsworth";
            case "shell": return "Shell";
            case "pebble": return "Pebble";
            case "marrow": return "Marrow";
            case "gale": return "Gale";
            case "chip": case "chip2": return "Chip";
            case "gravelle": case "gravelle2": return "Gravelle";
            case "mica": case "mica2": return "Mica";
            case "rubble": return "Rubble";
            case "ash": return "Ash";
            case "tuff": return "Tuff";
            case "quartz": return "Quartz";
            case "slate": return "Slate";
        }
        return id;
    }

    // ------------------------------------------------------------------ helpers
    private static PhysicsMaterial2D IceMaterial()
    {
        var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(IceMaterialPath);
        if (m == null)
        {
            m = new PhysicsMaterial2D("Ice (no friction)") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(m, IceMaterialPath);
        }
        return m;
    }

    private static PhysicsMaterial2D LimbMaterial()
    {
        const string path = "Assets/GTS Climb/Limb (grippy).physicsMaterial2D";
        var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (m == null)
        {
            m = new PhysicsMaterial2D("Limb (grippy)") { friction = 0.9f, bounciness = 0.15f };
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    private static GameObject SideChain(string name, float[] pts, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var edge = go.AddComponent<EdgeCollider2D>();
        var list = new List<Vector2>();
        for (int i = 0; i + 1 < pts.Length; i += 2) list.Add(new Vector2(WX(pts[i]), WY(pts[i + 1])));
        edge.SetPoints(list);
        edge.edgeRadius = 0.1f;   // v12: thicker, so nothing slips between the segments
        return go;
    }

    private static GameObject Box(string name, float[] r, Transform parent, bool trigger)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(WX((r[0] + r[2]) / 2f), WY((r[1] + r[3]) / 2f), 0f);
        var c = go.AddComponent<BoxCollider2D>();
        c.size = new Vector2(U(r[2] - r[0]), U(r[3] - r[1]));
        c.isTrigger = trigger;
        return go;
    }

    public static GameObject MakeSR(string name, Sprite sprite, Vector2 pos, int order, Transform parent)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return go;
    }

    public static Sprite Spr(string rel)
    {
        string path = Art + rel + ".png";
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogWarning("Missing sprite " + path);
        return s;
    }

    public static Sprite[] Frames(string folder)
    {
        string dir = (Art + folder).TrimEnd('/');
        if (!AssetDatabase.IsValidFolder(dir)) return new Sprite[0];
        var paths = AssetDatabase.FindAssets("t:Texture2D", new[] { dir })
            .Select(g => AssetDatabase.GUIDToAssetPath(g))
            .Where(p => System.IO.Path.GetDirectoryName(p).Replace('\\', '/') == dir)
            .OrderBy(p => p)
            .ToList();
        var list = new List<Sprite>();
        foreach (string p in paths)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(p);
            if (s != null) list.Add(s);
        }
        return list.ToArray();
    }
}

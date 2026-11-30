using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// GTS > Build Rocket Escape: the team's asteroid-dodging rocket game (SpaceshipMovement,
// ShipHealth, ShipShake, AsteroidSpawner2D, the hz2 fuel tank bar) as its own scene, with the
// Earth shrinking below and the Icarus ending. Uses the same values as SampleScene.
public static class RocketEscapeBuilder
{
    public const string ScenePath = "Assets/Scenes/RocketEscape.unity";

    [MenuItem("GTS/Build Rocket Escape", priority = 3)]
    public static void BuildMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
    }

    public static void Build()
    {
        GtsArtImport.ConfigureAll();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 7.5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.027f, 0.03f, 0.1f);
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        camGo.AddComponent<AudioListener>();
        var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;

        // tall starfield that the ship flies up through (camera follows the ship)
        Sprite stars = ClimbLevelBuilder.Spr("Title/SpaceBackdrop");
        // v10: three columns and one extra row below, so pulling the camera back never shows empty black
        for (int i = -1; i < 6; i++)
            for (int c = -1; c <= 1; c++)
                ClimbLevelBuilder.MakeSR("Space " + i + "," + c, stars, new Vector2(c * 30f, i * 100f + 40f), -100, null);

        Sprite[] earth = ClimbLevelBuilder.Frames("Title/Earth");
        var earthGo = ClimbLevelBuilder.MakeSR("Earth (falling away)", earth.Length > 0 ? earth[0] : null, new Vector2(0f, -8f), -50, null);
        earthGo.transform.localScale = Vector3.one * 2.2f;
        var efa = earthGo.AddComponent<FrameAnimator>();
        efa.frames = earth;
        efa.fps = 5f;
        efa.activeRange = 0f;

        // the ship (same setup as SampleScene)
        var ship = ClimbLevelBuilder.MakeSR("Spaceship", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/spaceship.psd"), new Vector2(0f, -3.2f), 10, null);
        var rb = ship.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        var col = ship.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.197f, 2.5f);
        ship.AddComponent<SpaceshipMovement>();
        var health = ship.AddComponent<ShipHealth>();
        health.drainTime = 60f;
        ship.AddComponent<ShipShake>();

        var follow = camGo.AddComponent<CameraMovement>();
        follow.ship = ship.transform;
        follow.yOffset = 3f;

        // asteroid spawner with the team's three asteroid prefabs
        var spawnerGo = new GameObject("AsteroidSpawner");
        var spawner = spawnerGo.AddComponent<AsteroidSpawner2D>();
        spawner.asteroidPrefabs = new[]
        {
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/asteroid1.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/asteroid2.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/asteroid3.prefab"),
        };
        spawner.ship = ship.transform;
        spawner.spawnInterval = 0.35f;
        spawner.spawnMargin = 2.5f;
        spawner.maxAsteroids = 30;
        spawner.minSpeed = 6f;
        spawner.maxSpeed = 12f;
        spawner.aimSpread = 4f;
        spawner.maxSpin = 180f;
        spawner.minScale = 0.9f;
        spawner.maxScale = 1.6f;

        // fuel tank bar (hz2 frame + liquid, filled horizontally)
        var canvasGo = new GameObject("Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800f, 600f);
        canvasGo.AddComponent<GraphicRaycaster>();

        var frameGo = new GameObject("HealthBarFrame", typeof(RectTransform));
        frameGo.transform.SetParent(canvasGo.transform, false);
        var frt = frameGo.GetComponent<RectTransform>();
        frt.anchorMin = frt.anchorMax = new Vector2(0f, 1f);
        frt.pivot = new Vector2(0f, 1f);
        frt.anchoredPosition = new Vector2(16f, -16f);
        frt.sizeDelta = new Vector2(408f, 24f);
        var fill = new GameObject("HealthBarFill", typeof(RectTransform));
        fill.transform.SetParent(frameGo.transform, false);
        var lrt = fill.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = lrt.offsetMax = Vector2.zero;
        var fillImg = fill.AddComponent<Image>();
        fillImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/hz2_tank_liquid.png");
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = 0;
        var frameImg = new GameObject("Frame", typeof(RectTransform));
        frameImg.transform.SetParent(frameGo.transform, false);
        var rt2 = frameImg.GetComponent<RectTransform>();
        rt2.anchorMin = Vector2.zero;
        rt2.anchorMax = Vector2.one;
        rt2.offsetMin = rt2.offsetMax = Vector2.zero;
        frameImg.AddComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/hz2_tank_frame.png");
        health.fillImage = fillImg;

        var ending = new GameObject("Rocket Ending").AddComponent<RocketEnding>();
        ending.ship = health;
        ending.spawner = spawner;
        ending.earth = earthGo.transform;

        // v9: the black hole that swallows the Earth at the very end
        var bh = ending.gameObject.AddComponent<BlackHoleEnding>();
        bh.earth = earthGo.transform;
        bh.ship = ship.transform;
        bh.disableOnStart = new Behaviour[] { follow, ship.GetComponent<SpaceshipMovement>() };
        bh.core = ClimbLevelBuilder.Spr("BlackHole/Core");
        bh.diskBack = ClimbLevelBuilder.Frames("BlackHole/DiskBack");
        bh.diskFront = ClimbLevelBuilder.Frames("BlackHole/DiskFront");
        bh.sparks = ClimbLevelBuilder.Frames("BlackHole/Spark");
        bh.holeOffset = new Vector2(9f, 3.5f);   // beside the (big) Earth
        bh.holeScale = 1.8f;
        ending.blackHole = bh;

        ClimbLevelBuilder.AddMenuAndAmbience(false, 7);

        EditorSceneManager.SaveScene(scene, ScenePath);
        GtsBuildSettings.Ensure();
        Debug.Log("Rocket Escape built: " + ScenePath);
    }
}

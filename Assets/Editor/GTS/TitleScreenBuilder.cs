using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// GTS > Build Title Screen: the v6 template as a live scene (animated Earth + logo from the
// template video, twinkling stars, meteors, the Rock Elemental waving "PLAY GAME!").
public static class TitleScreenBuilder
{
    public const string ScenePath = "Assets/Scenes/TitleScreen.unity";

    [MenuItem("GTS/Build Title Screen", priority = 2)]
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
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.027f, 0.03f, 0.1f);
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        camGo.AddComponent<AudioListener>();
        var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;

        var root = new GameObject("Title").transform;
        ClimbLevelBuilder.MakeSR("Stars", ClimbLevelBuilder.Spr("Title/TitleStars"), Vector2.zero, -100, root);
        ClimbLevelBuilder.MakeSR("Moon", ClimbLevelBuilder.Spr("Title/Moon"), new Vector2(-7.6f, 4.0f), -90, root);

        var twinkle = new GameObject("Twinkles").AddComponent<AmbientParticles>();
        twinkle.transform.SetParent(root, false);
        twinkle.sprites = ClimbLevelBuilder.Frames("FX/Twinkle");
        twinkle.mode = AmbientParticles.Mode.Twinkle;
        twinkle.area = new Rect(-9f, -5f, 18f, 10f);
        twinkle.ratePerSecond = 6f;
        twinkle.lifeRange = new Vector2(0.8f, 1.6f);
        twinkle.speedRange = Vector2.zero;
        twinkle.sortingOrder = -95;

        var meteors = new GameObject("Meteors").AddComponent<AmbientParticles>();
        meteors.transform.SetParent(root, false);
        meteors.sprites = new[] { ClimbLevelBuilder.Spr("Title/Meteor") };
        meteors.mode = AmbientParticles.Mode.Along;
        meteors.alongDirection = new Vector2(1f, -0.36f);
        meteors.area = new Rect(-12f, 0f, 14f, 6f);
        meteors.ratePerSecond = 0.5f;
        meteors.speedRange = new Vector2(9f, 13f);
        meteors.lifeRange = new Vector2(1.2f, 1.8f);
        meteors.sortingOrder = -80;
        meteors.transform.rotation = Quaternion.identity;

        Sprite[] earth = ClimbLevelBuilder.Frames("Title/Earth");
        var earthGo = ClimbLevelBuilder.MakeSR("Earth (from the v6 template)", earth.Length > 0 ? earth[0] : null, new Vector2(-4.3f, -0.6f), -10, root);
        var efa = earthGo.AddComponent<FrameAnimator>();
        efa.frames = earth;
        efa.fps = 5f;
        efa.activeRange = 0f;
        efa.randomStart = false;

        var logo = ClimbLevelBuilder.MakeSR("Logo", ClimbLevelBuilder.Spr("Title/Logo"), new Vector2(4.2f, 2.0f), 10, root);
        var press = ClimbLevelBuilder.MakeSR("Press Space", ClimbLevelBuilder.Spr("Title/PressSpace"), new Vector2(4.2f, -1.3f), 10, root);
        press.transform.localScale = Vector3.one * 1.4f;
        var loading = ClimbLevelBuilder.MakeSR("Loading", ClimbLevelBuilder.Spr("Title/Loading"), new Vector2(0f, 0f), 50, root);
        loading.transform.localScale = Vector3.one * 1.6f;

        Sprite[] wave = ClimbLevelBuilder.Frames("Title/RockWave");
        var rock = ClimbLevelBuilder.MakeSR("Rock Elemental (waving)", wave.Length > 0 ? wave[0] : null, new Vector2(-2.9f, 1.4f), 20, root);
        var rfa = rock.AddComponent<FrameAnimator>();
        rfa.frames = wave;
        rfa.fps = 5f;
        rfa.activeRange = 0f;
        rfa.randomStart = false;

        var bubbleGo = ClimbLevelBuilder.MakeSR("PLAY GAME bubble", ClimbLevelBuilder.Spr("Title/PlayBubble_0"), new Vector2(-4.6f, 3.0f), 30, root);
        var bfa = bubbleGo.AddComponent<FrameAnimator>();
        bfa.frames = new[] { ClimbLevelBuilder.Spr("Title/PlayBubble_0"), ClimbLevelBuilder.Spr("Title/PlayBubble_1") };
        bfa.fps = 2f;
        bfa.activeRange = 0f;

        var ts = new GameObject("Title Screen").AddComponent<TitleScreen>();
        ts.firstScene = "FullClimb";
        ts.rock = rock.transform;
        ts.playBubble = bubbleGo.transform;
        ts.pressSpace = press.GetComponent<SpriteRenderer>();
        ts.loading = loading.GetComponent<SpriteRenderer>();
        ts.logo = logo.transform;

        ClimbLevelBuilder.AddMenuAndAmbience(false, 7);

        EditorSceneManager.SaveScene(scene, ScenePath);
        GtsBuildSettings.Ensure();
        Debug.Log("Title screen built: " + ScenePath);
    }
}

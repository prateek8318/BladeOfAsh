using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEditor.Animations;
using UnityEngine.Rendering.PostProcessing;

// Builds the game scene from code: materials, player, camera, managers.
// The realms themselves are built at runtime by MapBuilder so the player can pick one.
// Menu: Blade of Ash > Rebuild Scene  /  Blade of Ash > Build macOS App
public static class SceneBuilder
{
    const string ScenePath = "Assets/Scenes/Arena.unity";
    const string MatDir = "Assets/Materials";

    [MenuItem("Blade of Ash/Rebuild Scene")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");

        VoiceForge.Generate(); // record any new/changed voice-over lines (Resources/VO)
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------------- Managers + materials
        var gm = new GameObject("GameManager");
        var a = gm.AddComponent<GameAssets>();

        // World
        a.stone = TriMat("Stone", new Color(1.0f, 0.93f, 0.84f), 0.32f, TextureForge.Kind.Rock, 4f, 1.1f);
        a.darkStone = TriMat("DarkStone", new Color(0.88f, 0.82f, 0.75f), 0.3f, TextureForge.Kind.Ashlar, 4f, 1f);
        a.arenaFloor = TriMat("ArenaFloor", new Color(1.0f, 0.93f, 0.83f), 0.38f, TextureForge.Kind.Flagstone, 4.5f, 1.1f);
        a.ashGround = TriMat("AshGround", new Color(0.62f, 0.54f, 0.46f), 0.18f, TextureForge.Kind.Ground, 3f, 1f);
        a.rune = Mat("Rune", new Color(0.25f, 0.08f, 0.03f), 0f, 0.4f, new Color(1.25f, 0.3f, 0.04f));
        a.fire = Mat("Fire", new Color(1f, 0.5f, 0.1f), 0f, 0.5f, new Color(2.6f, 0.85f, 0.1f));
        a.iron = TriMat("Iron", new Color(0.55f, 0.53f, 0.52f), 0.6f, TextureForge.Kind.Metal, 1.2f, 0.8f, 0.85f);
        a.snow = TriMat("Snow", new Color(0.95f, 0.98f, 1.05f), 0.35f, TextureForge.Kind.Ground, 5f, 0.45f);
        a.ice = TriMat("Ice", new Color(0.5f, 0.7f, 0.86f), 0.92f, TextureForge.Kind.Rock, 6f, 0.35f, 0.1f);
        a.frostStone = TriMat("FrostStone", new Color(0.92f, 0.95f, 1.0f), 0.4f, TextureForge.Kind.Rock, 4f, 1.1f);
        a.crystal = Mat("Crystal", new Color(0.22f, 0.42f, 0.58f), 0.25f, 0.96f, new Color(0.05f, 0.2f, 0.38f));
        a.pineLeaf = Mat("PineLeaf", new Color(0.1f, 0.2f, 0.16f), 0f, 0.1f);
        a.bark = TriMat("Bark", new Color(0.36f, 0.26f, 0.2f), 0.2f, TextureForge.Kind.Rock, 1.2f, 1.4f);
        a.obsidian = TriMat("Obsidian", new Color(0.42f, 0.4f, 0.48f), 0.85f, TextureForge.Kind.Rock, 5f, 0.9f, 0.2f);
        a.stormStone = TriMat("StormStone", new Color(0.86f, 0.85f, 0.95f), 0.4f, TextureForge.Kind.Ashlar, 4f, 1f);
        a.stormRune = Mat("StormRune", new Color(0.2f, 0.16f, 0.4f), 0f, 0.5f, new Color(0.35f, 0.25f, 1.0f));
        a.cloud = Mat("Cloud", new Color(0.32f, 0.3f, 0.42f), 0f, 0f);
        a.wood = TriMat("Wood", new Color(0.72f, 0.56f, 0.4f), 0.2f, TextureForge.Kind.Bark, 2.2f, 1f);
        a.roof = TriMat("RoofTile", new Color(0.72f, 0.5f, 0.42f), 0.35f, TextureForge.Kind.RoofTile, 3f, 1f);
        a.sky = SkyMat();
        a.worldMats = worldMats.Select(w => w.Item1).ToArray();
        a.worldTiling = worldMats.Select(w => w.Item2).ToArray();
        worldMats.Clear();
        a.treeBark = BarkMat();
        a.water = WaterMat();
        a.terrain = ShaderMat("Terrain", "BladeOfAsh/Terrain", TextureForge.Get(TextureForge.Kind.Ground).albedo);
        a.terrain.SetTexture("_RockTex", TextureForge.Get(TextureForge.Kind.Rock).albedo);
        a.leaves = ShaderMat("Leaves", "BladeOfAsh/Foliage", FoliageForge.Get(FoliageForge.Kind.Leaves));
        a.needles = ShaderMat("Needles", "BladeOfAsh/Foliage", FoliageForge.Get(FoliageForge.Kind.Pine));
        a.grass = ShaderMat("Grass", "BladeOfAsh/Foliage", FoliageForge.Get(FoliageForge.Kind.Grass));
        a.grass.SetFloat("_Wind", 0.16f);
        a.ivy = ShaderMat("Ivy", "BladeOfAsh/Foliage", FoliageForge.Get(FoliageForge.Kind.Ivy));
        a.ivy.SetFloat("_Wind", 0.03f);

        // Heroes
        a.heroSkin = Mat("HeroSkin", new Color(0.62f, 0.45f, 0.36f), 0f, 0.35f);
        a.heroArmor = Mat("HeroArmor", new Color(0.22f, 0.2f, 0.19f), 0.7f, 0.55f);
        a.heroCape = Mat("HeroCape", new Color(0.35f, 0.06f, 0.04f), 0f, 0.15f);
        a.heroEmber = Mat("HeroEmber", new Color(1f, 0.45f, 0.1f), 0f, 0.6f, new Color(3f, 1f, 0.15f));
        a.ysraSkin = Mat("YsraSkin", new Color(0.78f, 0.66f, 0.6f), 0f, 0.35f);
        a.ysraArmor = Mat("YsraArmor", new Color(0.12f, 0.16f, 0.26f), 0.6f, 0.6f);
        a.ysraCape = Mat("YsraCape", new Color(0.08f, 0.3f, 0.38f), 0f, 0.2f);
        a.ysraGlow = Mat("YsraGlow", new Color(0.45f, 0.85f, 1f), 0f, 0.6f, new Color(0.8f, 2.4f, 3.2f));
        a.gorrunSkin = Mat("GorrunSkin", new Color(0.38f, 0.3f, 0.28f), 0f, 0.2f);
        a.gorrunArmor = Mat("GorrunArmor", new Color(0.3f, 0.22f, 0.16f), 0.7f, 0.45f);
        a.gorrunCape = Mat("GorrunCape", new Color(0.2f, 0.12f, 0.06f), 0f, 0.1f);
        a.gorrunGlow = Mat("GorrunGlow", new Color(1f, 0.7f, 0.2f), 0f, 0.6f, new Color(3.2f, 1.6f, 0.2f));

        a.kaelHair = Mat("KaelHair", new Color(0.07f, 0.05f, 0.045f), 0f, 0.3f);
        a.ysraHair = Mat("YsraHair", new Color(0.78f, 0.8f, 0.86f), 0.1f, 0.55f);
        a.gorrunHair = Mat("GorrunHair", new Color(0.38f, 0.14f, 0.05f), 0f, 0.25f);
        a.leather = Mat("Leather", new Color(0.17f, 0.11f, 0.075f), 0f, 0.3f);
        a.gold = Mat("Gold", new Color(0.78f, 0.56f, 0.24f), 0.9f, 0.7f);

        // Weapons
        a.blade = Mat("Blade", new Color(0.3f, 0.1f, 0.03f), 0f, 0.5f, new Color(1.6f, 0.42f, 0.05f)); // ember inlay in the fuller
        a.steel = SteelMat("Steel", new Color(0.78f, 0.77f, 0.76f), 0.82f);
        a.darkSteel = SteelMat("DarkSteel", new Color(0.32f, 0.3f, 0.3f), 0.62f);
        a.spear = Mat("Spear", new Color(0.6f, 0.85f, 1f), 0.6f, 0.8f, new Color(0.6f, 1.6f, 2.6f));
        a.fang = Mat("Fang", new Color(0.3f, 0.08f, 0.03f), 0f, 0.5f, new Color(1.5f, 0.3f, 0.04f));
        a.maulHead = SteelMat("MaulHead", new Color(0.42f, 0.43f, 0.48f), 0.6f);
        a.lightning = Mat("Lightning", new Color(0.75f, 0.85f, 1f), 0f, 0.5f, new Color(1.2f, 1.7f, 2.8f));
        a.trail = SpriteMat("Trail", Color.white);

        // Enemies
        a.gruntSkin = Mat("GruntSkin", new Color(0.36f, 0.4f, 0.33f), 0f, 0.2f);
        a.gruntArmor = Mat("GruntArmor", new Color(0.33f, 0.22f, 0.14f), 0.2f, 0.25f);
        a.bruteSkin = Mat("BruteSkin", new Color(0.45f, 0.16f, 0.12f), 0f, 0.25f);
        a.bruteArmor = Mat("BruteArmor", new Color(0.18f, 0.17f, 0.17f), 0.75f, 0.45f);
        a.casterRobe = Mat("CasterRobe", new Color(0.25f, 0.1f, 0.2f), 0f, 0.15f);
        a.casterGlow = Mat("CasterGlow", new Color(1f, 0.3f, 0.6f), 0f, 0.6f, new Color(3f, 0.6f, 1.8f));
        a.stalkerSkin = Mat("StalkerSkin", new Color(0.08f, 0.07f, 0.1f), 0.2f, 0.45f);
        a.bossSkin = Mat("BossSkin", new Color(0.16f, 0.12f, 0.2f), 0f, 0.3f);
        a.bossArmor = Mat("BossArmor", new Color(0.08f, 0.07f, 0.1f), 0.85f, 0.6f);
        a.bossGlow = Mat("BossGlow", new Color(0.7f, 0.25f, 1f), 0f, 0.6f, new Color(2.2f, 0.6f, 3.2f));
        a.frostBossArmor = Mat("FrostBossArmor", new Color(0.55f, 0.7f, 0.85f), 0.8f, 0.8f);
        a.frostGlow = Mat("FrostGlow", new Color(0.2f, 0.35f, 0.45f), 0f, 0.6f, new Color(0.35f, 1.1f, 1.6f));
        a.stormBossArmor = Mat("StormBossArmor", new Color(0.12f, 0.12f, 0.18f), 0.85f, 0.6f);
        a.stormGlow = Mat("StormGlow", new Color(0.3f, 0.25f, 0.5f), 0f, 0.6f, new Color(0.7f, 0.6f, 1.6f));
        a.enemyEye = Mat("EnemyEye", new Color(1f, 0.1f, 0.05f), 0f, 0.5f, new Color(4f, 0.3f, 0.1f));
        a.bolt = Mat("Bolt", new Color(1f, 0.3f, 0.6f), 0f, 0.6f, new Color(3f, 0.6f, 1.8f));
        a.telegraph = SpriteMat("Telegraph", new Color(1f, 0.25f, 0.1f, 0.33f));

        // FX
        a.shard = Mat("Shard", new Color(0.5f, 0.12f, 0.08f), 0f, 0.3f, new Color(0.6f, 0.12f, 0.02f));
        a.iceShard = Mat("IceShard", new Color(0.7f, 0.9f, 1f), 0f, 0.8f, new Color(0.4f, 0.8f, 1.2f));
        a.spawnRing = Mat("SpawnRing", new Color(0.6f, 0.2f, 1f), 0f, 0.5f, new Color(1.6f, 0.4f, 2.4f));
        a.shockwave = Mat("Shockwave", new Color(1f, 0.6f, 0.2f), 0f, 0.5f, new Color(3f, 1.2f, 0.2f));
        a.healOrb = Mat("HealOrb", new Color(0.3f, 1f, 0.4f), 0f, 0.8f, new Color(0.6f, 3f, 0.8f));
        a.rageAura = Mat("RageAura", new Color(1f, 0.3f, 0.05f), 0f, 0.5f, new Color(4f, 0.8f, 0.05f));

        a.mist = SoftMat("Mist", "Legacy Shaders/Particles/Alpha Blended", false);
        a.shaft = SoftMat("LightShaft", "Legacy Shaders/Particles/Additive", true);
        a.ember = SoftMat("Ember", "Legacy Shaders/Particles/Additive", false);
        SetupHeroModels(a);
        SetupEnemyModels(a);
        gm.AddComponent<GameManager>();

        // ---------------- Player
        var player = new GameObject("Player");
        player.transform.position = new Vector3(0, 0.05f, -4f);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 2.1f; cc.radius = 0.45f; cc.center = new Vector3(0, 1.05f, 0); cc.stepOffset = 0.4f;
        player.AddComponent<Health>();
        player.AddComponent<PlayerController>();

        // ---------------- Camera
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.2f, 0.1f, 0.08f);
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 600f;
        camGo.AddComponent<AudioListener>();
        cam.allowHDR = true;
        SetupPostFX(camGo);
        var tpc = camGo.AddComponent<ThirdPersonCamera>();
        tpc.target = player.transform;
        camGo.transform.position = new Vector3(0, 3, -11);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        PlayerSettings.productName = "Blade of Ash";
        PlayerSettings.companyName = "Ashborn Studio";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        QualitySettings.shadowDistance = 70f;
        QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        QualitySettings.shadowCascades = 4;
        QualitySettings.antiAliasing = 0; // SMAA in the post stack instead

        AssetDatabase.SaveAssets();
        Debug.Log("[BladeOfAsh] Scene built: " + ScenePath);
    }

    [MenuItem("Blade of Ash/Build macOS App")]
    public static void BuildMac()
    {
        Build();
        Directory.CreateDirectory("Builds");
        // Universal binary: runs on both Intel and Apple Silicon Macs.
        EditorUserBuildSettings.SetPlatformSettings("Standalone", "OSXUniversal", "Architecture", "x64ARM64");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/macOS/BladeOfAsh.app",
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.None
        });
        Debug.Log("[BladeOfAsh] Build result: " + report.summary.result + " size=" + report.summary.totalSize);
        if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    [MenuItem("Blade of Ash/Build Windows App")]
    public static void BuildWindows()
    {
        Build();
        Directory.CreateDirectory("Builds/Windows");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/Windows/BladeOfAsh.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        Debug.Log("[BladeOfAsh] Windows build result: " + report.summary.result + " size=" + report.summary.totalSize);
        if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    // ---------------- Film look: bloom, ACES tonemapping, grading, AO, vignette, grain
    static void SetupPostFX(GameObject camGo)
    {
        var res = AssetDatabase.LoadAssetAtPath<PostProcessResources>("Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset");
        if (res == null) { Debug.LogWarning("[BladeOfAsh] PostProcessResources not found - skipping post FX"); return; }
        var layer = camGo.AddComponent<PostProcessLayer>();
        layer.Init(res);
        layer.volumeTrigger = camGo.transform;
        layer.volumeLayer = ~0;
        layer.antialiasingMode = PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing;

        if (!AssetDatabase.IsValidFolder("Assets/Settings")) AssetDatabase.CreateFolder("Assets", "Settings");
        const string path = "Assets/Settings/PostFX.asset";
        AssetDatabase.DeleteAsset(path);
        var profile = ScriptableObject.CreateInstance<PostProcessProfile>();
        AssetDatabase.CreateAsset(profile, path);

        var bloom = Add<Bloom>(profile);
        bloom.intensity.Override(0.9f); bloom.threshold.Override(1.2f); bloom.softKnee.Override(0.55f); bloom.diffusion.Override(8f);
        var cg = Add<ColorGrading>(profile);
        cg.gradingMode.Override(GradingMode.HighDefinitionRange);
        cg.tonemapper.Override(Tonemapper.ACES);
        cg.postExposure.Override(0.4f);
        cg.contrast.Override(8f);
        cg.saturation.Override(-4f);
        cg.temperature.Override(3f);
        cg.gamma.Override(new Vector4(1f, 1f, 1f, 0.04f));
        var ao = Add<AmbientOcclusion>(profile);
        ao.mode.Override(AmbientOcclusionMode.MultiScaleVolumetricObscurance);
        ao.intensity.Override(0.9f); ao.thicknessModifier.Override(1.4f);
        var vig = Add<Vignette>(profile);
        vig.intensity.Override(0.2f); vig.smoothness.Override(0.45f); vig.roundness.Override(0.9f);
        var grain = Add<Grain>(profile);
        grain.intensity.Override(0.05f); grain.size.Override(0.7f); grain.colored.Override(false);
        var ca = Add<ChromaticAberration>(profile);
        ca.intensity.Override(0.06f);
        AssetDatabase.SaveAssets();

        var volGo = new GameObject("PostFX Volume");
        var vol = volGo.AddComponent<PostProcessVolume>();
        vol.isGlobal = true;
        vol.priority = 1f;
        vol.sharedProfile = profile;
    }

    static T Add<T>(PostProcessProfile profile) where T : PostProcessEffectSettings
    {
        var s = profile.AddSettings<T>();
        s.enabled.Override(true);
        s.name = typeof(T).Name;
        s.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
        AssetDatabase.AddObjectToAsset(s, profile);
        return s;
    }

    // ---------------- Optional realistic heroes (Mixamo etc.)
    // Assets/Models/Kael|Ysra|Gorrun/Character.fbx + Idle.fbx, Run.fbx, Attack1.fbx ... (see README in that folder)
    static readonly string[] OneShots = { "Attack1", "Attack2", "Attack3", "Heavy", "Spin", "Dodge", "Hit", "Death", "Throw", "Ult", "Execute" };

    static void SetupHeroModels(GameAssets a)
    {
        string[] names = { "Kael", "Ysra", "Gorrun" };
        a.heroModels = new GameObject[3];
        a.heroControllers = new RuntimeAnimatorController[3];
        for (int i = 0; i < 3; i++)
        {
            string dir = "Assets/Models/" + names[i];
            if (File.Exists(dir + "/Character.fbx")) PrepareCharacterMaterials(dir);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "/Character.fbx");
            var idle = Clip(dir, "Idle");
            var run = Clip(dir, "Run");
            if (model == null || idle == null) continue;

            string cpath = dir + "/" + names[i] + ".controller";
            AssetDatabase.DeleteAsset(cpath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(cpath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var sm = ctrl.layers[0].stateMachine;

            var loco = ctrl.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendParameter = "Speed";
            tree.AddChild(idle, 0f);
            if (run != null) tree.AddChild(run, 0.55f);
            var sprint = Clip(dir, "Sprint");
            tree.AddChild(sprint != null ? sprint : (run != null ? run : idle), 1f);
            sm.defaultState = loco;

            var block = Clip(dir, "Block");
            if (block != null) { var st = sm.AddState("Block"); st.motion = block; }

            foreach (var n in OneShots)
            {
                var c = Clip(dir, n);
                if (c == null) continue;
                var st = sm.AddState(n);
                st.motion = c;
                st.speed = n.StartsWith("Attack") ? 1.35f : n == "Dodge" ? 1.4f : 1.1f;
                if (n == "Death") continue;
                var tr = st.AddTransition(loco);
                tr.hasExitTime = true; tr.exitTime = 0.85f; tr.duration = 0.15f;
            }
            a.heroModels[i] = model;
            a.heroControllers[i] = ctrl;
            Debug.Log($"[BladeOfAsh] Hero model wired: {names[i]}");
        }
    }

    // ---------------- Realistic enemies: Assets/Models/Enemies/<Kind>/Character.fbx, shared clips in Enemies/Anims
    static void SetupEnemyModels(GameAssets a)
    {
        const string E = "Assets/Models/Enemies", AN = E + "/Anims", K = "Assets/Models/Kael";
        // kind, idle, run, attack, slam, cast, death   (clip paths as "dir|name")
        string[][] sets =
        {
            new[] { "Grunt",   AN+"|ZIdle", AN+"|ZRun",    AN+"|ZSwipe",  AN+"|ZOverhead", AN+"|ZSwipe", AN+"|Death" },
            new[] { "Brute",   AN+"|MIdle", AN+"|MRun",    AN+"|MSwipe",  AN+"|MJump",     AN+"|Roar",   AN+"|MDeath" },
            new[] { "Caster",  AN+"|MIdle", AN+"|FastRun", AN+"|Cast",    AN+"|Cast2",     AN+"|Cast",   AN+"|Death" },
            new[] { "Stalker", AN+"|ZIdle", AN+"|FastRun", AN+"|ZSwipe",  AN+"|ZOverhead", AN+"|ZSwipe", AN+"|Death" },
            new[] { "Boss0",   AN+"|MIdle", AN+"|MRun",    K+"|Attack2",  K+"|Heavy",      AN+"|Roar",   AN+"|MDeath" },
            new[] { "Boss1",   AN+"|MIdle", AN+"|FastRun", K+"|Attack1",  AN+"|Cast2",     AN+"|Cast",   AN+"|Death" },
            new[] { "Boss2",   AN+"|MIdle", AN+"|MRun",    K+"|Attack3",  K+"|Heavy",      AN+"|Cast2",  AN+"|MDeath" },
            new[] { "Boss3",   K+"|Idle",   K+"|Run",      K+"|Attack1",  K+"|Heavy",      AN+"|Cast",   K+"|Death" },   // Morvain
            new[] { "Boss4",   K+"|Idle",   K+"|Run",      K+"|Attack3",  K+"|Heavy",      AN+"|Cast2",  K+"|Death" },   // Aurelion
        };
        a.enemyModels = new GameObject[sets.Length];
        a.enemyControllers = new RuntimeAnimatorController[sets.Length];
        AnimationClip C(string spec) { var p = spec.Split('|'); return Clip(p[0], p[1]); }
        for (int i = 0; i < sets.Length; i++)
        {
            var s = sets[i];
            string dir = E + "/" + s[0];
            if (!File.Exists(dir + "/Character.fbx")) continue;
            PrepareCharacterMaterials(dir);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "/Character.fbx");
            var idle = C(s[1]);
            if (model == null || idle == null) continue;
            string cpath = dir + "/" + s[0] + ".controller";
            AssetDatabase.DeleteAsset(cpath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(cpath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var sm = ctrl.layers[0].stateMachine;
            var loco = ctrl.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendParameter = "Speed";
            tree.AddChild(idle, 0f);
            var run = C(s[2]);
            tree.AddChild(run != null ? run : idle, 1f);
            sm.defaultState = loco;
            void Add(string state, AnimationClip clip, bool backToLoco)
            {
                if (clip == null) return;
                var st = sm.AddState(state); st.motion = clip;
                if (!backToLoco) return;
                var tr = st.AddTransition(loco); tr.hasExitTime = true; tr.exitTime = 0.9f; tr.duration = 0.2f;
            }
            Add("Attack", C(s[3]), true);
            Add("Slam", C(s[4]), true);
            Add("Cast", C(s[5]), true);
            Add("Death", C(s[6]), false);
            Add("Hit", C(AN + "|Hit"), true);
            Add("Stunned", C(AN + "|Dizzy"), false);
            Add("Roar", C(AN + "|Roar"), true);
            a.enemyModels[i] = model;
            a.enemyControllers[i] = ctrl;
            Debug.Log($"[BladeOfAsh] Enemy model wired: {s[0]}");
        }
    }

    // Mixamo FBX: pull the embedded textures + materials out so they can be fixed (otherwise the
    // character can render white/flat), mark normal maps, and tame over-shiny "plastic" smoothness.
    static void PrepareCharacterMaterials(string dir)
    {
        string fbx = dir + "/Character.fbx";
        var mi = AssetImporter.GetAtPath(fbx) as ModelImporter;
        if (mi == null) return;
        string texDir = dir + "/Textures", matDir = dir + "/Materials";
        if (!AssetDatabase.IsValidFolder(texDir))
        {
            AssetDatabase.CreateFolder(dir, "Textures");
            mi.ExtractTextures(texDir);
            AssetDatabase.Refresh();
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { texDir }))
        {
            var tp = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(tp) as TextureImporter;
            if (ti == null) continue;
            string n = Path.GetFileNameWithoutExtension(tp).ToLower();
            bool normal = n.Contains("normal") || n.EndsWith("_n") || n.Contains("nrm");
            if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
        }
        if (!AssetDatabase.IsValidFolder(matDir))
        {
            AssetDatabase.CreateFolder(dir, "Materials");
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>().ToArray())
                AssetDatabase.ExtractAsset(m, $"{matDir}/{m.name}.mat");
            AssetDatabase.WriteImportSettingsIfDirty(fbx);
            AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate);
        }
        var std = Shader.Find("Standard");
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { matDir }))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (m == null) continue;
            if (m.shader == null || m.shader.name.Contains("Unlit") || m.shader.name.Contains("Legacy")) m.shader = std;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", Mathf.Clamp(m.GetFloat("_Glossiness"), 0.2f, 0.4f));
            if (m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null) m.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(m);
        }
        AssetDatabase.SaveAssets();
    }

    // Soft procedural textures for haze and light shafts (saved as PNG so they ship with the build).
    static Material SoftMat(string name, string shader, bool shaft)
    {
        string texPath = $"{MatDir}/{name}Tex.png";
        if (!File.Exists(texPath))
        {
            int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f, a;
                    if (shaft) a = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(u)), 2.2f) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((v + 1f) * 1.5f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - v) * 0.8f));
                    else { float d = Mathf.Sqrt(u * u + v * v); a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.8f) * (0.75f + 0.25f * Mathf.PerlinNoise(x * 0.08f, y * 0.08f)); }
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            File.WriteAllBytes(texPath, t.EncodeToPNG());
            AssetDatabase.ImportAsset(texPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
            ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true;
            ti.SaveAndReimport();
        }
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.shader = Shader.Find(shader);
        m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
        EditorUtility.SetDirty(m);
        return m;
    }

    // Material using one of our own shaders (instanced, so hundreds of trees stay cheap).
    static Material ShaderMat(string name, string shader, Texture2D tex)
    {
        string path = $"{MatDir}/{name}.mat";
        var sh = Shader.Find(shader);
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        m.shader = sh; m.mainTexture = tex; m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material BarkMat()
    {
        var (alb, nrm) = TextureForge.Get(TextureForge.Kind.Bark);
        var m = Mat("TreeBark", new Color(0.62f, 0.5f, 0.4f), 0f, 0.12f);
        m.mainTexture = alb; m.mainTextureScale = new Vector2(2f, 1f);
        m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP");
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material WaterMat()
    {
        var (_, nrm) = TextureForge.Get(TextureForge.Kind.Water);
        var m = Mat("Water", new Color(0.12f, 0.3f, 0.33f), 0.1f, 0.93f);
        m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 1.2f); m.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material SkyMat()
    {
        string path = $"{MatDir}/Sky.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("BladeOfAsh/Sky");
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        m.shader = sh;
        m.SetTexture("_CloudTex", TextureForge.Get(TextureForge.Kind.Cloud).albedo);
        EditorUtility.SetDirty(m);
        return m;
    }

    static AnimationClip Clip(string dir, string name)
    {
        var path = $"{dir}/{name}.fbx";
        if (!File.Exists(path)) return null;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is AnimationClip c && !c.name.StartsWith("__preview__")) return c;
        return null;
    }

    // Realm surface material: Standard shader with a generated albedo/normal set (see TextureForge).
    // Meshes get world-scaled UVs baked at runtime by WorldUV, so `metresPerTile` is recorded in
    // GameAssets.worldTiling rather than in the material. UV1 drives a low-contrast macro tint (detail map).
    static readonly System.Collections.Generic.List<(Material, float)> worldMats = new System.Collections.Generic.List<(Material, float)>();

    static Material TriMat(string name, Color c, float smooth, TextureForge.Kind kind, float metresPerTile, float bump, float metallic = 0f)
    {
        var (alb, nrm) = TextureForge.Get(kind);
        var (macro, _) = TextureForge.Get(TextureForge.Kind.Macro);
        var m = Mat(name, c, metallic, smooth);
        m.shader = Shader.Find("Standard");
        m.mainTexture = alb;
        m.mainTextureScale = Vector2.one;
        m.SetFloat("_SmoothnessTextureChannel", 1f);               // smoothness from albedo alpha
        m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
        m.SetFloat("_GlossMapScale", smooth);
        m.SetTexture("_BumpMap", nrm);
        m.SetFloat("_BumpScale", bump);
        m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_DetailAlbedoMap", macro);
        m.SetFloat("_UVSec", 1f);
        m.EnableKeyword("_DETAIL_MULX2");
        EditorUtility.SetDirty(m);
        worldMats.Add((m, metresPerTile));
        return m;
    }

    // Brushed metal for weapon blades (UV-mapped weapon meshes run U along the blade).
    static Material SteelMat(string name, Color c, float smooth)
    {
        var (alb, nrm) = TextureForge.Get(TextureForge.Kind.Brushed);
        var m = Mat(name, c, 1f, smooth);
        m.mainTexture = alb;
        m.SetTexture("_MetallicGlossMap", alb); // alpha = smoothness mask
        m.EnableKeyword("_METALLICGLOSSMAP");
        m.SetFloat("_GlossMapScale", smooth);
        m.SetTexture("_BumpMap", nrm);
        m.SetFloat("_BumpScale", 0.6f);
        m.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------------- helpers
    static Material Mat(string name, Color c, float metallic, float smooth, Color? emission = null)
    {
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = m == null;
        if (isNew) m = new Material(Shader.Find("Standard"));
        m.color = c;
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Glossiness", smooth);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
        return m;
    }

    // Unlit, vertex-coloured, alpha-blended material for trails, particles and telegraphs.
    static Material SpriteMat(string name, Color c)
    {
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = m == null;
        if (isNew) m = new Material(Shader.Find("Sprites/Default"));
        m.color = c;
        if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
        return m;
    }
}

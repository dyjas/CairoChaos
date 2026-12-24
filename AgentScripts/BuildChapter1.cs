using System.IO;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using LostPassenger.Audio;
using LostPassenger.Core;
using LostPassenger.Feel;
using LostPassenger.Gameplay;
using LostPassenger.Live;
using LostPassenger.Player;
using LostPassenger.UI;

public static class BuildChapter1
{
    private const string ScenePath = "Assets/Scenes/Chapter1_Frankfurt.unity";
    private const string MatFolder = "Assets/Materials";
    private const string DataFolder = "Assets/Data";
    private const string ConfigPath = "Assets/Data/Chapter1Config.asset";
    private const string ProfilePath = "Assets/Settings/Chapter1VolumeProfile.asset";
    private const string SolidSpritePath = "Assets/Data/SolidUI.png";

    private static Material mFloor, mLane, mCarpet, mWall, mTrim, mGlass, mTarmac;
    private static Material mPeterShirt, mPeterShade, mPeterSkin, mPeterHair, mPeterPants, mPeterPack, mPeterShoe;
    private static Material mTeal, mTealGlow, mTan, mPlant, mOrange, mRed, mGold, mLightText, mShadow;
    private static Material mLugBlue, mLugYellow, mLugPlum, mPlaneWhite, mPlaneBlue;
    private static Sprite solidSprite;
    private static TMP_FontAsset tmpFont;

    public static string All()
    {
        EnsureFolders();
        tmpFont = TMP_Settings.defaultFontAsset;
        if (tmpFont == null)
            throw new System.Exception("TMP defaultFontAsset is null. Import TMP Essentials first.");

        solidSprite = EnsureSolidSprite();
        CreateMaterials();
        var config = CreateOrLoadConfig();
        var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Lighting, skybox, fog & global volume
        SetupAtmosphereAndLighting();
        var mainCam = SetupMainCamera();

        // Environment
        var envRoot = new GameObject("Environment_Frankfurt");
        BuildTerminalShell(envRoot.transform);
        BuildBathroomAlcove(envRoot.transform);
        BuildBoardingGate(envRoot.transform, out Transform gateTriggerTransform);
        BuildPropsAndSigns(envRoot.transform);
        BuildExteriorPlane(envRoot.transform);
        BuildHazards(envRoot.transform);

        // Peter Rubclub
        var peterRoot = BuildPeter(inputAsset, out PeterController peterCtrl, out PeterMotion peterMotion);

        // Cinemachine Rigs
        var camAnchorGO = new GameObject("CameraFollowAnchor");
        var camAnchor = camAnchorGO.AddComponent<CameraFollowAnchor>();
        camAnchor.target = peterRoot.transform;
        camAnchor.offset = new Vector3(0f, 1.35f, 0f);
        camAnchor.lateralFollow = 0.55f;
        camAnchorGO.transform.position = peterRoot.transform.position + camAnchor.offset;

        var titlePivot = new GameObject("TitleOrbitPivot");
        titlePivot.transform.position = new Vector3(0f, 1.5f, 2.5f);

        var titleCamGO = new GameObject("TitleCam");
        titleCamGO.transform.SetParent(titlePivot.transform, false);
        titleCamGO.transform.localPosition = new Vector3(-4.2f, 2.4f, -6.5f);
        titleCamGO.transform.LookAt(new Vector3(0.2f, 1.5f, 6.0f));
        var titleVcam = titleCamGO.AddComponent<CinemachineCamera>();
        titleVcam.Priority = 20;
        var titleLens = titleVcam.Lens;
        titleLens.FieldOfView = 52f;
        titleVcam.Lens = titleLens;

        var gameplayCamGO = new GameObject("GameplayCam");
        var gameplayVcam = gameplayCamGO.AddComponent<CinemachineCamera>();
        gameplayVcam.Priority = 5;
        gameplayVcam.Follow = camAnchorGO.transform;
        gameplayVcam.LookAt = null;
        var gpLens = gameplayVcam.Lens;
        gpLens.FieldOfView = 56f;
        gameplayVcam.Lens = gpLens;
        gameplayCamGO.transform.position = new Vector3(0.35f, 3.85f, -5.8f);
        gameplayCamGO.transform.rotation = Quaternion.Euler(14f, 0f, 0f);

        var tpf = gameplayCamGO.AddComponent<CinemachineThirdPersonFollow>();
        tpf.CameraDistance = 5.6f;
        tpf.ShoulderOffset = new Vector3(0.35f, 1.55f, 0f);
        tpf.VerticalArmLength = 0.35f;
        tpf.CameraSide = 0.5f;
        tpf.Damping = new Vector3(0.5f, 0.45f, 0.5f);
        // No deoccluder indoors (prevents collapse against walls/ceiling)

        // Systems
        var systemsRoot = new GameObject("Systems");
        var loop = systemsRoot.AddComponent<GameLoop>();
        loop.config = config;
        loop.peterTransform = peterRoot.transform;
        loop.gateTransform = gateTriggerTransform;

        var audio = systemsRoot.AddComponent<ProceduralAudio>();
        var live = systemsRoot.AddComponent<LostPassengerLive>();

        var feel = systemsRoot.AddComponent<FeelDirector>();
        var impulse = systemsRoot.AddComponent<CinemachineImpulseSource>();
        impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
        impulse.ImpulseDefinition.ImpulseDuration = 0.22f;
        feel.impulseSource = impulse;
        feel.peterMotion = peterMotion;
        feel.burstParticles = BuildParticleSystem(systemsRoot.transform);

        var bootstrap = systemsRoot.AddComponent<ChapterBootstrap>();
        bootstrap.gameLoop = loop;
        bootstrap.peterController = peterCtrl;
        bootstrap.inputActions = inputAsset;
        bootstrap.titleCamera = titleVcam;
        bootstrap.gameplayCamera = gameplayVcam;
        bootstrap.titleOrbitPivot = titlePivot.transform;

        // UI Shell (ScreenSpace-Camera Canvas so it shows in every capture path!)
        BuildUI(mainCam, loop, peterCtrl, feel);

        // EventSystem (Input System UI module)
        var esGO = new GameObject("EventSystem");
        esGO.AddComponent<EventSystem>();
        esGO.AddComponent<InputSystemUIInputModule>();

        // Orientation & build settings
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true),
            new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", false)
        };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return "Built Chapter1_Frankfurt cleanly at " + ScenePath;
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(MatFolder)) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(DataFolder)) AssetDatabase.CreateFolder("Assets", "Data");
    }

    private static Sprite EnsureSolidSprite()
    {
        if (!File.Exists(SolidSpritePath))
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var cols = new Color[16];
            for (int i = 0; i < cols.Length; i++) cols[i] = new Color(1f, 1f, 1f, 1f);
            tex.SetPixels(cols);
            tex.Apply();
            File.WriteAllBytes(SolidSpritePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(SolidSpritePath);
        }
        var imp = (TextureImporter)AssetImporter.GetAtPath(SolidSpritePath);
        if (imp != null && imp.textureType != TextureImporterType.Sprite)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spritePixelsPerUnit = 100f;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(SolidSpritePath);
    }

    private static Material MakeLit(string name, Color color, float smoothness = 0.25f, float metallic = 0f, Color? emission = null)
    {
        string path = $"{MatFolder}/Mat_{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new System.Exception("URP Lit shader missing!");
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Palette.Clear);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void CreateMaterials()
    {
        mFloor = MakeLit("Floor", Palette.FloorTile, 0.35f);
        mLane = MakeLit("FloorLane", Palette.FloorLane, 0.4f);
        mCarpet = MakeLit("Carpet", Palette.FloorCarpet, 0.08f);
        mWall = MakeLit("Wall", Palette.WallPanel, 0.18f);
        mTrim = MakeLit("Trim", Palette.Trim, 0.3f, 0.2f);
        mGlass = MakeLit("Glass", Palette.WithAlpha(Palette.GlassTint, 0.38f), 0.85f);
        mGlass.SetFloat("_Surface", 1f);
        mGlass.SetFloat("_Blend", 0f);
        mGlass.renderQueue = 3000;
        mGlass.SetInt("_ZWrite", 0);
        mGlass.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mGlass.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mTarmac = MakeLit("Tarmac", Palette.Tarmac, 0.1f);

        mPeterShirt = MakeLit("PeterShirt", Palette.PeterShirt, 0.2f);
        mPeterShade = MakeLit("PeterShirtShade", Palette.PeterShirtShade, 0.2f);
        mPeterSkin = MakeLit("PeterSkin", Palette.PeterSkin, 0.18f);
        mPeterHair = MakeLit("PeterHair", Palette.PeterHair, 0.15f);
        mPeterPants = MakeLit("PeterPants", Palette.PeterPants, 0.15f);
        mPeterPack = MakeLit("PeterPack", Palette.PeterBackpack, 0.22f);
        mPeterShoe = MakeLit("PeterShoe", Palette.PeterShoe, 0.25f);

        mTeal = MakeLit("Teal", Palette.PropTeal, 0.3f);
        mTealGlow = MakeLit("TealGlow", Palette.PropTealLight, 0.4f, 0f, Palette.PropTealLight * 1.4f);
        mTan = MakeLit("Tan", Palette.PropTan, 0.2f);
        mPlant = MakeLit("Plant", Palette.PropPlant, 0.15f);
        mOrange = MakeLit("Orange", Palette.HazardOrange, 0.35f, 0f, Palette.HazardOrange * 0.45f);
        mRed = MakeLit("Red", Palette.HazardRed, 0.3f);
        mGold = MakeLit("Gold", Palette.AccentGold, 0.5f, 0.15f, Palette.AccentGold * 0.9f);
        mLightText = MakeLit("LightPanel", Palette.LightText, 0.3f, 0f, Palette.KeySun * 0.5f);
        mShadow = MakeLit("ShadowDark", Palette.ShadowDark, 0.25f);

        mLugBlue = MakeLit("LugBlue", Palette.LuggageBlue, 0.45f);
        mLugYellow = MakeLit("LugYellow", Palette.LuggageYellow, 0.45f);
        mLugPlum = MakeLit("LugPlum", Palette.LuggagePlum, 0.45f);
        mPlaneWhite = MakeLit("PlaneWhite", Palette.PlaneWhite, 0.55f);
        mPlaneBlue = MakeLit("PlaneBlue", Palette.PlaneBlue, 0.45f);
    }

    private static ChapterConfig CreateOrLoadConfig()
    {
        var cfg = AssetDatabase.LoadAssetAtPath<ChapterConfig>(ConfigPath);
        if (cfg == null)
        {
            cfg = ScriptableObject.CreateInstance<ChapterConfig>();
            AssetDatabase.CreateAsset(cfg, ConfigPath);
        }
        cfg.boardingTimeSeconds = 32f;
        cfg.startingBladder = 30f;
        cfg.bladderFillPerSecond = 4.6f;
        cfg.walkSpeed = 4.6f;
        cfg.sprintSpeed = 7.0f;
        EditorUtility.SetDirty(cfg);
        return cfg;
    }

    private static void SetupAtmosphereAndLighting()
    {
        // Palette-tinted procedural skybox
        string skyPath = $"{MatFolder}/Mat_Sky.mat";
        var skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        var skyShader = Shader.Find("Skybox/Procedural");
        if (skyMat == null)
        {
            skyMat = new Material(skyShader);
            AssetDatabase.CreateAsset(skyMat, skyPath);
        }
        skyMat.shader = skyShader;
        skyMat.SetColor("_SkyTint", Palette.SkyMorning);
        skyMat.SetColor("_GroundColor", Palette.GroundBounce);
        skyMat.SetFloat("_Exposure", 1.1f);
        skyMat.SetFloat("_AtmosphereThickness", 0.85f);
        EditorUtility.SetDirty(skyMat);
        RenderSettings.skybox = skyMat;

        // Gradient ambient
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Palette.SkyMorning;
        RenderSettings.ambientEquatorColor = Palette.FloorTile;
        RenderSettings.ambientGroundColor = Palette.GroundBounce;

        // Subtle palette fog
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Palette.FogTint;
        RenderSettings.fogStartDistance = 28f;
        RenderSettings.fogEndDistance = 105f;

        // Warm morning key sun angled across terminal windows
        var sunGO = new GameObject("Directional Light (Key Sun)");
        var sun = sunGO.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = Palette.KeySun;
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        sunGO.transform.rotation = Quaternion.Euler(42f, -55f, 0f);
        RenderSettings.sun = sun;

        // Global Volume profile with saved sub-assets
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (profile != null) AssetDatabase.DeleteAsset(ProfilePath);
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, ProfilePath);

        var tm = profile.Add<Tonemapping>(true);
        tm.mode.value = TonemappingMode.ACES;
        AssetDatabase.AddObjectToAsset(tm, profile);

        var bl = profile.Add<Bloom>(true);
        bl.intensity.value = 0.3f;
        bl.threshold.value = 1.1f;
        bl.scatter.value = 0.65f;
        AssetDatabase.AddObjectToAsset(bl, profile);

        var vg = profile.Add<Vignette>(true);
        vg.intensity.value = 0.22f;
        vg.smoothness.value = 0.4f;
        AssetDatabase.AddObjectToAsset(vg, profile);

        var ca = profile.Add<ColorAdjustments>(true);
        ca.saturation.value = 8f;
        ca.contrast.value = 6f;
        AssetDatabase.AddObjectToAsset(ca, profile);

        EditorUtility.SetDirty(profile);

        var volGO = new GameObject("Global Volume");
        var vol = volGO.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = profile;
    }

    private static Camera SetupMainCamera()
    {
        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.nearClipPlane = 0.25f;
        cam.farClipPlane = 200f;
        cam.fieldOfView = 56f;
        cam.backgroundColor = Palette.SkyMorning;
        camGO.AddComponent<AudioListener>();
        var uacd = camGO.AddComponent<UniversalAdditionalCameraData>();
        uacd.renderPostProcessing = true;
        uacd.volumeLayerMask = 1;
        camGO.AddComponent<CinemachineBrain>();
        camGO.AddComponent<CinemachineImpulseListener>();
        return cam;
    }

    private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static GameObject Sphere(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static void MakeWorldSign(string name, Transform parent, Vector3 pos, Quaternion rot, string text, Color color, float size, Vector2 rect)
    {
        var go = new GameObject(name, typeof(TextMeshPro));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        var tmp = go.GetComponent<TextMeshPro>();
        tmp.font = tmpFont;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.rectTransform.sizeDelta = rect;
    }

    private static void BuildTerminalShell(Transform parent)
    {
        // Main terrazzo floor
        Box("Floor", parent, new Vector3(0f, -0.25f, 22f), new Vector3(14.5f, 0.5f, 58f), mFloor);
        // Center guidance lane stripe
        Box("CenterLane", parent, new Vector3(0f, 0.01f, 22f), new Vector3(3.4f, 0.02f, 50f), mLane, false);
        // Boarding carpet near gate
        Box("GateCarpet", parent, new Vector3(0f, 0.015f, 42f), new Vector3(13.2f, 0.03f, 8f), mCarpet, false);

        // Back wall behind start
        Box("BackWall", parent, new Vector3(0f, 4f, -7f), new Vector3(15f, 8.5f, 0.6f), mWall);
        Box("BackBaseboard", parent, new Vector3(0f, 0.2f, -6.65f), new Vector3(14.6f, 0.4f, 0.15f), mTrim, false);

        // Left wall split around the WC alcove doorway (z = 17.5 .. 22.5)
        Box("LeftWallFront", parent, new Vector3(-7.25f, 4f, 5.25f), new Vector3(0.5f, 8.5f, 24.5f), mWall);
        Box("LeftWallBack", parent, new Vector3(-7.25f, 4f, 36.75f), new Vector3(0.5f, 8.5f, 28.5f), mWall);
        Box("LeftWallHeaderWC", parent, new Vector3(-7.25f, 6.2f, 20f), new Vector3(0.5f, 4.0f, 5.0f), mWall);
        Box("LeftTrimFront", parent, new Vector3(-6.95f, 0.22f, 5.25f), new Vector3(0.15f, 0.44f, 24.5f), mTrim, false);
        Box("LeftTrimBack", parent, new Vector3(-6.95f, 0.22f, 36.75f), new Vector3(0.15f, 0.44f, 28.5f), mTrim, false);

        // Right window wall with structural mullions & glass overlooking the tarmac
        Box("RightLowWall", parent, new Vector3(7.25f, 0.55f, 22f), new Vector3(0.5f, 1.1f, 58f), mTrim);
        Box("RightTopBeam", parent, new Vector3(7.25f, 7.6f, 22f), new Vector3(0.6f, 1.2f, 58f), mTrim);
        for (float z = -5f; z <= 49f; z += 6f)
        {
            Box($"Mullion_{z}", parent, new Vector3(7.25f, 4.1f, z), new Vector3(0.35f, 6.2f, 0.35f), mTrim, false);
        }
        Box("WindowGlass", parent, new Vector3(7.3f, 4.1f, 22f), new Vector3(0.08f, 5.9f, 56f), mGlass, false);

        // Far end wall behind gate
        Box("FarWall", parent, new Vector3(0f, 4f, 51f), new Vector3(15f, 8.5f, 0.6f), mWall);

        // Overhead ceiling trusses + skylight panels (leaves light open cleanly)
        for (float z = -2f; z <= 46f; z += 8f)
        {
            Box($"RoofBeam_{z}", parent, new Vector3(0f, 7.9f, z), new Vector3(15.2f, 0.45f, 0.55f), mTrim, false);
            Box($"LightStrip_{z}", parent, new Vector3(0f, 7.62f, z), new Vector3(6.5f, 0.12f, 0.38f), mLightText, false);
        }

        // Exterior tarmac so outside view looks grounded
        Box("Tarmac", parent, new Vector3(24f, -0.5f, 26f), new Vector3(36f, 0.5f, 75f), mTarmac, false);
        Box("RunwayStripe", parent, new Vector3(18f, -0.24f, 26f), new Vector3(0.5f, 0.04f, 65f), mGold, false);
    }

    private static void BuildBathroomAlcove(Transform parent)
    {
        var wc = new GameObject("WC_Alcove");
        wc.transform.SetParent(parent, false);
        wc.transform.localPosition = new Vector3(-9.5f, 0f, 20f);

        Box("WCFloor", wc.transform, new Vector3(0f, -0.24f, 0f), new Vector3(5.2f, 0.5f, 5.6f), mTeal);
        Box("WCBack", wc.transform, new Vector3(-2.6f, 2.2f, 0f), new Vector3(0.3f, 4.4f, 5.6f), mWall);
        Box("WCSideA", wc.transform, new Vector3(0f, 2.2f, -2.7f), new Vector3(5.4f, 4.4f, 0.3f), mWall);
        Box("WCSideB", wc.transform, new Vector3(0f, 2.2f, 2.7f), new Vector3(5.4f, 4.4f, 0.3f), mWall);

        // Two stall dividers
        Box("StallWall", wc.transform, new Vector3(-1.3f, 1.0f, 0f), new Vector3(2.4f, 2.0f, 0.15f), mLane, false);
        // Glowing sign over doorway
        Box("WCSignFrame", wc.transform, new Vector3(2.4f, 4.2f, 0f), new Vector3(0.28f, 1.0f, 3.8f), mTealGlow, false);
        MakeWorldSign("WCSignText", wc.transform, new Vector3(2.62f, 4.2f, 0f), Quaternion.Euler(0f, -90f, 0f),
            "WC / TOILET", Palette.ShadowDark, 6.2f, new Vector2(4.2f, 1.2f));
        // Floor arrow pointing into WC
        Box("WCFloorGuide", wc.transform, new Vector3(3.4f, 0.02f, 0f), new Vector3(1.8f, 0.03f, 2.8f), mTealGlow, false);

        // Trigger zone
        var triggerGO = new GameObject("BathroomTrigger");
        triggerGO.transform.SetParent(wc.transform, false);
        triggerGO.transform.localPosition = new Vector3(0.3f, 1.0f, 0f);
        var col = triggerGO.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(4.0f, 2.2f, 4.2f);
        triggerGO.AddComponent<BathroomZone>();
    }

    private static void BuildBoardingGate(Transform parent, out Transform gateTriggerTransform)
    {
        var gate = new GameObject("Gate_B42_Cairo");
        gate.transform.SetParent(parent, false);
        gate.transform.localPosition = new Vector3(0f, 0f, 44f);

        Box("LeftPillar", gate.transform, new Vector3(-3.3f, 2.2f, 0f), new Vector3(0.75f, 4.4f, 0.75f), mTrim);
        Box("RightPillar", gate.transform, new Vector3(3.3f, 2.2f, 0f), new Vector3(0.75f, 4.4f, 0.75f), mTrim);
        Box("GateArch", gate.transform, new Vector3(0f, 4.6f, 0f), new Vector3(7.6f, 1.25f, 0.8f), mGold, false);
        Box("GateStrip", gate.transform, new Vector3(0f, 0.03f, 0f), new Vector3(5.8f, 0.04f, 1.6f), mGold, false);

        MakeWorldSign("GateTextFront", gate.transform, new Vector3(0f, 4.6f, -0.45f), Quaternion.identity,
            "GATE B42 -> CAIRO", Palette.ShadowDark, 6.2f, new Vector2(7.2f, 1.2f));
        MakeWorldSign("GateSubText", gate.transform, new Vector3(0f, 3.65f, -0.45f), Quaternion.identity,
            "FINAL CALL!", Palette.HazardOrange, 5.2f, new Vector2(5.2f, 0.9f));

        var trigGO = new GameObject("BoardingGateTrigger");
        trigGO.transform.SetParent(gate.transform, false);
        trigGO.transform.localPosition = new Vector3(0f, 1.2f, 0.2f);
        var col = trigGO.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(6.4f, 2.6f, 2.2f);
        trigGO.AddComponent<BoardingGateZone>();
        gateTriggerTransform = trigGO.transform;
    }

    private static void BuildPropsAndSigns(Transform parent)
    {
        var props = new GameObject("Props");
        props.transform.SetParent(parent, false);

        // Overhead Departure Board high above sightline, single clean line
        Box("BoardPostL", props.transform, new Vector3(-5.0f, 6.85f, 8.0f), new Vector3(0.18f, 2.2f, 0.18f), mTrim, false);
        Box("BoardPostR", props.transform, new Vector3(5.0f, 6.85f, 8.0f), new Vector3(0.18f, 2.2f, 0.18f), mTrim, false);
        Box("DepBoard", props.transform, new Vector3(0f, 5.95f, 8.0f), new Vector3(11.4f, 1.35f, 0.32f), mShadow, false);
        MakeWorldSign("DepBoardText", props.transform, new Vector3(0f, 5.95f, 7.80f), Quaternion.identity,
            "FRA -> CAI   |   GATE B42   |   LAST CALL", Palette.AccentGold, 3.7f, new Vector2(11.0f, 1.1f));

        // Cheeky USD Kiosk on the left (real story easter egg, properly supported & facing player!)
        Box("KioskBase", props.transform, new Vector3(-5.4f, 0.6f, 9f), new Vector3(2.4f, 1.2f, 3.2f), mTan);
        Box("KioskPillarL", props.transform, new Vector3(-4.4f, 1.8f, 7.65f), new Vector3(0.18f, 1.35f, 0.18f), mTrim, false);
        Box("KioskPillarR", props.transform, new Vector3(-4.4f, 1.8f, 10.35f), new Vector3(0.18f, 1.35f, 0.18f), mTrim, false);
        Box("KioskPillarBL", props.transform, new Vector3(-6.4f, 1.8f, 7.65f), new Vector3(0.18f, 1.35f, 0.18f), mTrim, false);
        Box("KioskPillarBR", props.transform, new Vector3(-6.4f, 1.8f, 10.35f), new Vector3(0.18f, 1.35f, 0.18f), mTrim, false);
        Box("KioskTop", props.transform, new Vector3(-5.4f, 2.55f, 9f), new Vector3(2.6f, 0.38f, 3.4f), mTrim, false);
        Box("KioskFascia", props.transform, new Vector3(-5.4f, 2.55f, 7.26f), new Vector3(2.45f, 0.62f, 0.12f), mShadow, false);
        MakeWorldSign("KioskSign", props.transform, new Vector3(-5.4f, 2.55f, 7.16f), Quaternion.identity,
            "NO USD!", Palette.HazardOrange, 4.0f, new Vector2(2.3f, 0.55f));

        // Terminal benches
        float[] benchZs = { 4f, 15f, 29f, 38f };
        foreach (float z in benchZs)
        {
            Box($"BenchSeat_{z}", props.transform, new Vector3(5.3f, 0.48f, z), new Vector3(1.1f, 0.15f, 3.4f), mTrim);
            Box($"BenchBack_{z}", props.transform, new Vector3(5.78f, 0.85f, z), new Vector3(0.14f, 0.7f, 3.4f), mTrim);
        }

        // Potted terminal plants
        Vector3[] plantPos =
        {
            new Vector3(-5.8f, 0f, 2f),
            new Vector3(5.6f, 0f, 10f),
            new Vector3(-5.8f, 0f, 27f),
            new Vector3(-5.8f, 0f, 40f),
            new Vector3(5.6f, 0f, 40f)
        };
        foreach (var p in plantPos)
        {
            Cyl("Pot", props.transform, p + Vector3.up * 0.4f, new Vector3(0.85f, 0.4f, 0.85f), mTan, true);
            Sphere("Foliage", props.transform, p + Vector3.up * 1.15f, new Vector3(1.05f, 1.25f, 1.05f), mPlant);
        }
    }

    private static void BuildExteriorPlane(Transform parent)
    {
        var plane = new GameObject("Plane_CairoExpress");
        plane.transform.SetParent(parent, false);
        plane.transform.localPosition = new Vector3(17.5f, 2.4f, 30f);
        plane.transform.localRotation = Quaternion.Euler(0f, -18f, 0f);

        Cyl("Fuselage", plane.transform, Vector3.zero, new Vector3(3.2f, 8.5f, 3.2f), mPlaneWhite).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Sphere("Nose", plane.transform, new Vector3(0f, 0f, 8.5f), new Vector3(3.15f, 3.0f, 4.2f), mPlaneWhite);
        Box("Cockpit", plane.transform, new Vector3(-0.3f, 0.65f, 8.3f), new Vector3(2.1f, 0.65f, 1.8f), mShadow, false);
        Box("Stripe", plane.transform, new Vector3(-1.55f, 0.2f, 0f), new Vector3(0.15f, 0.6f, 14f), mPlaneBlue, false);
        Box("Wings", plane.transform, new Vector3(0f, -0.35f, -0.5f), new Vector3(18f, 0.28f, 2.8f), mPlaneWhite, false);
        Box("TailFin", plane.transform, new Vector3(0f, 2.6f, -7.2f), new Vector3(0.35f, 3.6f, 2.6f), mPlaneBlue, false);
        Box("TailWing", plane.transform, new Vector3(0f, 0.6f, -7.2f), new Vector3(6.8f, 0.25f, 1.5f), mPlaneWhite, false);

        plane.AddComponent<PlaneAnimator>();
    }

    private static void BuildHazards(Transform parent)
    {
        var hz = new GameObject("Hazards");
        hz.transform.SetParent(parent, false);

        // 4 Rolling suitcases crossing lanes
        BuildSuitcase(hz.transform, "Suitcase_1", -5.2f, 5.2f, 12f, 3.1f, 0.0f, mLugBlue);
        BuildSuitcase(hz.transform, "Suitcase_2", -5.2f, 5.2f, 23.5f, 3.8f, 0.4f, mLugYellow);
        BuildSuitcase(hz.transform, "Suitcase_3", -5.2f, 5.2f, 31f, 4.2f, 0.7f, mLugPlum);
        BuildSuitcase(hz.transform, "Suitcase_4", -5.2f, 5.2f, 37.5f, 4.6f, 0.2f, mOrange);

        // 3 Wet floor slip zones
        BuildWetFloor(hz.transform, "WetFloor_1", new Vector3(2.2f, 0f, 16.5f));
        BuildWetFloor(hz.transform, "WetFloor_2", new Vector3(-2.3f, 0f, 27.5f));
        BuildWetFloor(hz.transform, "WetFloor_3", new Vector3(1.5f, 0f, 34.5f));
    }

    private static void BuildSuitcase(Transform parent, string name, float startX, float endX, float z, float speed, float phase, Material bodyMat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(0f, 0.65f, z);

        Box("CaseBody", go.transform, Vector3.zero, new Vector3(0.62f, 0.95f, 1.15f), bodyMat, false);
        Box("Handle", go.transform, new Vector3(0f, 0.68f, -0.25f), new Vector3(0.12f, 0.45f, 0.35f), mTrim, false);
        Box("Tag", go.transform, new Vector3(0.32f, 0.1f, 0.35f), new Vector3(0.06f, 0.22f, 0.14f), mGold, false);

        var col = go.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(0.9f, 1.1f, 1.35f);

        var haz = go.AddComponent<RollingSuitcaseHazard>();
        haz.startX = startX;
        haz.endX = endX;
        haz.speed = speed;
        haz.phaseOffset = phase;
    }

    private static void BuildWetFloor(Transform parent, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;

        Cyl("Puddle", go.transform, new Vector3(0f, 0.015f, 0f), new Vector3(2.8f, 0.015f, 2.4f), mGlass);
        Box("ConeBase", go.transform, new Vector3(1.1f, 0.08f, 0.9f), new Vector3(0.55f, 0.16f, 0.55f), mOrange, false);
        Cyl("ConeBody", go.transform, new Vector3(1.1f, 0.45f, 0.9f), new Vector3(0.34f, 0.35f, 0.34f), mOrange);
        Box("ConeStripe", go.transform, new Vector3(1.1f, 0.52f, 0.9f), new Vector3(0.38f, 0.12f, 0.38f), mLightText, false);

        var col = go.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.center = new Vector3(0f, 0.35f, 0f);
        col.size = new Vector3(2.4f, 0.8f, 2.2f);
        go.AddComponent<WetFloorHazard>();
    }

    private static GameObject BuildPeter(InputActionAsset inputAsset, out PeterController ctrl, out PeterMotion motion)
    {
        var root = new GameObject("PeterRubclub");
        root.transform.position = new Vector3(0f, 0.02f, 0f);

        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.78f;
        cc.radius = 0.38f;
        cc.center = new Vector3(0f, 0.9f, 0f);

        // Kinematic Rigidbody + trigger SphereCollider so triggers ALWAYS fire
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        var trig = root.AddComponent<SphereCollider>();
        trig.isTrigger = true;
        trig.radius = 0.46f;
        trig.center = new Vector3(0f, 0.85f, 0f);

        var visual = new GameObject("VisualRoot");
        visual.transform.SetParent(root.transform, false);

        var torsoPivot = new GameObject("TorsoPivot");
        torsoPivot.transform.SetParent(visual.transform, false);
        torsoPivot.transform.localPosition = new Vector3(0f, 0.88f, 0f);

        // Chunky hoodie torso (two-tone!)
        Sphere("HoodieBody", torsoPivot.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.68f, 0.78f, 0.52f), mPeterShirt);
        Box("HoodiePocket", torsoPivot.transform, new Vector3(0f, 0.02f, 0.23f), new Vector3(0.36f, 0.2f, 0.08f), mPeterShade, false);
        // Oversized tourist backpack (secondary motion!)
        var pack = Box("Backpack", torsoPivot.transform, new Vector3(0f, 0.22f, -0.34f), new Vector3(0.56f, 0.62f, 0.28f), mPeterPack, false);
        Box("PackPocket", pack.transform, new Vector3(0f, -0.15f, -0.45f), new Vector3(0.7f, 0.45f, 0.35f), mOrange, false);

        // Head + exaggerated silhouette hair + glasses + goofy nose
        var headPivot = new GameObject("HeadPivot");
        headPivot.transform.SetParent(torsoPivot.transform, false);
        headPivot.transform.localPosition = new Vector3(0f, 0.62f, 0.02f);

        Sphere("Head", headPivot.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.52f, 0.50f, 0.50f), mPeterSkin);
        Sphere("HairCap", headPivot.transform, new Vector3(0f, 0.34f, -0.04f), new Vector3(0.56f, 0.28f, 0.54f), mPeterHair);
        Sphere("HairTuft", headPivot.transform, new Vector3(0.06f, 0.45f, 0.14f), new Vector3(0.24f, 0.16f, 0.26f), mPeterHair)
            .transform.localRotation = Quaternion.Euler(22f, 15f, -10f);
        Sphere("Nose", headPivot.transform, new Vector3(0f, 0.16f, 0.27f), new Vector3(0.12f, 0.11f, 0.14f), mPeterSkin);
        // Glasses
        Box("GlassL", headPivot.transform, new Vector3(-0.12f, 0.22f, 0.24f), new Vector3(0.15f, 0.11f, 0.05f), mShadow, false);
        Box("GlassR", headPivot.transform, new Vector3(0.12f, 0.22f, 0.24f), new Vector3(0.15f, 0.11f, 0.05f), mShadow, false);
        Box("GlassBridge", headPivot.transform, new Vector3(0f, 0.22f, 0.24f), new Vector3(0.1f, 0.03f, 0.04f), mShadow, false);

        // Arms (pivoted at shoulders)
        var leftArmPivot = new GameObject("LeftArmPivot");
        leftArmPivot.transform.SetParent(torsoPivot.transform, false);
        leftArmPivot.transform.localPosition = new Vector3(-0.40f, 0.36f, 0f);
        Cyl("LeftSleeve", leftArmPivot.transform, new Vector3(0f, -0.22f, 0f), new Vector3(0.16f, 0.24f, 0.16f), mPeterShirt);
        Sphere("LeftHand", leftArmPivot.transform, new Vector3(0f, -0.46f, 0f), new Vector3(0.15f, 0.15f, 0.15f), mPeterSkin);

        var rightArmPivot = new GameObject("RightArmPivot");
        rightArmPivot.transform.SetParent(torsoPivot.transform, false);
        rightArmPivot.transform.localPosition = new Vector3(0.40f, 0.36f, 0f);
        Cyl("RightSleeve", rightArmPivot.transform, new Vector3(0f, -0.22f, 0f), new Vector3(0.16f, 0.24f, 0.16f), mPeterShirt);
        Sphere("RightHand", rightArmPivot.transform, new Vector3(0f, -0.46f, 0f), new Vector3(0.15f, 0.15f, 0.15f), mPeterSkin);
        // Peter holds his confused phone in right hand!
        Box("Phone", rightArmPivot.transform, new Vector3(0f, -0.48f, 0.12f), new Vector3(0.11f, 0.2f, 0.03f), mShadow, false);

        // Legs (pivoted at hips)
        var leftLegPivot = new GameObject("LeftLegPivot");
        leftLegPivot.transform.SetParent(visual.transform, false);
        leftLegPivot.transform.localPosition = new Vector3(-0.18f, 0.65f, 0f);
        Cyl("LeftPant", leftLegPivot.transform, new Vector3(0f, -0.28f, 0f), new Vector3(0.19f, 0.28f, 0.19f), mPeterPants);
        Box("LeftShoe", leftLegPivot.transform, new Vector3(0f, -0.58f, 0.08f), new Vector3(0.2f, 0.14f, 0.34f), mPeterShoe, false);

        var rightLegPivot = new GameObject("RightLegPivot");
        rightLegPivot.transform.SetParent(visual.transform, false);
        rightLegPivot.transform.localPosition = new Vector3(0.18f, 0.65f, 0f);
        Cyl("RightPant", rightLegPivot.transform, new Vector3(0f, -0.28f, 0f), new Vector3(0.19f, 0.28f, 0.19f), mPeterPants);
        Box("RightShoe", rightLegPivot.transform, new Vector3(0f, -0.58f, 0.08f), new Vector3(0.2f, 0.14f, 0.34f), mPeterShoe, false);

        ctrl = root.AddComponent<PeterController>();
        ctrl.inputActions = inputAsset;

        motion = root.AddComponent<PeterMotion>();
        motion.controller = ctrl;
        motion.visualRoot = visual.transform;
        motion.torsoPivot = torsoPivot.transform;
        motion.headPivot = headPivot.transform;
        motion.leftArm = leftArmPivot.transform;
        motion.rightArm = rightArmPivot.transform;
        motion.leftLeg = leftLegPivot.transform;
        motion.rightLeg = rightLegPivot.transform;
        motion.backpack = pack.transform;

        return root;
    }

    private static ParticleSystem BuildParticleSystem(Transform parent)
    {
        var go = new GameObject("BurstParticles");
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.startLifetime = 0.55f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
        main.startColor = Palette.AccentGold;
        main.gravityModifier = 1.2f;
        main.maxParticles = 80;
        var em = ps.emission;
        em.rateOverTime = 0f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.35f;
        var psr = go.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = mGold;
        return ps;
    }

    private static RectTransform UIPanel(string name, Transform parent, Color bg, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool raycast = true)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = oMin;
        rt.offsetMax = oMax;
        var img = go.GetComponent<Image>();
        img.sprite = solidSprite;
        img.color = bg;
        img.raycastTarget = raycast;
        return rt;
    }

    private static TextMeshProUGUI UIText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align,
        Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, FontStyles style = FontStyles.Bold)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = oMin;
        rt.offsetMax = oMax;
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.font = tmpFont;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.alignment = align;
        tmp.color = color;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button UIButton(string name, Transform parent, string label, Color bg, Color fg, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, float fontSize = 26f)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.sprite = solidSprite;
        img.color = bg;
        var btn = go.GetComponent<Button>();
        var cb = btn.colors;
        cb.normalColor = bg;
        cb.highlightedColor = Color.Lerp(bg, Palette.LightText, 0.16f);
        cb.pressedColor = Color.Lerp(bg, Palette.ShadowDark, 0.25f);
        btn.colors = cb;
        UIText("Label", go.transform, label, fontSize, fg, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return btn;
    }

    private static Slider UISlider(string name, Transform parent, Vector2 anchorPos)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchorPos;
        rt.sizeDelta = new Vector2(360f, 34f);

        var bg = UIPanel("Background", go.transform, Palette.ShadowDark, new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), Vector2.zero, Vector2.zero, false);
        var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
        fillArea.SetParent(go.transform, false);
        fillArea.anchorMin = new Vector2(0f, 0.25f);
        fillArea.anchorMax = new Vector2(1f, 0.75f);
        fillArea.offsetMin = Vector2.zero;
        fillArea.offsetMax = Vector2.zero;
        var fill = UIPanel("Fill", fillArea, Palette.AccentGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform)).GetComponent<RectTransform>();
        handleArea.SetParent(go.transform, false);
        handleArea.anchorMin = Vector2.zero;
        handleArea.anchorMax = Vector2.one;
        handleArea.offsetMin = Vector2.zero;
        handleArea.offsetMax = Vector2.zero;
        var handle = UIPanel("Handle", handleArea, Palette.LightText, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-12f, 0f), new Vector2(12f, 0f));

        var slider = go.GetComponent<Slider>();
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        return slider;
    }

    private static void BuildUI(Camera cam, GameLoop loop, PeterController peterCtrl, FeelDirector feel)
    {
        var canvasGO = new GameObject("GameShellCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 2.0f;

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var shell = canvasGO.AddComponent<GameShellUI>();
        shell.gameLoop = loop;
        shell.peterController = peterCtrl;

        // Full-bleed effects outside SafeArea
        var flashRT = UIPanel("FlashOverlay", canvasGO.transform, Palette.WithAlpha(Palette.AccentGold, 0f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
        feel.flashOverlay = flashRT.GetComponent<Image>();
        var fadeRT = UIPanel("FadeOverlay", canvasGO.transform, Palette.WithAlpha(Palette.ShadowDark, 0f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
        shell.fadeOverlay = fadeRT.GetComponent<Image>();

        // World popup container
        var popups = new GameObject("PopupContainer", typeof(RectTransform)).GetComponent<RectTransform>();
        popups.SetParent(canvasGO.transform, false);
        popups.anchorMin = Vector2.zero;
        popups.anchorMax = Vector2.one;
        popups.offsetMin = Vector2.zero;
        popups.offsetMax = Vector2.zero;
        feel.popupContainer = popups;

        // Safe Area root for all interactive UI
        var safeGO = new GameObject("SafeAreaRoot", typeof(RectTransform));
        safeGO.transform.SetParent(canvasGO.transform, false);
        var safeRT = safeGO.GetComponent<RectTransform>();
        safeRT.anchorMin = Vector2.zero;
        safeRT.anchorMax = Vector2.one;
        safeRT.offsetMin = Vector2.zero;
        safeRT.offsetMax = Vector2.zero;
        shell.safeAreaFitter = safeGO.AddComponent<SafeAreaFitter>();

        // --- TITLE PANEL ---
        var titleRT = UIPanel("TitlePanel", safeGO.transform, Palette.WithAlpha(Palette.ShadowDark, 0.18f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
        shell.titlePanel = titleRT.gameObject;
        var titleCard = UIPanel("TitleScrimCard", titleRT, Palette.WithAlpha(Palette.ShadowDark, 0.72f),
            new Vector2(0.18f, 0.43f), new Vector2(0.82f, 0.77f), Vector2.zero, Vector2.zero, false);
        UIPanel("TitleGoldRule", titleCard, Palette.AccentGold,
            new Vector2(0.22f, 0.27f), new Vector2(0.78f, 0.285f), Vector2.zero, Vector2.zero, false);
        shell.titleText = UIText("GameTitle", titleCard, "LOST PASSENGER", 88f, Palette.AccentGold, TextAlignmentOptions.Center,
            new Vector2(0.04f, 0.36f), new Vector2(0.96f, 0.88f), Vector2.zero, Vector2.zero);
        shell.subtitleText = UIText("ChapterSubtitle", titleCard, "CHAPTER 1: FRANKFURT LAST CALL", 28f, Palette.LightText, TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.26f), Vector2.zero, Vector2.zero);
        shell.playButton = UIButton("PlayButton", titleRT, "PLAY CHAPTER 1", Palette.PeterShirt, Palette.LightText,
            new Vector2(0.5f, 0.31f), new Vector2(0.5f, 0.31f), Vector2.zero, new Vector2(360f, 82f), 32f);
        var promptBg = UIPanel("PromptBg", titleRT, Palette.WithAlpha(Palette.ShadowDark, 0.72f),
            new Vector2(0.26f, 0.16f), new Vector2(0.74f, 0.23f), Vector2.zero, Vector2.zero, false);
        shell.titlePromptText = UIText("TitlePrompt", promptBg, "TAP OR PRESS ENTER TO SPRINT FOR THE GATE", 20f, Palette.WithAlpha(Palette.LightText, 0.9f), TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // --- HUD PANEL ---
        var hudRT = new GameObject("HUDPanel", typeof(RectTransform)).GetComponent<RectTransform>();
        hudRT.SetParent(safeGO.transform, false);
        hudRT.anchorMin = Vector2.zero;
        hudRT.anchorMax = Vector2.one;
        hudRT.offsetMin = Vector2.zero;
        hudRT.offsetMax = Vector2.zero;
        shell.hudPanel = hudRT.gameObject;

        var topBar = UIPanel("TopLeftGoal", hudRT, Palette.WithAlpha(Palette.PanelDark, 0.88f),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -124f), new Vector2(460f, -24f), false);
        shell.goalText = UIText("GoalText", topBar, "REACH GATE B42 -> CAIRO", 24f, Palette.AccentGold, TextAlignmentOptions.Left,
            new Vector2(0f, 0.48f), new Vector2(1f, 1f), new Vector2(20f, 0f), new Vector2(-12f, -8f));
        shell.distanceText = UIText("DistanceText", topBar, "44m TO GATE", 22f, Palette.LightText, TextAlignmentOptions.Left,
            new Vector2(0f, 0.0f), new Vector2(1f, 0.52f), new Vector2(20f, 8f), new Vector2(-12f, 0f));

        var timerBox = UIPanel("TopCenterTimer", hudRT, Palette.WithAlpha(Palette.PanelDark, 0.92f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-140f, -124f), new Vector2(140f, -24f), false);
        UIText("TimerLabel", timerBox, "BOARDING CLOSES", 15f, Palette.MutedText, TextAlignmentOptions.Center,
            new Vector2(0f, 0.65f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, -6f));
        shell.timerText = UIText("TimerValue", timerBox, "00:55", 46f, Palette.AccentGold, TextAlignmentOptions.Center,
            new Vector2(0f, 0f), new Vector2(1f, 0.72f), Vector2.zero, Vector2.zero);

        var bladderBox = UIPanel("BottomLeftBladder", hudRT, Palette.WithAlpha(Palette.PanelDark, 0.9f),
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 28f), new Vector2(440f, 118f), false);
        shell.bladderLabel = UIText("BladderLabel", bladderBox, "BLADDER", 20f, Palette.LightText, TextAlignmentOptions.Left,
            new Vector2(0f, 0.54f), new Vector2(1f, 1f), new Vector2(18f, 0f), new Vector2(-12f, -6f));
        var barBg = UIPanel("BladderBg", bladderBox, Palette.ShadowDark,
            new Vector2(0f, 0f), new Vector2(1f, 0.48f), new Vector2(18f, 14f), new Vector2(-18f, -4f), false);
        var fillRT = UIPanel("BladderFill", barBg, Palette.PropTealLight, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
        var fillImg = fillRT.GetComponent<Image>();
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = 0;
        fillImg.fillAmount = 0.22f;
        shell.bladderFillImage = fillImg;

        shell.pauseButton = UIButton("PauseButton", hudRT, "II", Palette.PanelDark, Palette.LightText,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-72f, -72f), new Vector2(88f, 88f), 32f);

        // Controls hint on bottom-right desktop (with readable pill backing!)
        var hintBg = UIPanel("ControlsHintBg", hudRT, Palette.WithAlpha(Palette.PanelDark, 0.86f),
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-470f, 28f), new Vector2(-28f, 76f), false);
        UIText("ControlsHint", hintBg, "WASD / ARROWS MOVE  |  SHIFT SPRINT", 18f, Palette.LightText,
            TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // Touch controls (hidden on desktop by default)
        var touchRoot = new GameObject("TouchControls", typeof(RectTransform)).GetComponent<RectTransform>();
        touchRoot.SetParent(hudRT, false);
        touchRoot.anchorMin = Vector2.zero;
        touchRoot.anchorMax = Vector2.one;
        touchRoot.offsetMin = Vector2.zero;
        touchRoot.offsetMax = Vector2.zero;
        shell.touchControlsRoot = touchRoot.gameObject;

        var stickBase = UIPanel("VirtualStickBase", touchRoot, Palette.WithAlpha(Palette.PanelDark, 0.65f),
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(80f, 150f), new Vector2(260f, 330f));
        var stickKnob = UIPanel("VirtualStickKnob", stickBase, Palette.AccentGold,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-36f, -36f), new Vector2(36f, 36f), false);
        var stick = stickBase.gameObject.AddComponent<VirtualStickUI>();
        stick.peterController = peterCtrl;
        stick.stickBase = stickBase;
        stick.stickKnob = stickKnob;
        shell.sprintTouchButton = UIButton("SprintTouchBtn", touchRoot, "SPRINT", Palette.PeterShirt, Palette.LightText,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-140f, 160f), new Vector2(170f, 96f), 24f);
        touchRoot.gameObject.SetActive(false);

        // --- PAUSE PANEL ---
        var pauseRT = UIPanel("PausePanel", safeGO.transform, Palette.WithAlpha(Palette.ShadowDark, 0.78f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        shell.pausePanel = pauseRT.gameObject;
        var pauseCard = UIPanel("PauseCard", pauseRT, Palette.PanelDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-240f, -230f), new Vector2(240f, 230f));
        UIText("PauseTitle", pauseCard, "PAUSED", 46f, Palette.AccentGold, TextAlignmentOptions.Center,
            new Vector2(0f, 0.76f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);
        shell.resumeButton = UIButton("ResumeBtn", pauseCard, "RESUME", Palette.PropTeal, Palette.LightText,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 65f), new Vector2(320f, 64f));
        shell.openSettingsButton = UIButton("SettingsBtn", pauseCard, "SETTINGS", Palette.WallPanel, Palette.LightText,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -12f), new Vector2(320f, 64f));
        shell.pauseRestartButton = UIButton("PauseRestartBtn", pauseCard, "RESTART", Palette.HazardOrange, Palette.ShadowDark,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -89f), new Vector2(320f, 64f));
        shell.pauseTitleButton = UIButton("PauseTitleBtn", pauseCard, "TITLE", Palette.Trim, Palette.LightText,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -166f), new Vector2(320f, 64f));
        pauseRT.gameObject.SetActive(false);

        // --- SETTINGS PANEL ---
        var settingsRT = UIPanel("SettingsPanel", safeGO.transform, Palette.WithAlpha(Palette.ShadowDark, 0.82f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        shell.settingsPanel = settingsRT.gameObject;
        var setCard = UIPanel("SettingsCard", settingsRT, Palette.PanelDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280f, -200f), new Vector2(280f, 200f));
        UIText("SettingsTitle", setCard, "SETTINGS", 42f, Palette.AccentGold, TextAlignmentOptions.Center,
            new Vector2(0f, 0.78f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);
        UIText("MusicLabel", setCard, "AMBIENT / MUSIC", 22f, Palette.LightText, TextAlignmentOptions.Center,
            new Vector2(0f, 0.58f), new Vector2(1f, 0.70f), Vector2.zero, Vector2.zero);
        shell.musicSlider = UISlider("MusicSlider", setCard, new Vector2(0f, 28f));
        UIText("SfxLabel", setCard, "SFX", 22f, Palette.LightText, TextAlignmentOptions.Center,
            new Vector2(0f, 0.32f), new Vector2(1f, 0.44f), Vector2.zero, Vector2.zero);
        shell.sfxSlider = UISlider("SfxSlider", setCard, new Vector2(0f, -64f));
        shell.closeSettingsButton = UIButton("CloseSettingsBtn", setCard, "BACK", Palette.PropTeal, Palette.LightText,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -140f), new Vector2(240f, 58f));
        settingsRT.gameObject.SetActive(false);

        // --- ENDED PANEL ---
        var endedRT = UIPanel("EndedPanel", safeGO.transform, Palette.WithAlpha(Palette.ShadowDark, 0.80f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        shell.endedPanel = endedRT.gameObject;

        var winCard = UIPanel("WinCard", endedRT, Palette.PanelDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-380f, -190f), new Vector2(380f, 230f));
        UIPanel("WinAccentBar", winCard, Palette.AccentGold, new Vector2(0f, 0.96f), Vector2.one, Vector2.zero, Vector2.zero, false);
        shell.winCard = winCard.gameObject;
        shell.winHeadlineText = UIText("WinHeadline", winCard, "BOARDED!", 66f, Palette.AccentGold, TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.65f), new Vector2(0.95f, 0.92f), Vector2.zero, Vector2.zero);
        shell.winSubtextText = UIText("WinSubtext", winCard, "", 24f, Palette.LightText, TextAlignmentOptions.Center,
            new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.64f), Vector2.zero, Vector2.zero);
        shell.winStatsText = UIText("WinStats", winCard, "", 22f, Palette.MutedText, TextAlignmentOptions.Center,
            new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.34f), Vector2.zero, Vector2.zero);

        var loseCard = UIPanel("LosePhoneCard", endedRT, Palette.ShadowDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-360f, -190f), new Vector2(360f, 270f));
        UIPanel("LoseAccentBar", loseCard, Palette.HazardRed, new Vector2(0f, 0.96f), Vector2.one, Vector2.zero, Vector2.zero, false);
        shell.losePhoneCard = loseCard.gameObject;
        shell.loseHeadlineText = UIText("LoseHeadline", loseCard, "FLIGHT DEPARTED", 46f, Palette.HazardRed, TextAlignmentOptions.Center,
            new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero);
        var bubble = UIPanel("MessageBubble", loseCard, Palette.PanelDark, new Vector2(0.08f, 0.42f), new Vector2(0.92f, 0.75f), Vector2.zero, Vector2.zero, false);
        shell.loseSenderText = UIText("Sender", bubble, "Peter Rubclub", 20f, Palette.PropTealLight, TextAlignmentOptions.Left,
            new Vector2(0f, 0.64f), new Vector2(1f, 0.96f), new Vector2(22f, 0f), new Vector2(-16f, 0f));
        shell.loseMessageText = UIText("MsgBody", bubble, "\"which gate to go to?\"", 38f, Palette.AccentGold, TextAlignmentOptions.Left,
            new Vector2(0f, 0.08f), new Vector2(1f, 0.66f), new Vector2(22f, 0f), new Vector2(-16f, 0f));
        shell.loseSubtextText = UIText("LoseSubtext", loseCard, "", 20f, Palette.LightText, TextAlignmentOptions.Center,
            new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.40f), Vector2.zero, Vector2.zero);
        shell.loseStatsText = UIText("LoseStats", loseCard, "", 19f, Palette.MutedText, TextAlignmentOptions.Center,
            new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.22f), Vector2.zero, Vector2.zero);

        shell.restartButton = UIButton("RestartBtn", endedRT, "PLAY AGAIN", Palette.PeterShirt, Palette.LightText,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-160f, -255f), new Vector2(280f, 70f), 26f);
        shell.endTitleButton = UIButton("EndTitleBtn", endedRT, "TITLE", Palette.WallPanel, Palette.LightText,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(160f, -255f), new Vector2(240f, 70f), 26f);

        endedRT.gameObject.SetActive(false);

        // Keep Title panel on top of initial view
        titleRT.gameObject.SetActive(true);
        hudRT.gameObject.SetActive(false);
    }
}

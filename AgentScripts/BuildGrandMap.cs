using TMPro;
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
using LostPassenger.Roguelike;

public static class BuildGrandMap
{
    private const string ScenePath = "Assets/Scenes/LostPassenger_Arena.unity";
    private const string MatFolder = "Assets/Materials";
    private const string SolidSpritePath = "Assets/Data/SolidUI.png";

    private static Material mSandFloor, mSandChecker, mPlazaTile, mAirportFloor, mAirportLane, mWall, mTrim;
    private static Material mPyramid, mPalmTrunk, mPalmLeaf, mRugRed, mOasisWater, mUrn;
    private static Material mShirt, mShade, mSkin, mHair, mPants, mPack, mShoe, mShadow;
    private static Material mTeal, mTealGlow, mGold, mOrange, mRed, mLight, mBlue, mPlum, mWhite, mPupil, mBoss;
    private static Material mPlaneWhite, mPlaneBlue;
    private static Sprite solidSprite;
    private static TMP_FontAsset tmpFont;

    public static string All()
    {
        tmpFont = TMP_Settings.defaultFontAsset;
        solidSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SolidSpritePath);
        CreateToonMaterials();

        var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        SetupAtmosphere();
        var cam = SetupCamera(out ArenaCameraRig camRig);

        var env = new GameObject("GrandCairoWorld");
        BuildWorldTerrain(env.transform);
        BuildAirportZone(env.transform);
        BuildBazaarZone(env.transform);
        BuildPyramidPlateau(env.transform);
        BuildOasisZones(env.transform);
        BuildInteractiveShrines(env.transform);
        BuildBoostPads(env.transform);
        BuildBreakables(env.transform);

        var peterRoot = BuildPeter(inputAsset, out ArenaPlayer peter, out OrbitingBagWeapon bagW, out CigarAuraWeapon cigarW, out PerfumePulseWeapon perfW, out AutoThrowWeapon throwW, out LightningStrikeWeapon lightW);
        peterRoot.transform.position = new Vector3(0f, 0.02f, 2f);
        camRig.target = peterRoot.transform;

        // Systems
        var sys = new GameObject("ArenaSystems");
        sys.AddComponent<ProceduralAudio>();
        sys.AddComponent<ZoneNotifier>();

        var dir = sys.AddComponent<ArenaDirector>();
        dir.arenaHalfWidth = 44f;
        dir.arenaHalfLength = 44f;
        dir.maxEnemies = 200;
        dir.peterTransform = peterRoot.transform;
        dir.peter = peter;
        dir.cameraRig = camRig;
        dir.bagWeapon = bagW;
        dir.cigarWeapon = cigarW;
        dir.perfumeWeapon = perfW;
        dir.throwWeapon = throwW;
        dir.lightningWeapon = lightW;
        dir.burstParticles = BuildParticles(sys.transform);
        BuildAmbientDust(sys.transform);

        var biome = sys.AddComponent<BiomeShiftController>();
        biome.sunLight = RenderSettings.sun;
        biome.skyMaterial = RenderSettings.skybox;

        dir.xpCoinMaterial = mGold;
        dir.magnetMaterial = mTealGlow;
        dir.suitBlueMat = mBlue;
        dir.suitPlumMat = mPlum;
        dir.suitOrangeMat = mOrange;
        dir.scammerCoatMat = mRed;
        dir.scammerHatMat = mShadow;
        dir.skinMat = mSkin;
        dir.eyeWhiteMat = mWhite;
        dir.eyePupilMat = mPupil;
        dir.bossMat = mBoss;
        dir.goldMat = mGold;
        dir.shadowMat = mShadow;
        dir.bottleMat = mTealGlow;
        dir.tealMat = mTeal;

        BuildUI(cam, dir);

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true),
            new EditorBuildSettingsScene("Assets/Scenes/Chapter1_Frankfurt.unity", false)
        };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return "Built GRAND CAIRO 92x92m map at " + ScenePath;
    }

    private static Material MakeToon(string name, Color color, bool outline = true, float outlineWidth = 0.032f, Color? emission = null, Color? rimColor = null, float rimIntensity = 0.45f)
    {
        string path = $"{MatFolder}/MatToon_{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("LostPassenger/ComicToon");
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        mat.SetColor("_BaseColor", color);
        mat.SetColor("_ShadowTint", Palette.Hex("#3A355C"));
        mat.SetColor("_RimColor", rimColor ?? Palette.Hex("#FFF2BE"));
        mat.SetFloat("_RimPower", 2.8f);
        mat.SetFloat("_RimIntensity", outline ? rimIntensity : 0f);
        mat.SetColor("_EmissionColor", emission ?? Palette.Clear);
        mat.SetColor("_OutlineColor", Palette.Hex("#1A1F2B"));
        mat.SetFloat("_OutlineWidth", outlineWidth);
        mat.SetFloat("_UseOutline", outline ? 1f : 0f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void CreateToonMaterials()
    {
        mSandFloor = MakeToon("SandFloor", Palette.Hex("#EDD096"), outline: false);
        mSandChecker = MakeToon("SandChecker", Palette.Hex("#D8B886"), outline: false);
        mPlazaTile = MakeToon("PlazaTile", Palette.Hex("#DBB778"), outline: false);
        mAirportFloor = MakeToon("AirportFloor", Palette.Hex("#CBD5DF"), outline: false);
        mAirportLane = MakeToon("AirportLane", Palette.Hex("#E9EFF5"), outline: false);
        mWall = MakeToon("Wall", Palette.Hex("#435A73"), outline: true, 0.025f);
        mTrim = MakeToon("Trim", Palette.Hex("#263547"), outline: true, 0.024f);
        mPyramid = MakeToon("Pyramid", Palette.Hex("#DF9E46"), outline: true, 0.022f, rimColor: Palette.Hex("#FFE08A"), rimIntensity: 0.5f);
        mPalmTrunk = MakeToon("PalmTrunk", Palette.Hex("#8B5E3C"), outline: true, 0.03f);
        mPalmLeaf = MakeToon("PalmLeaf", Palette.Hex("#3FA36C"), outline: true, 0.03f, rimColor: Palette.Hex("#9CF0B2"));
        mRugRed = MakeToon("RugRed", Palette.Hex("#B33A3A"), outline: false);
        mOasisWater = MakeToon("OasisWater", Palette.Hex("#2CC8C1"), outline: false, emission: Palette.Hex("#2CC8C1") * 0.25f);
        mUrn = MakeToon("Urn", Palette.Hex("#C97446"), outline: true, 0.038f);
        mPlaneWhite = MakeToon("PlaneWhite", Palette.Hex("#F0F4F8"), outline: true, 0.022f);
        mPlaneBlue = MakeToon("PlaneBlue", Palette.Hex("#2B5C9E"), outline: true, 0.022f);

        mShirt = MakeToon("PeterShirt", Palette.Hex("#FF4E3A"), outline: true, 0.04f, rimIntensity: 0.65f);
        mShade = MakeToon("PeterShade", Palette.Hex("#C73124"), outline: true, 0.02f);
        mSkin = MakeToon("PeterSkin", Palette.Hex("#FFD1A9"), outline: true, 0.035f);
        mHair = MakeToon("PeterHair", Palette.Hex("#5B3924"), outline: true, 0.03f);
        mPants = MakeToon("PeterPants", Palette.Hex("#2E6BB0"), outline: true, 0.035f);
        mPack = MakeToon("PeterPack", Palette.Hex("#F2A83B"), outline: true, 0.035f);
        mShoe = MakeToon("PeterShoe", Palette.Hex("#F9F6EE"), outline: true, 0.03f);
        mShadow = MakeToon("ShadowDark", Palette.Hex("#1E2833"), outline: false);
        mTeal = MakeToon("Teal", Palette.Hex("#1EB0A2"), outline: true, 0.032f, rimColor: Palette.Hex("#86FFF2"));
        mTealGlow = MakeToon("TealGlow", Palette.Hex("#3BF0DC"), outline: true, 0.03f, emission: Palette.Hex("#3BF0DC") * 0.55f);
        mGold = MakeToon("Gold", Palette.Hex("#FFD233"), outline: true, 0.032f, emission: Palette.Hex("#FFB81C") * 0.4f);
        mOrange = MakeToon("Orange", Palette.Hex("#FF7B29"), outline: true, 0.035f, emission: Palette.Hex("#FF6600") * 0.2f);
        mRed = MakeToon("Red", Palette.Hex("#E83B4A"), outline: true, 0.035f);
        mLight = MakeToon("LightCard", Palette.Hex("#FBF7EC"), outline: true, 0.028f);
        mBlue = MakeToon("LugBlue", Palette.Hex("#3182CE"), outline: true, 0.038f);
        mPlum = MakeToon("LugPlum", Palette.Hex("#9D4EDD"), outline: true, 0.038f);
        mWhite = MakeToon("EyeWhite", Palette.Hex("#FFFFFF"), outline: true, 0.035f);
        mPupil = MakeToon("EyePupil", Palette.Hex("#FF2A4A"), outline: false, emission: Palette.Hex("#FF2A4A") * 0.9f);
        mBoss = MakeToon("BossCoat", Palette.Hex("#B5173B"), outline: true, 0.042f, emission: Palette.Hex("#FF2A4A") * 0.28f, rimColor: Palette.Hex("#FFD233"), rimIntensity: 0.75f);
    }

    private static void SetupAtmosphere()
    {
        var sky = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/Mat_Sky.mat");
        if (sky != null)
        {
            sky.SetColor("_SkyTint", Palette.Hex("#7EB8E8"));
            sky.SetColor("_GroundColor", Palette.Hex("#C89B54"));
            sky.SetFloat("_Exposure", 1.15f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Palette.SkyMorning;
        RenderSettings.ambientEquatorColor = Palette.Hex("#E3C794");
        RenderSettings.ambientGroundColor = Palette.GroundBounce;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Palette.Hex("#E6CFA7");
        RenderSettings.fogStartDistance = 48f;
        RenderSettings.fogEndDistance = 165f;

        var sunGO = new GameObject("Key Sun (Grand Cairo)");
        var sun = sunGO.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = Palette.KeySun;
        sun.intensity = 1.32f;
        sun.shadows = LightShadows.Soft;
        sunGO.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
        RenderSettings.sun = sun;

        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/Chapter1VolumeProfile.asset");
        var volGO = new GameObject("Global Volume");
        var vol = volGO.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = profile;
    }

    private static Camera SetupCamera(out ArenaCameraRig rig)
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        cam.nearClipPlane = 0.25f;
        cam.farClipPlane = 280f;
        cam.fieldOfView = 54f;
        go.AddComponent<AudioListener>();
        var uacd = go.AddComponent<UniversalAdditionalCameraData>();
        uacd.renderPostProcessing = true;
        uacd.volumeLayerMask = 1;
        rig = go.AddComponent<ArenaCameraRig>();
        go.transform.position = new Vector3(-5.8f, 7.6f, -16.5f);
        go.transform.LookAt(new Vector3(0f, 1.5f, 1f));
        return cam;
    }

    private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    private static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    private static GameObject Sph(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    private static void MakeSign(string name, Transform parent, Vector3 pos, Quaternion rot, string text, Color color, float size, Vector2 rect)
    {
        var go = new GameObject(name, typeof(TextMeshPro));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        var tmp = go.GetComponent<TextMeshPro>();
        tmp.font = tmpFont; tmp.text = text; tmp.fontSize = size; tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center; tmp.color = color; tmp.rectTransform.sizeDelta = rect;
    }

    private static void BuildWorldTerrain(Transform parent)
    {
        Box("EndlessDesert", parent, new Vector3(0f, -0.6f, 0f), new Vector3(260f, 0.5f, 260f), mPyramid);
        Box("MainGround", parent, new Vector3(0f, -0.25f, 0f), new Vector3(90f, 0.5f, 90f), mSandFloor);

        // Perimeter low walls enclosing the 90x90m playable world
        Box("BorderN", parent, new Vector3(0f, 1.1f, 45f), new Vector3(92f, 2.2f, 1.2f), mTrim);
        Box("BorderS", parent, new Vector3(0f, 1.1f, -45f), new Vector3(92f, 2.2f, 1.2f), mTrim);
        Box("BorderW", parent, new Vector3(-45f, 1.1f, 0f), new Vector3(1.2f, 2.2f, 92f), mTrim);
        Box("BorderE", parent, new Vector3(45f, 1.1f, 0f), new Vector3(1.2f, 2.2f, 92f), mTrim);

        // Glowing bazaar perimeter lanterns
        for (float lx = -36f; lx <= 36f; lx += 12f)
        {
            Box($"LanternPostN_{lx}", parent, new Vector3(lx, 3.0f, 44.3f), new Vector3(0.26f, 4.2f, 0.26f), mTrim);
            Sph($"LanternN_{lx}", parent, new Vector3(lx, 5.2f, 44.3f), new Vector3(0.9f, 1.1f, 0.9f), mGold);
        }
    }

    private static void BuildAirportZone(Transform parent)
    {
        var z = new GameObject("Zone_AirportArrival");
        z.transform.SetParent(parent, false);
        // Cool terrazzo airport arrival apron (south end z = -44..-12)
        Box("AirportFloor", z.transform, new Vector3(0f, 0.01f, -28f), new Vector3(56f, 0.03f, 32f), mAirportFloor);
        Box("RunwayLane", z.transform, new Vector3(0f, 0.02f, -28f), new Vector3(6.5f, 0.03f, 30f), mAirportLane);

        // Exit arch into Cairo Bazaar (well behind Title camera sightline!)
        Box("ExitPillarL", z.transform, new Vector3(-5.8f, 3.0f, -15.5f), new Vector3(1.1f, 6.0f, 1.1f), mTrim);
        Box("ExitPillarR", z.transform, new Vector3(5.8f, 3.0f, -15.5f), new Vector3(1.1f, 6.0f, 1.1f), mTrim);
        Box("ExitArch", z.transform, new Vector3(0f, 6.2f, -15.5f), new Vector3(13.2f, 1.8f, 1.2f), mGold);
        MakeSign("ExitSign", z.transform, new Vector3(0f, 6.2f, -16.18f), Quaternion.identity, "GATE B42  ->  CAIRO", Palette.ShadowDark, 6.5f, new Vector2(12f, 1.5f));

        // Parked Cairo Express airplane tail/wing landmark along SW corner!
        var plane = new GameObject("CairoExpressLandmark");
        plane.transform.SetParent(z.transform, false);
        plane.transform.localPosition = new Vector3(-25f, 2.2f, -31f);
        plane.transform.localRotation = Quaternion.Euler(0f, 32f, 0f);
        Cyl("Body", plane.transform, Vector3.zero, new Vector3(3.4f, 9f, 3.4f), mPlaneWhite).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Sph("Nose", plane.transform, new Vector3(0f, 0f, 9f), new Vector3(3.3f, 3.1f, 4.4f), mPlaneWhite);
        Box("Wing", plane.transform, new Vector3(0f, -0.3f, -0.5f), new Vector3(19f, 0.3f, 3.0f), mPlaneWhite);
        Box("Tail", plane.transform, new Vector3(0f, 2.7f, -7.6f), new Vector3(0.4f, 3.8f, 2.8f), mPlaneBlue);

        BuildStall(z.transform, "Stall_USD_South", new Vector3(-11f, 0f, -19f), mOrange, "NO USD!");
        BuildStall(z.transform, "Stall_DutyFree", new Vector3(11f, 0f, -19f), mBlue, "DUTY FREE");
    }

    private static void BuildBazaarZone(Transform parent)
    {
        var z = new GameObject("Zone_OldCairoBazaar");
        z.transform.SetParent(parent, false);

        // Sandstone checker paving across central bazaar
        for (int ix = -4; ix <= 4; ix++)
        {
            for (int iz = -2; iz <= 3; iz++)
            {
                if (((ix + iz) & 1) == 0) continue;
                Box($"Tile_{ix}_{iz}", z.transform, new Vector3(ix * 5.2f, 0.01f, iz * 5.2f), new Vector3(4.9f, 0.02f, 4.9f), mSandChecker);
            }
        }
        // Main cross boulevard + ornate carpets
        Box("CrossZ", z.transform, new Vector3(0f, 0.018f, 3f), new Vector3(5.6f, 0.02f, 34f), mPlazaTile);
        Box("CrossX", z.transform, new Vector3(0f, 0.018f, 3f), new Vector3(48f, 0.02f, 5.6f), mPlazaTile);
        Cyl("CenterRing", z.transform, new Vector3(0f, 0.025f, -4f), new Vector3(9.2f, 0.02f, 9.2f), mTrim);
        Cyl("CenterInner", z.transform, new Vector3(0f, 0.032f, -4f), new Vector3(8.2f, 0.02f, 8.2f), mPlazaTile);

        Box("RugW", z.transform, new Vector3(-10f, 0.025f, 6f), new Vector3(6.2f, 0.02f, 11f), mRugRed);
        Box("RugWTrim", z.transform, new Vector3(-10f, 0.03f, 6f), new Vector3(5.2f, 0.02f, 10f), mGold);
        Box("RugE", z.transform, new Vector3(10f, 0.025f, 6f), new Vector3(6.2f, 0.02f, 11f), mTeal);
        Box("RugETrim", z.transform, new Vector3(10f, 0.03f, 6f), new Vector3(5.2f, 0.02f, 10f), mGold);

        BuildStall(z.transform, "Stall_Pita", new Vector3(-13f, 0f, -1f), mGold, "FREE PITA");
        BuildStall(z.transform, "Stall_WC", new Vector3(13f, 0f, -1f), mTealGlow, "WC / TOILET");
        BuildStall(z.transform, "Stall_Perfume", new Vector3(-13f, 0f, 13f), mPlum, "SIRI PERFUME");
        BuildStall(z.transform, "Stall_Cigs", new Vector3(13f, 0f, 13f), mRed, "$10 CIGS");

        // Overhead glowing bazaar archways framing the main road north!
        float[] archZs = { 2f, 12f };
        foreach (float az in archZs)
        {
            Box($"ArchL_{az}", z.transform, new Vector3(-5.8f, 3.2f, az), new Vector3(0.75f, 6.4f, 0.75f), mTrim);
            Box($"ArchR_{az}", z.transform, new Vector3(5.8f, 3.2f, az), new Vector3(0.75f, 6.4f, 0.75f), mTrim);
            Box($"ArchBar_{az}", z.transform, new Vector3(0f, 6.2f, az), new Vector3(12.6f, 0.45f, 0.55f), mTrim);
            Sph($"ArchLampL_{az}", z.transform, new Vector3(-2.6f, 5.5f, az), new Vector3(0.75f, 0.9f, 0.75f), mGold);
            Sph($"ArchLampC_{az}", z.transform, new Vector3(0f, 5.3f, az), new Vector3(0.85f, 1.05f, 0.85f), mTealGlow);
            Sph($"ArchLampR_{az}", z.transform, new Vector3(2.6f, 5.5f, az), new Vector3(0.75f, 0.9f, 0.75f), mGold);
        }
    }

    private static void BuildPyramidPlateau(Transform parent)
    {
        var z = new GameObject("Zone_PyramidPlateau");
        z.transform.SetParent(parent, false);

        // Elevated sandstone dais matching ArenaDirector.SampleGroundY()!
        Box("PlateauDais", z.transform, new Vector3(0f, 0.8f, 34f), new Vector3(52f, 1.6f, 20f), mPlazaTile);
        var ramp = Box("PlateauRamp", z.transform, new Vector3(0f, 0.75f, 21.0f), new Vector3(52f, 0.4f, 6.8f), mSandChecker);
        ramp.transform.localRotation = Quaternion.Euler(-14.9f, 0f, 0f);

        // 6 Towering Obelisks flanking the boss plateau!
        float[] obXs = { -22f, -11f, 11f, 22f };
        foreach (float ox in obXs)
        {
            BuildObelisk(z.transform, new Vector3(ox, 1.6f, 26.5f));
        }
        BuildObelisk(z.transform, new Vector3(-16f, 1.6f, 39f));
        BuildObelisk(z.transform, new Vector3(16f, 1.6f, 39f));

        // 3 Colossal stepped Pyramids looming directly behind the plateau!
        BuildPyramid(z.transform, "GreatPyramid", new Vector3(-22f, -0.3f, 70f), 34f, 26f);
        BuildPyramid(z.transform, "MiddlePyramid", new Vector3(18f, -0.3f, 66f), 26f, 20f);
        BuildPyramid(z.transform, "SmallPyramid", new Vector3(44f, -0.3f, 58f), 17f, 13f);
    }

    private static void BuildOasisZones(Transform parent)
    {
        var z = new GameObject("Zone_PalmOasis");
        z.transform.SetParent(parent, false);

        // East & West shimmering turquoise Oasis Pools flanked by lush palm groves!
        Vector3[] oasisCenters = { new Vector3(-34f, 0f, 4f), new Vector3(34f, 0f, 4f) };
        foreach (var oc in oasisCenters)
        {
            Cyl("OasisRim", z.transform, oc + Vector3.up * 0.06f, new Vector3(13.8f, 0.12f, 17.2f), mSandChecker);
            Cyl("OasisWater", z.transform, oc + Vector3.up * 0.17f, new Vector3(11.6f, 0.10f, 14.8f), mOasisWater);

            // Palm grove around each pool
            BuildPalm(z.transform, oc + new Vector3(-6.2f, 0f, 7.5f));
            BuildPalm(z.transform, oc + new Vector3(6.2f, 0f, 7.5f));
            BuildPalm(z.transform, oc + new Vector3(-6.5f, 0f, -7.2f));
            BuildPalm(z.transform, oc + new Vector3(6.5f, 0f, -7.2f));
            BuildPalm(z.transform, oc + new Vector3(0f, 0f, 9.8f));
        }
        // Extra palms near corners
        BuildPalm(z.transform, new Vector3(-36f, 0f, 34f));
        BuildPalm(z.transform, new Vector3(36f, 0f, 34f));
        BuildPalm(z.transform, new Vector3(-34f, 0f, -34f));
        BuildPalm(z.transform, new Vector3(34f, 0f, -34f));
    }

    private static void BuildObelisk(Transform parent, Vector3 pos)
    {
        Box("ObBase", parent, pos + Vector3.up * 0.7f, new Vector3(2.4f, 1.4f, 2.4f), mTrim);
        Box("ObShaft", parent, pos + Vector3.up * 4.4f, new Vector3(1.2f, 6.2f, 1.2f), mPlazaTile);
        Box("ObBand", parent, pos + Vector3.up * 6.0f, new Vector3(1.38f, 0.4f, 1.38f), mTeal);
        Sph("ObCap", parent, pos + Vector3.up * 8.1f, new Vector3(1.35f, 1.6f, 1.35f), mGold);
    }

    private static void BuildPalm(Transform parent, Vector3 pos)
    {
        Cyl("Trunk", parent, pos + Vector3.up * 2.8f, new Vector3(0.6f, 2.8f, 0.6f), mPalmTrunk);
        Sph("LeafA", parent, pos + new Vector3(0f, 5.7f, 0f), new Vector3(4.2f, 1.2f, 1.5f), mPalmLeaf);
        Sph("LeafB", parent, pos + new Vector3(0f, 5.7f, 0f), new Vector3(1.5f, 1.2f, 4.2f), mPalmLeaf);
        Sph("Crown", parent, pos + new Vector3(0f, 6.3f, 0f), new Vector3(1.9f, 1.4f, 1.9f), mPalmLeaf);
    }

    private static void BuildStall(Transform parent, string name, Vector3 pos, Material accent, string label)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        Box("Base", g.transform, new Vector3(0f, 0.8f, 0f), new Vector3(5.2f, 1.6f, 2.2f), mWall);
        Box("Awning", g.transform, new Vector3(0f, 3.1f, -0.2f), new Vector3(5.6f, 0.6f, 2.8f), accent);
        Box("PillarL", g.transform, new Vector3(-2.3f, 2.2f, -0.9f), new Vector3(0.24f, 1.8f, 0.24f), mTrim);
        Box("PillarR", g.transform, new Vector3(2.3f, 2.2f, -0.9f), new Vector3(0.24f, 1.8f, 0.24f), mTrim);
        Box("SignBg", g.transform, new Vector3(0f, 3.1f, -1.65f), new Vector3(4.6f, 0.8f, 0.14f), mShadow);
        MakeSign("SignTxt", g.transform, new Vector3(0f, 3.1f, -1.78f), Quaternion.identity, label, Palette.AccentGold, 3.8f, new Vector2(4.4f, 0.8f));
    }

    private static void BuildPyramid(Transform parent, string name, Vector3 pos, float baseSize, float height)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        int layers = 8;
        for (int i = 0; i < layers; i++)
        {
            float t = (float)i / layers;
            float w = Mathf.Lerp(baseSize, 2.0f, t);
            float h = height / layers;
            Box($"L{i}", g.transform, new Vector3(0f, h * (i + 0.5f), 0f), new Vector3(w, h + 0.08f, w), mPyramid);
        }
    }

    private static void BuildInteractiveShrines(Transform parent)
    {
        var sr = new GameObject("Shrines");
        sr.transform.SetParent(parent, false);
        Vector3[] spots =
        {
            new Vector3(-24f, 0f, -22f),   // Airport West
            new Vector3(24f, 0f, -22f),    // Airport East
            new Vector3(-34f, 0f, 18f),    // West Oasis North
            new Vector3(34f, 0f, 18f),     // East Oasis North
            new Vector3(-16f, 1.6f, 32f),  // Pyramid Plateau West
            new Vector3(16f, 1.6f, 32f),   // Pyramid Plateau East
        };
        for (int i = 0; i < spots.Length; i++)
        {
            var g = new GameObject($"Shrine_{i}");
            g.transform.SetParent(sr.transform, false);
            g.transform.position = spots[i];
            Cyl("Pedestal", g.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.45f, 1.8f), mTrim);
            var ring = Cyl("ChargeRing", g.transform, new Vector3(0f, 0.11f, 0f), new Vector3(5.4f, 0.04f, 5.4f), mGold);
            var crystal = Box("Crystal", g.transform, new Vector3(0f, 2.2f, 0f), new Vector3(1.0f, 1.0f, 1.0f), mTealGlow);
            crystal.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            var sb = g.AddComponent<ShrineBeacon>();
            sb.crystalPivot = crystal.transform;
            sb.chargeRing = ring.transform;
        }
    }

    private static void BuildBoostPads(Transform parent)
    {
        var bp = new GameObject("BoostPads");
        bp.transform.SetParent(parent, false);
        (Vector3 pos, Vector3 dir)[] pads =
        {
            (new Vector3(0f, 0.05f, -15f), Vector3.forward),   // Airport -> Bazaar
            (new Vector3(0f, 0.05f, 15f), Vector3.forward),    // Bazaar -> Pyramid Plateau
            (new Vector3(-18f, 0.05f, 4f), Vector3.left),      // Bazaar -> West Oasis
            (new Vector3(18f, 0.05f, 4f), Vector3.right),      // Bazaar -> East Oasis
            (new Vector3(-25f, 0.05f, 4f), Vector3.right),     // West Oasis -> Bazaar
            (new Vector3(25f, 0.05f, 4f), Vector3.left),       // East Oasis -> Bazaar
        };
        for (int i = 0; i < pads.Length; i++)
        {
            var g = new GameObject($"BoostPad_{i}");
            g.transform.SetParent(bp.transform, false);
            g.transform.position = pads[i].pos;
            Cyl("PadDisc", g.transform, Vector3.zero, new Vector3(3.4f, 0.08f, 3.4f), mTealGlow);
            var b = g.AddComponent<BoostPad>();
            b.boostDirection = pads[i].dir;
        }
    }

    private static void BuildBreakables(Transform parent)
    {
        var br = new GameObject("Breakables");
        br.transform.SetParent(parent, false);
        Vector3[] spots =
        {
            new Vector3(-7f, 0f, -8f), new Vector3(7f, 0f, -8f),
            new Vector3(-6f, 0f, 4f), new Vector3(6f, 0f, 4f),
            new Vector3(-16f, 0f, -12f), new Vector3(16f, 0f, -12f),
            new Vector3(-28f, 0f, -12f), new Vector3(28f, 0f, -12f),
            new Vector3(-28f, 0f, 12f), new Vector3(28f, 0f, 12f),
            new Vector3(-8f, 0f, 15f), new Vector3(8f, 0f, 15f),
            new Vector3(-8f, 1.6f, 29f), new Vector3(8f, 1.6f, 29f),
            new Vector3(0f, 1.6f, 36f), new Vector3(-20f, 0f, -29f),
            new Vector3(20f, 0f, -29f), new Vector3(0f, 0f, -34f),
        };
        for (int i = 0; i < spots.Length; i++)
        {
            var g = new GameObject($"Urn_{i}");
            g.transform.SetParent(br.transform, false);
            g.transform.position = spots[i];
            Sph("Body", g.transform, new Vector3(0f, 0.65f, 0f), new Vector3(1.1f, 1.25f, 1.1f), mUrn);
            Cyl("Neck", g.transform, new Vector3(0f, 1.3f, 0f), new Vector3(0.55f, 0.25f, 0.55f), mGold);
            g.AddComponent<BreakableProp>();
        }
    }

    private static GameObject BuildPeter(
        InputActionAsset inputAsset,
        out ArenaPlayer player,
        out OrbitingBagWeapon bagW,
        out CigarAuraWeapon cigarW,
        out PerfumePulseWeapon perfW,
        out AutoThrowWeapon throwW,
        out LightningStrikeWeapon lightW)
    {
        var root = new GameObject("PeterRubclub");
        root.transform.position = new Vector3(0f, 0.02f, -4f);

        var visual = new GameObject("VisualRoot");
        visual.transform.SetParent(root.transform, false);

        var torso = new GameObject("TorsoPivot");
        torso.transform.SetParent(visual.transform, false);
        torso.transform.localPosition = new Vector3(0f, 0.86f, 0f);

        Sph("Hoodie", torso.transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.70f, 0.78f, 0.54f), mShirt);
        Box("Pocket", torso.transform, new Vector3(0f, 0.02f, 0.23f), new Vector3(0.36f, 0.2f, 0.08f), mShade);
        var pack = Box("Backpack", torso.transform, new Vector3(0f, 0.22f, -0.34f), new Vector3(0.56f, 0.62f, 0.28f), mPack);
        Box("PackPocket", pack.transform, new Vector3(0f, -0.15f, -0.45f), new Vector3(0.7f, 0.45f, 0.35f), mOrange);

        var head = new GameObject("HeadPivot");
        head.transform.SetParent(torso.transform, false);
        head.transform.localPosition = new Vector3(0f, 0.62f, 0.02f);
        Sph("Head", head.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.54f, 0.50f, 0.50f), mSkin);
        Sph("HairCap", head.transform, new Vector3(0f, 0.34f, -0.04f), new Vector3(0.58f, 0.28f, 0.54f), mHair);
        Sph("HairTuft", head.transform, new Vector3(0.06f, 0.45f, 0.14f), new Vector3(0.24f, 0.16f, 0.26f), mHair)
            .transform.localRotation = Quaternion.Euler(22f, 15f, -10f);
        Sph("Nose", head.transform, new Vector3(0f, 0.16f, 0.28f), new Vector3(0.12f, 0.11f, 0.14f), mSkin);
        Box("GlassL", head.transform, new Vector3(-0.12f, 0.22f, 0.24f), new Vector3(0.15f, 0.11f, 0.05f), mShadow);
        Box("GlassR", head.transform, new Vector3(0.12f, 0.22f, 0.24f), new Vector3(0.15f, 0.11f, 0.05f), mShadow);

        var la = new GameObject("LeftArm"); la.transform.SetParent(torso.transform, false); la.transform.localPosition = new Vector3(-0.42f, 0.34f, 0f);
        Cyl("LSleeve", la.transform, new Vector3(0f, -0.22f, 0f), new Vector3(0.16f, 0.24f, 0.16f), mShirt);
        Sph("LHand", la.transform, new Vector3(0f, -0.46f, 0f), new Vector3(0.15f, 0.15f, 0.15f), mSkin);

        var ra = new GameObject("RightArm"); ra.transform.SetParent(torso.transform, false); ra.transform.localPosition = new Vector3(0.42f, 0.34f, 0f);
        Cyl("RSleeve", ra.transform, new Vector3(0f, -0.22f, 0f), new Vector3(0.16f, 0.24f, 0.16f), mShirt);
        Sph("RHand", ra.transform, new Vector3(0f, -0.46f, 0f), new Vector3(0.15f, 0.15f, 0.15f), mSkin);

        var ll = new GameObject("LeftLeg"); ll.transform.SetParent(visual.transform, false); ll.transform.localPosition = new Vector3(-0.18f, 0.65f, 0f);
        Cyl("LPant", ll.transform, new Vector3(0f, -0.28f, 0f), new Vector3(0.19f, 0.28f, 0.19f), mPants);
        Box("LShoe", ll.transform, new Vector3(0f, -0.58f, 0.08f), new Vector3(0.2f, 0.14f, 0.34f), mShoe);

        var rl = new GameObject("RightLeg"); rl.transform.SetParent(visual.transform, false); rl.transform.localPosition = new Vector3(0.18f, 0.65f, 0f);
        Cyl("RPant", rl.transform, new Vector3(0f, -0.28f, 0f), new Vector3(0.19f, 0.28f, 0.19f), mPants);
        Box("RShoe", rl.transform, new Vector3(0f, -0.58f, 0.08f), new Vector3(0.2f, 0.14f, 0.34f), mShoe);

        player = root.AddComponent<ArenaPlayer>();
        player.inputActions = inputAsset;
        player.visualRoot = visual.transform;
        player.torsoPivot = torso.transform;
        player.leftArm = la.transform;
        player.rightArm = ra.transform;
        player.leftLeg = ll.transform;
        player.rightLeg = rl.transform;
        player.backpack = pack.transform;

        bagW = root.AddComponent<OrbitingBagWeapon>();
        bagW.bagMaterialA = mBlue;
        bagW.bagMaterialB = mOrange;
        bagW.handleMaterial = mTrim;

        var cigarRing = Cyl("CigarRingVisual", root.transform, new Vector3(0f, 0.045f, 0f), new Vector3(5.2f, 0.01f, 5.2f), mOrange);
        cigarRing.SetActive(false);
        cigarW = root.AddComponent<CigarAuraWeapon>();
        cigarW.visualRing = cigarRing.transform;

        var perfRing = Cyl("PerfumePulseVisual", root.transform, new Vector3(0f, 0.12f, 0f), new Vector3(1f, 0.06f, 1f), mTealGlow);
        perfRing.SetActive(false);
        perfW = root.AddComponent<PerfumePulseWeapon>();
        perfW.pulseRing = perfRing.transform;

        throwW = root.AddComponent<AutoThrowWeapon>();
        throwW.zillaMaterial = mGold;
        throwW.bottleMaterial = mTealGlow;
        throwW.puddleMaterial = mTealGlow;
        throwW.boardingPassMaterial = mLight;

        lightW = root.AddComponent<LightningStrikeWeapon>();
        lightW.beamMaterial = mTealGlow;

        return root;
    }

    private static ParticleSystem BuildParticles(Transform parent)
    {
        var go = new GameObject("ArenaParticles");
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        var m = ps.main;
        m.playOnAwake = false; m.loop = false; m.startLifetime = 0.45f;
        m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
        m.startColor = Palette.AccentGold; m.gravityModifier = 1.4f; m.maxParticles = 140;
        var em = ps.emission; em.rateOverTime = 0f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mGold;
        return ps;
    }

    private static void BuildAmbientDust(Transform parent)
    {
        var go = new GameObject("DesertDustMotes");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 4f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        var m = ps.main;
        m.loop = true; m.playOnAwake = true; m.startLifetime = 7f; m.startSpeed = 0.8f;
        m.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.22f);
        m.startColor = Palette.WithAlpha(Palette.KeySun, 0.72f); m.maxParticles = 200;
        var em = ps.emission; em.rateOverTime = 30f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(88f, 8f, 88f);
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mGold;
    }

    private static RectTransform Panel(string name, Transform parent, Color bg, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool ray = true)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(Image));
        g.transform.SetParent(parent, false);
        var rt = g.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
        var img = g.GetComponent<Image>(); img.sprite = solidSprite; img.color = bg; img.raycastTarget = ray;
        return rt;
    }

    private static TextMeshProUGUI Txt(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        g.transform.SetParent(parent, false);
        var rt = g.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
        var tmp = g.GetComponent<TextMeshProUGUI>();
        tmp.font = tmpFont; tmp.text = text; tmp.fontSize = size; tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = align; tmp.color = color; tmp.raycastTarget = false;
        return tmp;
    }

    private static Button Btn(string name, Transform parent, string label, Color bg, Color fg, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, float fontSize = 26f)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        g.transform.SetParent(parent, false);
        var rt = g.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.anchoredPosition = pos; rt.sizeDelta = size;
        var img = g.GetComponent<Image>(); img.sprite = solidSprite; img.color = bg;
        var btn = g.GetComponent<Button>();
        var cb = btn.colors;
        cb.normalColor = Palette.LightText;
        cb.highlightedColor = Palette.Hex("#FFFFFF");
        cb.pressedColor = Palette.Hex("#C7C7C7");
        btn.colors = cb;
        Txt("Label", g.transform, label, fontSize, fg, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        return btn;
    }

    private static Slider MakeSlider(string name, Transform parent, Vector2 pos)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(Slider));
        g.transform.SetParent(parent, false);
        var rt = g.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(360f, 34f);
        Panel("Bg", g.transform, Palette.ShadowDark, new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), Vector2.zero, Vector2.zero, false);
        var fa = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
        fa.SetParent(g.transform, false); fa.anchorMin = new Vector2(0f, 0.25f); fa.anchorMax = new Vector2(1f, 0.75f); fa.offsetMin = Vector2.zero; fa.offsetMax = Vector2.zero;
        var fill = Panel("Fill", fa, Palette.AccentGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
        var ha = new GameObject("HandleArea", typeof(RectTransform)).GetComponent<RectTransform>();
        ha.SetParent(g.transform, false); ha.anchorMin = Vector2.zero; ha.anchorMax = Vector2.one; ha.offsetMin = Vector2.zero; ha.offsetMax = Vector2.zero;
        var handle = Panel("Handle", ha, Palette.LightText, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-12f, 0f), new Vector2(12f, 0f));
        var sl = g.GetComponent<Slider>();
        sl.targetGraphic = handle.GetComponent<Image>(); sl.fillRect = fill; sl.handleRect = handle;
        sl.minValue = 0f; sl.maxValue = 1f;
        return sl;
    }

    private static void BuildUI(Camera cam, ArenaDirector dir)
    {
        var cGO = new GameObject("ArenaCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var c = cGO.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceCamera;
        c.worldCamera = cam;
        c.planeDistance = 2.0f;
        var sc = cGO.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920f, 1080f);
        sc.matchWidthOrHeight = 0.5f;

        var ui = cGO.AddComponent<ArenaUI>();
        ui.director = dir;

        var paranoiaImg = Panel("ParanoiaOverlay", cGO.transform, Palette.WithAlpha(Palette.HazardRed, 0f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
        ui.paranoiaOverlay = paranoiaImg.GetComponent<Image>();

        var popups = new GameObject("Popups", typeof(RectTransform)).GetComponent<RectTransform>();
        popups.SetParent(cGO.transform, false);
        popups.anchorMin = Vector2.zero; popups.anchorMax = Vector2.one; popups.offsetMin = Vector2.zero; popups.offsetMax = Vector2.zero;
        ui.popupContainer = popups;

        var safe = new GameObject("SafeAreaRoot", typeof(RectTransform));
        safe.transform.SetParent(cGO.transform, false);
        var srt = safe.GetComponent<RectTransform>();
        srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
        ui.safeAreaFitter = safe.AddComponent<SafeAreaFitter>();

        // --- TITLE ---
        var title = Panel("TitlePanel", safe.transform, Palette.WithAlpha(Palette.ShadowDark, 0.14f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
        ui.titlePanel = title.gameObject;
        var tCard = Panel("TitleCard", title, Palette.WithAlpha(Palette.ShadowDark, 0.78f), new Vector2(0.18f, 0.56f), new Vector2(0.82f, 0.89f), Vector2.zero, Vector2.zero, false);
        Panel("GoldRule", tCard, Palette.AccentGold, new Vector2(0.20f, 0.27f), new Vector2(0.80f, 0.29f), Vector2.zero, Vector2.zero, false);
        Txt("Title", tCard, "LOST PASSENGER", 90f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.03f, 0.36f), new Vector2(0.97f, 0.88f), Vector2.zero, Vector2.zero);
        Txt("Sub", tCard, "GRAND CAIRO MAP  •  AIRPORT → BAZAAR → OASIS → PYRAMIDS", 24f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.26f), Vector2.zero, Vector2.zero);
        ui.playButton = Btn("PlayRunBtn", title, "PLAY RUN", Palette.PeterShirt, Palette.LightText, new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), new Vector2(-175f, 0f), new Vector2(310f, 84f), 32f);
        ui.openShopButton = Btn("OpenShopBtn", title, "2 ZILLA SHOP", Palette.PropTeal, Palette.LightText, new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), new Vector2(175f, 0f), new Vector2(310f, 84f), 28f);
        var pBg = Panel("PromptBg", title, Palette.WithAlpha(Palette.ShadowDark, 0.78f), new Vector2(0.18f, 0.09f), new Vector2(0.82f, 0.16f), Vector2.zero, Vector2.zero, false);
        ui.promptText = Txt("Prompt", pBg, "CLAIM 6 SHRINES  •  SMASH URNS  •  HIT BOOST PADS  •  BONK BOSSES", 19f, Palette.LightText, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // --- META SHOP ---
        var shop = Panel("MetaShopPanel", safe.transform, Palette.WithAlpha(Palette.ShadowDark, 0.88f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        ui.shopPanel = shop.gameObject;
        var shopCard = Panel("ShopCard", shop, Palette.PanelDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-360f, -260f), new Vector2(360f, 260f));
        Panel("ShopAccent", shopCard, Palette.AccentGold, new Vector2(0f, 0.96f), Vector2.one, Vector2.zero, Vector2.zero, false);
        Txt("ShopTitle", shopCard, "SPEND YOUR 2 ZILLA", 38f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero);
        ui.bankText = Txt("BankTxt", shopCard, "2 ZILLA BANK: 0", 24f, Palette.PropTealLight, TextAlignmentOptions.Center, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.82f), Vector2.zero, Vector2.zero);
        for (int i = 0; i < 5; i++)
        {
            var sb = Btn($"ShopBtn_{i}", shopCard, "...", Palette.WallPanel, Palette.LightText, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 92f - i * 62f), new Vector2(460f, 52f), 22f);
            ui.shopBuyButtons[i] = sb;
            ui.shopButtonLabels[i] = sb.GetComponentInChildren<TextMeshProUGUI>();
        }
        ui.closeShopButton = Btn("CloseShopBtn", shopCard, "BACK", Palette.PeterShirt, Palette.LightText, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -218f), new Vector2(240f, 54f), 24f);
        shop.gameObject.SetActive(false);

        // --- HUD ---
        var hud = new GameObject("HUDPanel", typeof(RectTransform)).GetComponent<RectTransform>();
        hud.SetParent(safe.transform, false);
        hud.anchorMin = Vector2.zero; hud.anchorMax = Vector2.one; hud.offsetMin = Vector2.zero; hud.offsetMax = Vector2.zero;
        ui.hudPanel = hud.gameObject;

        var xpBg = Panel("XpBarBg", hud, Palette.WithAlpha(Palette.ShadowDark, 0.9f), new Vector2(0.04f, 0.935f), new Vector2(0.88f, 0.975f), Vector2.zero, Vector2.zero, false);
        var xpFillRT = Panel("XpFill", xpBg, Palette.AccentGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
        var xpImg = xpFillRT.GetComponent<Image>(); xpImg.type = Image.Type.Filled; xpImg.fillMethod = Image.FillMethod.Horizontal; xpImg.fillAmount = 0f;
        ui.xpFill = xpImg;
        ui.levelText = Txt("LevelTxt", xpBg, "LVL 1", 22f, Palette.LightText, TextAlignmentOptions.Left, new Vector2(0.01f, 0f), new Vector2(0.15f, 1f), Vector2.zero, Vector2.zero);

        var centerBox = Panel("TimerScoreBox", hud, Palette.WithAlpha(Palette.PanelDark, 0.88f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-210f, -152f), new Vector2(210f, -78f), false);
        ui.timerText = Txt("Timer", centerBox, "01:55", 40f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0f, 0.34f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        ui.killsText = Txt("Kills", centerBox, "KILLS 0", 18f, Palette.LightText, TextAlignmentOptions.Left, new Vector2(0.06f, 0f), new Vector2(0.48f, 0.42f), Vector2.zero, Vector2.zero);
        ui.scoreText = Txt("Score", centerBox, "LEGEND 0", 18f, Palette.PropTealLight, TextAlignmentOptions.Right, new Vector2(0.5f, 0f), new Vector2(0.94f, 0.42f), Vector2.zero, Vector2.zero);

        // Live Corner MINIMAP!
        var miniBg = Panel("MinimapBg", hud, Palette.WithAlpha(Palette.ShadowDark, 0.88f),
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-220f, -290f), new Vector2(-24f, -94f), false);
        Panel("MiniPyramids", miniBg, Palette.WithAlpha(Palette.AccentGold, 0.32f), new Vector2(0.12f, 0.72f), new Vector2(0.88f, 0.96f), Vector2.zero, Vector2.zero, false);
        Panel("MiniAirport", miniBg, Palette.WithAlpha(Palette.SkyMorning, 0.28f), new Vector2(0.12f, 0.04f), new Vector2(0.88f, 0.32f), Vector2.zero, Vector2.zero, false);
        Panel("MiniOasisW", miniBg, Palette.WithAlpha(Palette.PropTealLight, 0.45f), new Vector2(0.04f, 0.42f), new Vector2(0.24f, 0.65f), Vector2.zero, Vector2.zero, false);
        Panel("MiniOasisE", miniBg, Palette.WithAlpha(Palette.PropTealLight, 0.45f), new Vector2(0.76f, 0.42f), new Vector2(0.96f, 0.65f), Vector2.zero, Vector2.zero, false);
        var pDot = Panel("PeterDot", miniBg, Palette.PeterShirt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-6f, -6f), new Vector2(6f, 6f), false);
        var bDot = Panel("BossDot", miniBg, Palette.HazardRed, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-8f, -8f), new Vector2(8f, 8f), false);
        bDot.gameObject.SetActive(false);
        var mini = miniBg.gameObject.AddComponent<MinimapUI>();
        mini.mapRect = miniBg;
        mini.peterDot = pDot;
        mini.bossDot = bDot;
        mini.dotSprite = solidSprite;
        mini.worldHalfExtent = 44f;

        var bossRoot = Panel("BossBarRoot", hud, Palette.WithAlpha(Palette.ShadowDark, 0.92f), new Vector2(0.28f, 0.72f), new Vector2(0.72f, 0.768f), Vector2.zero, Vector2.zero, false);
        Txt("BossName", bossRoot, "BOSS ACTIVE!", 18f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0f, 1.0f), new Vector2(1f, 1.75f), Vector2.zero, Vector2.zero);
        var bFillRT = Panel("BossFill", bossRoot, Palette.HazardRed, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f), false);
        var bImg = bFillRT.GetComponent<Image>(); bImg.type = Image.Type.Filled; bImg.fillMethod = Image.FillMethod.Horizontal; bImg.fillAmount = 1f;
        ui.bossHpFill = bImg;
        ui.bossBarRoot = bossRoot.gameObject;
        bossRoot.gameObject.SetActive(false);

        var hpBox = Panel("HpBox", hud, Palette.WithAlpha(Palette.PanelDark, 0.9f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 28f), new Vector2(420f, 118f), false);
        ui.hpText = Txt("HpTxt", hpBox, "HP 100/100", 20f, Palette.LightText, TextAlignmentOptions.Left, new Vector2(0f, 0.56f), new Vector2(1f, 1f), new Vector2(16f, 0f), Vector2.zero);
        var hpBg = Panel("HpBg", hpBox, Palette.ShadowDark, new Vector2(0f, 0f), new Vector2(1f, 0.48f), new Vector2(16f, 12f), new Vector2(-16f, -4f), false);
        var hpFillRT = Panel("HpFill", hpBg, Palette.PeterShirt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
        var hpImg = hpFillRT.GetComponent<Image>(); hpImg.type = Image.Type.Filled; hpImg.fillMethod = Image.FillMethod.Horizontal; hpImg.fillAmount = 1f;
        ui.hpFill = hpImg;

        var relBg = Panel("RelicsBg", hud, Palette.WithAlpha(Palette.PanelDark, 0.85f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-580f, 28f), new Vector2(-28f, 76f), false);
        ui.relicsText = Txt("Relics", relBg, "DMG x1.0  CRIT 8%  SHRINES:6", 19f, Palette.AccentGold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        var dashBg = Panel("DashBg", hud, Palette.WithAlpha(Palette.PanelDark, 0.85f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 128f), new Vector2(310f, 170f), false);
        ui.dashText = Txt("DashTxt", dashBg, "SPACE: DASH READY!", 18f, Palette.PropTealLight, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        ui.comboText = Txt("ComboTxt", hud, "x5 COMBO!", 42f, Palette.AccentGold, TextAlignmentOptions.Right,
            new Vector2(0.65f, 0.62f), new Vector2(0.84f, 0.72f), Vector2.zero, Vector2.zero);
        ui.comboText.gameObject.SetActive(false);

        ui.pauseButton = Btn("PauseBtn", hud, "II", Palette.PanelDark, Palette.LightText, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-68f, -52f), new Vector2(80f, 76f), 28f);

        // --- LEVEL UP ---
        var lvlPanel = Panel("LevelUpPanel", safe.transform, Palette.WithAlpha(Palette.ShadowDark, 0.82f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        ui.levelUpPanel = lvlPanel.gameObject;
        Txt("LvlHeader", lvlPanel, "LEVEL UP! PICK PETER'S NEXT MISTAKE", 46f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.1f, 0.74f), new Vector2(0.9f, 0.86f), Vector2.zero, Vector2.zero);
        float[] xs = { -420f, 0f, 420f };
        for (int i = 0; i < 3; i++)
        {
            var cardBtn = Btn($"Card_{i}", lvlPanel, "", Palette.PanelDark, Palette.LightText, new Vector2(0.5f, 0.46f), new Vector2(0.5f, 0.46f), new Vector2(xs[i], 0f), new Vector2(360f, 380f), 20f);
            var accent = Panel("Accent", cardBtn.transform, Palette.AccentGold, new Vector2(0f, 0.94f), Vector2.one, Vector2.zero, Vector2.zero, false);
            var tag = Txt("Tag", cardBtn.transform, "WEAPON", 20f, Palette.PropTealLight, TextAlignmentOptions.Center, new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.91f), Vector2.zero, Vector2.zero);
            var titleT = Txt("Title", cardBtn.transform, "2 ZILLA", 30f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.06f, 0.52f), new Vector2(0.94f, 0.78f), Vector2.zero, Vector2.zero);
            var desc = Txt("Desc", cardBtn.transform, "...", 22f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.50f), Vector2.zero, Vector2.zero);
            Txt("ClickHint", cardBtn.transform, "CLICK TO EQUIP", 16f, Palette.MutedText, TextAlignmentOptions.Center, new Vector2(0f, 0.03f), new Vector2(1f, 0.12f), Vector2.zero, Vector2.zero);
            ui.cardButtons[i] = cardBtn; ui.cardAccentBars[i] = accent.GetComponent<Image>();
            ui.cardTags[i] = tag; ui.cardTitles[i] = titleT; ui.cardDescs[i] = desc;
        }
        lvlPanel.gameObject.SetActive(false);

        // --- PAUSE ---
        var pPanel = Panel("PausePanel", safe.transform, Palette.WithAlpha(Palette.ShadowDark, 0.78f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        ui.pausePanel = pPanel.gameObject;
        var pCard = Panel("PauseCard", pPanel, Palette.PanelDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-240f, -200f), new Vector2(240f, 200f));
        Txt("PTitle", pCard, "PAUSED", 46f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0f, 0.72f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);
        ui.resumeButton = Btn("ResumeBtn", pCard, "RESUME", Palette.PropTeal, Palette.LightText, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 36f), new Vector2(320f, 64f));
        ui.openSettingsButton = Btn("SetBtn", pCard, "SETTINGS", Palette.WallPanel, Palette.LightText, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), new Vector2(320f, 64f));
        ui.pauseRestartButton = Btn("RestBtn", pCard, "RESTART RUN", Palette.HazardOrange, Palette.ShadowDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -124f), new Vector2(320f, 64f));
        pPanel.gameObject.SetActive(false);

        // --- SETTINGS ---
        var sPanel = Panel("SettingsPanel", safe.transform, Palette.WithAlpha(Palette.ShadowDark, 0.82f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        ui.settingsPanel = sPanel.gameObject;
        var sCard = Panel("SetCard", sPanel, Palette.PanelDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280f, -200f), new Vector2(280f, 200f));
        Txt("STitle", sCard, "SETTINGS", 42f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0f, 0.78f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero);
        Txt("ML", sCard, "AMBIENT / MUSIC", 22f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0f, 0.58f), new Vector2(1f, 0.70f), Vector2.zero, Vector2.zero);
        ui.musicSlider = MakeSlider("MusicSlider", sCard, new Vector2(0f, 28f));
        Txt("SL", sCard, "SFX", 22f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0f, 0.32f), new Vector2(1f, 0.44f), Vector2.zero, Vector2.zero);
        ui.sfxSlider = MakeSlider("SfxSlider", sCard, new Vector2(0f, -64f));
        ui.closeSettingsButton = Btn("CloseSet", sCard, "BACK", Palette.PropTeal, Palette.LightText, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -140f), new Vector2(240f, 58f));
        sPanel.gameObject.SetActive(false);

        // --- ENDED ---
        var ePanel = Panel("EndedPanel", safe.transform, Palette.WithAlpha(Palette.ShadowDark, 0.84f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        ui.endedPanel = ePanel.gameObject;
        var eCard = Panel("EndCard", ePanel, Palette.PanelDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-390f, -190f), new Vector2(390f, 230f));
        Panel("EndAccent", eCard, Palette.AccentGold, new Vector2(0f, 0.96f), Vector2.one, Vector2.zero, Vector2.zero, false);
        ui.endHeadlineText = Txt("EndHead", eCard, "SURVIVED CAIRO!", 56f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.64f), new Vector2(0.95f, 0.92f), Vector2.zero, Vector2.zero);
        ui.endRankText = Txt("EndRank", eCard, "S-TIER: CAIRO LEGEND", 30f, Palette.PropTealLight, TextAlignmentOptions.Center, new Vector2(0.05f, 0.42f), new Vector2(0.95f, 0.64f), Vector2.zero, Vector2.zero);
        ui.endStatsText = Txt("EndStats", eCard, "", 22f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.40f), Vector2.zero, Vector2.zero);
        ui.restartButton = Btn("OneMoreRunBtn", ePanel, "ONE MORE RUN", Palette.PeterShirt, Palette.LightText, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -255f), new Vector2(340f, 76f), 28f);
        ePanel.gameObject.SetActive(false);

        hud.gameObject.SetActive(false);
        title.gameObject.SetActive(true);
    }
}

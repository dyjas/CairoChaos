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

public static class BuildArena
{
    private const string ScenePath = "Assets/Scenes/LostPassenger_Arena.unity";
    private const string MatFolder = "Assets/Materials";
    private const string SolidSpritePath = "Assets/Data/SolidUI.png";

    private static Material mSandFloor, mPlazaTile, mWall, mTrim, mPyramid, mPalmTrunk, mPalmLeaf;
    private static Material mShirt, mShade, mSkin, mHair, mPants, mPack, mShoe, mShadow;
    private static Material mTeal, mTealGlow, mGold, mOrange, mRed, mLight, mBlue, mPlum, mWhite, mPupil, mBoss;
    private static Sprite solidSprite;
    private static TMP_FontAsset tmpFont;

    public static string All()
    {
        tmpFont = TMP_Settings.defaultFontAsset;
        solidSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SolidSpritePath);
        CreateArenaMaterials();

        var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        SetupAtmosphere();
        var cam = SetupCamera(out ArenaCameraRig camRig);

        var env = new GameObject("Environment_CairoPlaza");
        BuildPlaza(env.transform);

        var peterRoot = BuildPeter(inputAsset, out ArenaPlayer peter, out OrbitingBagWeapon bagW, out CigarAuraWeapon cigarW, out PerfumePulseWeapon perfW, out AutoThrowWeapon throwW, out LightningStrikeWeapon lightW);
        camRig.target = peterRoot.transform;

        // Systems
        var sys = new GameObject("ArenaSystems");
        sys.AddComponent<ProceduralAudio>();

        var dir = sys.AddComponent<ArenaDirector>();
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
        return "Built LostPassenger_Arena cleanly at " + ScenePath;
    }

    private static Material MakeToon(string name, Color color, bool outline = true, float outlineWidth = 0.032f, Color? emission = null, Color? rimColor = null, float rimIntensity = 0.45f)
    {
        string path = $"{MatFolder}/MatToon_{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("LostPassenger/ComicToon");
        if (shader == null) throw new System.Exception("LostPassenger/ComicToon shader missing!");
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
        mat.SetFloat("_RimIntensity", outline ? rimIntensity : 0.0f);
        mat.SetColor("_EmissionColor", emission ?? Palette.Clear);
        mat.SetColor("_OutlineColor", Palette.Hex("#1A1F2B"));
        mat.SetFloat("_OutlineWidth", outlineWidth);
        mat.SetFloat("_UseOutline", outline ? 1f : 0f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material MakeLit(string name, Color color, float smooth = 0.25f, float metallic = 0f, Color? emission = null)
    {
        return MakeToon(name, color, outline: false, outlineWidth: 0f, emission: emission);
    }

    private static void CreateArenaMaterials()
    {
        mSandFloor = MakeToon("SandFloor", Palette.Hex("#EDD096"), outline: false);
        mPlazaTile = MakeToon("PlazaTile", Palette.Hex("#DBB778"), outline: false);
        mWall = MakeToon("Wall", Palette.Hex("#435A73"), outline: true, 0.025f);
        mTrim = MakeToon("Trim", Palette.Hex("#263547"), outline: true, 0.024f);
        mPyramid = MakeToon("Pyramid", Palette.Hex("#DF9E46"), outline: true, 0.022f, rimColor: Palette.Hex("#FFE08A"), rimIntensity: 0.5f);
        mPalmTrunk = MakeToon("PalmTrunk", Palette.Hex("#8B5E3C"), outline: true, 0.03f);
        mPalmLeaf = MakeToon("PalmLeaf", Palette.Hex("#3FA36C"), outline: true, 0.03f, rimColor: Palette.Hex("#9CF0B2"));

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
        RenderSettings.fogStartDistance = 38f;
        RenderSettings.fogEndDistance = 120f;

        var sunGO = new GameObject("Key Sun (Cairo)");
        var sun = sunGO.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = Palette.KeySun;
        sun.intensity = 1.3f;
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
        cam.farClipPlane = 240f;
        cam.fieldOfView = 52f;
        go.AddComponent<AudioListener>();
        var uacd = go.AddComponent<UniversalAdditionalCameraData>();
        uacd.renderPostProcessing = true;
        uacd.volumeLayerMask = 1;
        rig = go.AddComponent<ArenaCameraRig>();
        go.transform.position = new Vector3(-4.5f, 6.2f, -10.5f);
        go.transform.LookAt(new Vector3(0f, 1.4f, 1.5f));
        return cam;
    }

    private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool col = false)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!col) Object.DestroyImmediate(g.GetComponent<Collider>());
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
        tmp.font = tmpFont;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.rectTransform.sizeDelta = rect;
    }

    private static void BuildPlaza(Transform parent)
    {
        // Wide golden desert surround + crisp Cairo plaza courtyard
        Box("DesertBase", parent, new Vector3(0f, -0.55f, 10f), new Vector3(170f, 0.5f, 170f), mPyramid);
        Box("ArenaFloor", parent, new Vector3(0f, -0.25f, 0f), new Vector3(45f, 0.5f, 45f), mSandFloor, true);
        // Subtle alternating sandstone checker paving so movement & speed read richly!
        var mChecker = MakeLit("SandChecker", Palette.Hex("#D8B886"), 0.14f);
        for (int ix = -4; ix <= 4; ix++)
        {
            for (int iz = -4; iz <= 4; iz++)
            {
                if (((ix + iz) & 1) == 0) continue;
                Box($"Tile_{ix}_{iz}", parent, new Vector3(ix * 4.8f, 0.006f, iz * 4.8f), new Vector3(4.5f, 0.012f, 4.5f), mChecker);
            }
        }
        // Ornate woven Cairo bazaar rugs
        var mRugRed = MakeLit("RugRed", Palette.Hex("#A33A3A"), 0.05f);
        Box("RugWest", parent, new Vector3(-9.5f, 0.02f, 9f), new Vector3(5.5f, 0.02f, 10f), mRugRed);
        Box("RugWestTrim", parent, new Vector3(-9.5f, 0.025f, 9f), new Vector3(4.7f, 0.02f, 9.2f), mGold);
        Box("RugEast", parent, new Vector3(9.5f, 0.02f, -6f), new Vector3(5.5f, 0.02f, 9f), mTeal);
        Box("RugEastTrim", parent, new Vector3(9.5f, 0.025f, -6f), new Vector3(4.7f, 0.02f, 8.2f), mGold);

        // Subtle plaza cross paths & center tile ring for motion reference!
        Box("CrossZ", parent, new Vector3(0f, 0.015f, 0f), new Vector3(5.5f, 0.02f, 44f), mPlazaTile);
        Box("CrossX", parent, new Vector3(0f, 0.015f, 0f), new Vector3(44f, 0.02f, 5.5f), mPlazaTile);
        Cyl("CenterRing", parent, new Vector3(0f, 0.02f, 0f), new Vector3(8.5f, 0.02f, 8.5f), mTrim);
        Cyl("CenterInner", parent, new Vector3(0f, 0.03f, 0f), new Vector3(7.6f, 0.02f, 7.6f), mPlazaTile);

        // Corner Egyptian Obelisks with glowing gold caps!
        Vector3[] obPos = {
            new Vector3(-16.5f, 0f, 16.5f), new Vector3(16.5f, 0f, 16.5f),
            new Vector3(-16.5f, 0f, -16.5f), new Vector3(16.5f, 0f, -16.5f)
        };
        foreach (var op in obPos)
        {
            Box("ObBase", parent, op + Vector3.up * 0.6f, new Vector3(2.2f, 1.2f, 2.2f), mTrim);
            Box("ObShaft", parent, op + Vector3.up * 3.8f, new Vector3(1.1f, 5.6f, 1.1f), mPlazaTile);
            Box("ObBand", parent, op + Vector3.up * 5.2f, new Vector3(1.25f, 0.35f, 1.25f), mTeal);
            Sph("ObCap", parent, op + Vector3.up * 6.9f, new Vector3(1.2f, 1.4f, 1.2f), mGold);
        }

        // Glowing Cairo bazaar lanterns along the perimeter walls
        for (float lx = -16f; lx <= 16f; lx += 8f)
        {
            Box($"PostN_{lx}", parent, new Vector3(lx, 2.6f, 22.3f), new Vector3(0.22f, 3.6f, 0.22f), mTrim);
            Sph($"LampN_{lx}", parent, new Vector3(lx, 4.45f, 22.3f), new Vector3(0.75f, 0.9f, 0.75f), mGold);
        }

        // Low stylized courtyard walls with cheeky Cairo/Airport stalls
        Box("WallNorth", parent, new Vector3(0f, 0.9f, 22.8f), new Vector3(46f, 1.8f, 0.8f), mTrim);
        Box("WallSouth", parent, new Vector3(0f, 0.9f, -22.8f), new Vector3(46f, 1.8f, 0.8f), mTrim);
        Box("WallWest", parent, new Vector3(-22.8f, 0.9f, 0f), new Vector3(0.8f, 1.8f, 46f), mTrim);
        Box("WallEast", parent, new Vector3(22.8f, 0.9f, 0f), new Vector3(0.8f, 1.8f, 46f), mTrim);

        // Landmark stalls along north edge (story easter eggs!)
        BuildStall(parent, "Stall_USD", new Vector3(-11f, 0f, 21f), mOrange, "NO USD!");
        BuildStall(parent, "Stall_Pita", new Vector3(0f, 0f, 21f), mGold, "FREE PITA");
        BuildStall(parent, "Stall_WC", new Vector3(11f, 0f, 21f), mTealGlow, "WC / TOILET");

        // Corner palm trees for silhouette charm & depth!
        Vector3[] palms = {
            new Vector3(-19f, 0f, 19f), new Vector3(19f, 0f, 19f),
            new Vector3(-19f, 0f, -19f), new Vector3(19f, 0f, -19f),
            new Vector3(-19f, 0f, 0f), new Vector3(19f, 0f, 0f),
        };
        foreach (var p in palms)
        {
            Cyl("Trunk", parent, p + Vector3.up * 2.4f, new Vector3(0.55f, 2.4f, 0.55f), mPalmTrunk);
            Sph("LeafA", parent, p + new Vector3(0f, 4.9f, 0f), new Vector3(3.6f, 1.1f, 1.4f), mPalmLeaf);
            Sph("LeafB", parent, p + new Vector3(0f, 4.9f, 0f), new Vector3(1.4f, 1.1f, 3.6f), mPalmLeaf);
            Sph("Crown", parent, p + new Vector3(0f, 5.4f, 0f), new Vector3(1.7f, 1.3f, 1.7f), mPalmLeaf);
        }

        // Giant low-poly PYRAMIDS on the sunlit horizon!
        BuildPyramid(parent, "GreatPyramid", new Vector3(-16f, -0.3f, 52f), 26f, 20f);
        BuildPyramid(parent, "MiddlePyramid", new Vector3(16f, -0.3f, 48f), 20f, 15.5f);
        BuildPyramid(parent, "SmallPyramid", new Vector3(34f, -0.3f, 44f), 13f, 10f);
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
        MakeSign("SignTxt", g.transform, new Vector3(0f, 3.1f, -1.78f), Quaternion.identity, label, Palette.AccentGold, 4.0f, new Vector2(4.4f, 0.8f));
    }

    private static void BuildPyramid(Transform parent, string name, Vector3 pos, float baseSize, float height)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        // Stepped crisp stylized pyramid using rotated boxes (clean silhouette, zero custom mesh needed!)
        int layers = 7;
        for (int i = 0; i < layers; i++)
        {
            float t = (float)i / layers;
            float w = Mathf.Lerp(baseSize, 1.8f, t);
            float h = height / layers;
            Box($"L{i}", g.transform, new Vector3(0f, h * (i + 0.5f), 0f), new Vector3(w, h + 0.08f, w), mPyramid);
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
        root.transform.position = new Vector3(0f, 0.02f, 0f);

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

        // Weapons attached directly to Peter
        bagW = root.AddComponent<OrbitingBagWeapon>();
        bagW.bagMaterialA = mBlue;
        bagW.bagMaterialB = mOrange;
        bagW.handleMaterial = mTrim;

        var cigarMat = MakeLit("CigarAura", Palette.Hex("#FF7B29"), 0.2f, 0f, Palette.Hex("#FF6600") * 0.4f);
        var cigarRing = Cyl("CigarRingVisual", root.transform, new Vector3(0f, 0.045f, 0f), new Vector3(5.2f, 0.01f, 5.2f), cigarMat);
        cigarRing.SetActive(false);
        cigarW = root.AddComponent<CigarAuraWeapon>();
        cigarW.visualRing = cigarRing.transform;

        var perfRing = Cyl("PerfumePulseVisual", root.transform, new Vector3(0f, 0.12f, 0f), new Vector3(1f, 0.06f, 1f), mTealGlow);
        perfRing.SetActive(false);
        perfW = root.AddComponent<PerfumePulseWeapon>();
        perfW.pulseRing = perfRing.transform;

        var puddleMat = MakeLit("BottlePuddle", Palette.Hex("#3BF0DC"), 0.75f, 0f, Palette.Hex("#3BF0DC") * 0.55f);

        throwW = root.AddComponent<AutoThrowWeapon>();
        throwW.zillaMaterial = mGold;
        throwW.bottleMaterial = mTealGlow;
        throwW.puddleMaterial = puddleMat;
        throwW.boardingPassMaterial = mLight;

        lightW = root.AddComponent<LightningStrikeWeapon>();
        lightW.beamMaterial = mTealGlow;

        return root;
    }

    private static void BuildAmbientDust(Transform parent)
    {
        var go = new GameObject("DesertDustMotes");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 3.5f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        var m = ps.main;
        m.loop = true;
        m.playOnAwake = true;
        m.startLifetime = 6f;
        m.startSpeed = 0.7f;
        m.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        m.startColor = Palette.WithAlpha(Palette.KeySun, 0.7f);
        m.maxParticles = 140;
        var em = ps.emission; em.rateOverTime = 24f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(44f, 6f, 44f);
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mGold;
    }

    private static ParticleSystem BuildParticles(Transform parent)
    {
        var go = new GameObject("ArenaParticles");
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        var m = ps.main;
        m.playOnAwake = false;
        m.loop = false;
        m.startLifetime = 0.45f;
        m.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
        m.startColor = Palette.AccentGold;
        m.gravityModifier = 1.4f;
        m.maxParticles = 120;
        var em = ps.emission; em.rateOverTime = 0f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mGold;
        return ps;
    }

    private static RectTransform Panel(string name, Transform parent, Color bg, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool ray = true)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(Image));
        g.transform.SetParent(parent, false);
        var rt = g.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
        var img = g.GetComponent<Image>();
        img.sprite = solidSprite; img.color = bg; img.raycastTarget = ray;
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
        var title = Panel("TitlePanel", safe.transform, Palette.WithAlpha(Palette.ShadowDark, 0.16f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
        ui.titlePanel = title.gameObject;
        var tCard = Panel("TitleCard", title, Palette.WithAlpha(Palette.ShadowDark, 0.78f), new Vector2(0.18f, 0.56f), new Vector2(0.82f, 0.89f), Vector2.zero, Vector2.zero, false);
        Panel("GoldRule", tCard, Palette.AccentGold, new Vector2(0.20f, 0.27f), new Vector2(0.80f, 0.29f), Vector2.zero, Vector2.zero, false);
        Txt("Title", tCard, "LOST PASSENGER", 90f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.03f, 0.36f), new Vector2(0.97f, 0.88f), Vector2.zero, Vector2.zero);
        Txt("Sub", tCard, "CAIRO CHAOS ROGUELIKE  •  SURVIVE THE TRIP", 26f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.26f), Vector2.zero, Vector2.zero);
        ui.playButton = Btn("PlayRunBtn", title, "PLAY RUN", Palette.PeterShirt, Palette.LightText, new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), new Vector2(-175f, 0f), new Vector2(310f, 84f), 32f);
        ui.openShopButton = Btn("OpenShopBtn", title, "2 ZILLA SHOP", Palette.PropTeal, Palette.LightText, new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), new Vector2(175f, 0f), new Vector2(310f, 84f), 28f);
        var pBg = Panel("PromptBg", title, Palette.WithAlpha(Palette.ShadowDark, 0.78f), new Vector2(0.20f, 0.09f), new Vector2(0.80f, 0.16f), Vector2.zero, Vector2.zero, false);
        ui.promptText = Txt("Prompt", pBg, "BONK SCAMMERS  •  COLLECT 2 ZILLA  •  DON'T BUY SPARKLING WATER", 20f, Palette.LightText, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // --- META SHOP OVERLAY ---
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

        // Top XP Bar (full width classic survivor feel!)
        var xpBg = Panel("XpBarBg", hud, Palette.WithAlpha(Palette.ShadowDark, 0.9f), new Vector2(0.04f, 0.935f), new Vector2(0.90f, 0.975f), Vector2.zero, Vector2.zero, false);
        var xpFillRT = Panel("XpFill", xpBg, Palette.AccentGold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
        var xpImg = xpFillRT.GetComponent<Image>(); xpImg.type = Image.Type.Filled; xpImg.fillMethod = Image.FillMethod.Horizontal; xpImg.fillAmount = 0f;
        ui.xpFill = xpImg;
        ui.levelText = Txt("LevelTxt", xpBg, "LVL 1", 22f, Palette.LightText, TextAlignmentOptions.Left, new Vector2(0.01f, 0f), new Vector2(0.15f, 1f), Vector2.zero, Vector2.zero);

        // Timer & Score pill
        var centerBox = Panel("TimerScoreBox", hud, Palette.WithAlpha(Palette.PanelDark, 0.88f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-210f, -152f), new Vector2(210f, -78f), false);
        ui.timerText = Txt("Timer", centerBox, "01:50", 40f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0f, 0.34f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        ui.killsText = Txt("Kills", centerBox, "KILLS 0", 18f, Palette.LightText, TextAlignmentOptions.Left, new Vector2(0.06f, 0f), new Vector2(0.48f, 0.42f), Vector2.zero, Vector2.zero);
        ui.scoreText = Txt("Score", centerBox, "LEGEND 0", 18f, Palette.PropTealLight, TextAlignmentOptions.Right, new Vector2(0.5f, 0f), new Vector2(0.94f, 0.42f), Vector2.zero, Vector2.zero);

        // Boss HP bar
        var bossRoot = Panel("BossBarRoot", hud, Palette.WithAlpha(Palette.ShadowDark, 0.92f), new Vector2(0.28f, 0.80f), new Vector2(0.72f, 0.855f), Vector2.zero, Vector2.zero, false);
        Txt("BossName", bossRoot, "BOSS: $10 CIG HUSTLER", 18f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0f, 0.45f), new Vector2(1f, 1.25f), Vector2.zero, Vector2.zero);
        var bFillRT = Panel("BossFill", bossRoot, Palette.HazardRed, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f), false);
        var bImg = bFillRT.GetComponent<Image>(); bImg.type = Image.Type.Filled; bImg.fillMethod = Image.FillMethod.Horizontal; bImg.fillAmount = 1f;
        ui.bossHpFill = bImg;
        ui.bossBarRoot = bossRoot.gameObject;
        bossRoot.gameObject.SetActive(false);

        // Bottom-left HP bar + stats
        var hpBox = Panel("HpBox", hud, Palette.WithAlpha(Palette.PanelDark, 0.9f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 28f), new Vector2(420f, 118f), false);
        ui.hpText = Txt("HpTxt", hpBox, "HP 100/100", 20f, Palette.LightText, TextAlignmentOptions.Left, new Vector2(0f, 0.56f), new Vector2(1f, 1f), new Vector2(16f, 0f), Vector2.zero);
        var hpBg = Panel("HpBg", hpBox, Palette.ShadowDark, new Vector2(0f, 0f), new Vector2(1f, 0.48f), new Vector2(16f, 12f), new Vector2(-16f, -4f), false);
        var hpFillRT = Panel("HpFill", hpBg, Palette.PeterShirt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
        var hpImg = hpFillRT.GetComponent<Image>(); hpImg.type = Image.Type.Filled; hpImg.fillMethod = Image.FillMethod.Horizontal; hpImg.fillAmount = 1f;
        ui.hpFill = hpImg;

        var relBg = Panel("RelicsBg", hud, Palette.WithAlpha(Palette.PanelDark, 0.85f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-560f, 28f), new Vector2(-28f, 76f), false);
        ui.relicsText = Txt("Relics", relBg, "DMG x1.0  CRIT 8%  SPD x1.0", 19f, Palette.AccentGold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        var dashBg = Panel("DashBg", hud, Palette.WithAlpha(Palette.PanelDark, 0.85f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 128f), new Vector2(310f, 170f), false);
        ui.dashText = Txt("DashTxt", dashBg, "SPACE: DASH READY!", 18f, Palette.PropTealLight, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        ui.comboText = Txt("ComboTxt", hud, "x5 COMBO!", 42f, Palette.AccentGold, TextAlignmentOptions.Right,
            new Vector2(0.70f, 0.78f), new Vector2(0.97f, 0.88f), Vector2.zero, Vector2.zero);
        ui.comboText.gameObject.SetActive(false);

        ui.pauseButton = Btn("PauseBtn", hud, "II", Palette.PanelDark, Palette.LightText, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-68f, -52f), new Vector2(80f, 76f), 28f);

        // --- LEVEL UP 3-CARD PICKER ---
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
            ui.cardButtons[i] = cardBtn;
            ui.cardAccentBars[i] = accent.GetComponent<Image>();
            ui.cardTags[i] = tag;
            ui.cardTitles[i] = titleT;
            ui.cardDescs[i] = desc;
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

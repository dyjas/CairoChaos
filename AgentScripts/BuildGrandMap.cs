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
    private const string TexFolder = "Assets/Textures";
    private const string SolidSpritePath = "Assets/Data/SolidUI.png";

    private static Material mSandFloor, mSandChecker, mPlazaTile, mAirportFloor, mAirportLane, mWall, mTrim;
    private static Material mPyramid, mPalmTrunk, mPalmLeaf, mRugRed, mOasisWater, mUrn;
    private static Material mShirt, mShade, mSkin, mHair, mPants, mPack, mShoe, mShadow;
    private static Material mPeterTieDye, mPeterTee, mPeterDenim, mPeterCap, mPeterCapPatch, mPeterHair, mPeterBeard, mPeterBag, mPeterBagTrim, mPeterLens, mPeterFilter, mPeterEmber, mPeterBottleCap;
    private static Material mPeterKeffiyeh, mPeterKeffiyehBand, mPeterFlatCap, mPeterTank, mPeterJorts;
    private static Material mSellerShirt, mSellerSkin, mSellerLanyard, mSellerTote, mSellerRed;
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
        BuildBouncyAwnings(env.transform);
        BuildBreakables(env.transform);

        var peterRoot = BuildPeter(inputAsset, out ArenaPlayer peter, out OrbitingBagWeapon bagW, out CigarAuraWeapon cigarW, out PerfumePulseWeapon perfW, out AutoThrowWeapon throwW, out LightningStrikeWeapon lightW);
        peterRoot.transform.position = new Vector3(0f, 0.02f, 2f);
        camRig.target = peterRoot.transform;
        camRig.inputActions = inputAsset;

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
        dir.sellerShirtMat = mSellerShirt;
        dir.sellerSkinMat = mSellerSkin;
        dir.sellerJeansMat = mPeterDenim;
        dir.sellerLanyardMat = mSellerLanyard;
        dir.sellerToteMat = mSellerTote;
        dir.sellerCapBlackMat = mPeterCap;
        dir.sellerPatchRedMat = mSellerRed;

        var previewStage = BuildSkinPreviewStage(peterRoot, out Camera previewCam, out Transform previewPivot, out PeterSkinApplier previewApplier, out RenderTexture previewRT);
        BuildUI(cam, dir, previewCam, previewPivot, previewApplier, previewRT);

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
        mat.SetTexture("_MainTex", Texture2D.whiteTexture);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material MakeTexturedToon(string name, Texture2D tex, float outlineWidth = 0.032f, float rimIntensity = 0.45f)
    {
        var mat = MakeToon(name, Color.white, outline: true, outlineWidth: outlineWidth, rimIntensity: rimIntensity);
        mat.SetTexture("_MainTex", tex);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Texture2D SavePngTexture(string name, Texture2D tex, bool point = false)
    {
        if (!AssetDatabase.IsValidFolder(TexFolder))
            AssetDatabase.CreateFolder("Assets", "Textures");
        string path = $"{TexFolder}/{name}.png";
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.filterMode = point ? FilterMode.Point : FilterMode.Bilinear;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Texture2D BuildPeterTieDyeTexture()
    {
        const int sz = 128;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color cream = Palette.Hex("#EAE7CE");
        Color lime = Palette.Hex("#CADF6F");
        Color purple = Palette.Hex("#6C4476");
        Color deep = Palette.Hex("#202229");
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float u = x / (float)sz;
                float v = y / (float)sz;
                float w1 = Mathf.PerlinNoise(u * 4.5f + 1.3f, v * 4.5f + 0.7f);
                float w2 = Mathf.PerlinNoise(u * 8.5f + 5.1f, v * 8.5f + 3.4f);
                float w3 = Mathf.PerlinNoise(u * 14f + 9.2f, v * 14f + 7.8f);
                float blotch = w1 * 0.55f + w2 * 0.30f + w3 * 0.15f;
                Color c;
                if (blotch < 0.36f) c = deep;
                else if (blotch < 0.52f) c = purple;
                else if (blotch < 0.67f) c = lime;
                else c = cream;
                // Secondary sharp purple tie-dye streaks
                if (w2 > 0.66f && w1 > 0.42f && w1 < 0.64f) c = purple;
                if (w3 > 0.78f && blotch > 0.48f) c = deep;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return SavePngTexture("Tex_PeterTieDye", tex);
    }

    private static Texture2D BuildPeterTeeTexture()
    {
        const int sz = 128;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color bg = Palette.Hex("#1A1C22");
        Color ink = Palette.Hex("#EDEBE2");
        Color orange = Palette.Hex("#EE8D2E");
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                Color c = bg;
                bool inChest = x >= 22 && x <= 106 && y >= 28 && y <= 102;
                if (inChest)
                {
                    // Stylized stacked white graphic lettering blocks
                    int row = (y - 28) / 15;
                    int ry = (y - 28) % 15;
                    int col = (x - 22) / 12;
                    int rx = (x - 22) % 12;
                    float h = Mathf.PerlinNoise(x * 0.18f + row * 2.1f, y * 0.18f + col * 1.7f);
                    bool stroke = (ry == 2 || ry == 11 || rx == 2 || rx == 8) && h > 0.32f;
                    bool hollow = (ry > 3 && ry < 10 && rx > 3 && rx < 7 && ((row + col) % 2 == 0));
                    if (stroke && !hollow) c = ink;
                }
                // Iconic diagonal orange slash across the graphic tee
                float diag = y - (x * 0.34f + 46f);
                if (Mathf.Abs(diag) < 3.4f && x > 18 && x < 110)
                    c = orange;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return SavePngTexture("Tex_PeterTee", tex);
    }

    private static Texture2D BuildPeterDenimTexture()
    {
        const int sz = 128;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color baseBlue = Palette.Hex("#6B95B8");
        Color lightWash = Palette.Hex("#9CC0DC");
        Color darkWash = Palette.Hex("#496D8D");
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float u = x / (float)sz;
                float v = y / (float)sz;
                float wash = Mathf.PerlinNoise(u * 5f + 2.1f, v * 2.5f + 0.5f);
                float grain = Mathf.PerlinNoise(u * 28f, v * 6f);
                Color c = Color.Lerp(darkWash, lightWash, wash * 0.72f + grain * 0.28f);
                c = Color.Lerp(c, baseBlue, 0.35f);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return SavePngTexture("Tex_PeterDenim", tex);
    }

    private static Texture2D BuildPeterCapPatchTexture()
    {
        const int w = 128, h = 64;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color white = Palette.Hex("#F5F5F0");
        Color black = Palette.Hex("#16181D");
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, white);

        // Bold crisp "VANS" glyph bars inside white rectangle patch!
        System.Action<int, int, int, int> rect = (x0, y0, x1, y1) =>
        {
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(h - 1, y1); y++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(w - 1, x1); x++)
                    tex.SetPixel(x, y, black);
        };
        // Outer subtle frame
        rect(0, 0, w - 1, 3); rect(0, h - 4, w - 1, h - 1);
        rect(0, 0, 3, h - 1); rect(w - 4, 0, w - 1, h - 1);
        // V
        for (int i = 0; i < 34; i++)
        {
            rect(14 + i / 3, 48 - i, 20 + i / 3, 50 - i);
            rect(36 - i / 3, 48 - i, 42 - i / 3, 50 - i);
        }
        // Top bar extending over ANS (classic Vans feel)
        rect(38, 44, 114, 50);
        // A
        rect(42, 14, 48, 40); rect(54, 14, 60, 40); rect(44, 34, 58, 40); rect(44, 22, 58, 27);
        // N
        rect(66, 14, 72, 40); rect(82, 14, 88, 40);
        for (int i = 0; i < 26; i++) rect(70 + i / 2, 39 - i, 74 + i / 2, 41 - i);
        // S
        rect(94, 35, 114, 40); rect(94, 25, 100, 39); rect(94, 24, 114, 29); rect(108, 14, 114, 28); rect(94, 14, 114, 19);

        tex.Apply();
        var saved = SavePngTexture("Tex_PeterCapPatch", tex, point: false);
        var imp = AssetImporter.GetAtPath($"{TexFolder}/Tex_PeterCapPatch.png") as TextureImporter;
        if (imp != null) { imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport(); }
        return saved;
    }

    private static void CreateToonMaterials()
    {
        AssetDatabase.ImportAsset("Assets/Shaders/LostPassengerToon.shader", ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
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
        mSkin = MakeToon("PeterSkin", Palette.Hex("#F0C5AD"), outline: true, 0.032f);
        mHair = MakeToon("PeterHair", Palette.Hex("#3E281C"), outline: true, 0.03f);
        mPants = MakeToon("PeterPants", Palette.Hex("#6B95B8"), outline: true, 0.035f);
        mPack = MakeToon("PeterPack", Palette.Hex("#5B616A"), outline: true, 0.035f);
        mShoe = MakeToon("PeterShoe", Palette.Hex("#2C313A"), outline: true, 0.03f);

        mPeterTieDye = MakeTexturedToon("PeterTieDye", BuildPeterTieDyeTexture(), outlineWidth: 0.035f, rimIntensity: 0.55f);
        mPeterTee = MakeTexturedToon("PeterTee", BuildPeterTeeTexture(), outlineWidth: 0.032f, rimIntensity: 0.45f);
        mPeterDenim = MakeTexturedToon("PeterDenim", BuildPeterDenimTexture(), outlineWidth: 0.032f, rimIntensity: 0.38f);
        mPeterCap = MakeToon("PeterCap", Palette.Hex("#1B1E25"), outline: true, 0.032f, rimColor: Palette.Hex("#8FA4C2"), rimIntensity: 0.45f);
        mPeterCapPatch = MakeTexturedToon("PeterCapPatch", BuildPeterCapPatchTexture(), outlineWidth: 0.008f, rimIntensity: 0.1f);
        mPeterHair = MakeToon("PeterHairWavy", Palette.Hex("#3D271C"), outline: true, 0.032f, rimIntensity: 0.3f);
        mPeterBeard = MakeToon("PeterBeard", Palette.Hex("#A55C2D"), outline: true, 0.026f, rimIntensity: 0.3f);
        mPeterBag = MakeToon("PeterBag", Palette.Hex("#5D636D"), outline: true, 0.03f, rimIntensity: 0.4f);
        mPeterBagTrim = MakeToon("PeterBagTrim", Palette.Hex("#1F2229"), outline: true, 0.02f, rimIntensity: 0.2f);
        mPeterLens = MakeToon("PeterLens", Palette.Hex("#364559"), outline: false, rimIntensity: 0.6f, rimColor: Palette.Hex("#D8ECFF"));
        mPeterFilter = MakeToon("PeterCigFilter", Palette.Hex("#DF9446"), outline: true, 0.015f, rimIntensity: 0.15f);
        mPeterEmber = MakeToon("PeterCigEmber", Palette.Hex("#FF4A1A"), outline: false, emission: Palette.Hex("#FF5500") * 1.4f);
        mPeterBottleCap = MakeToon("PeterBottleCap", Palette.Hex("#1D8FE1"), outline: true, 0.02f, rimIntensity: 0.35f);
        mPeterKeffiyeh = MakeToon("PeterKeffiyeh", Palette.Hex("#F3F2EC"), outline: true, 0.03f, rimIntensity: 0.4f);
        mPeterKeffiyehBand = MakeToon("PeterKeffiyehBand", Palette.Hex("#C83E2B"), outline: true, 0.015f, rimIntensity: 0.25f);
        mPeterFlatCap = MakeToon("PeterFlatCap", Palette.Hex("#363B44"), outline: true, 0.032f, rimColor: Palette.Hex("#A5B1C2"), rimIntensity: 0.4f);
        mPeterTank = MakeToon("PeterTank", Palette.Hex("#A8B0BC"), outline: true, 0.032f, rimIntensity: 0.45f);
        mPeterJorts = MakeToon("PeterJorts", Palette.Hex("#28466E"), outline: true, 0.032f, rimIntensity: 0.35f);
        mSellerShirt = MakeToon("SellerShirt", Palette.Hex("#DCE8F4"), outline: true, 0.03f, rimIntensity: 0.42f);
        mSellerSkin = MakeToon("SellerSkin", Palette.Hex("#A86E4B"), outline: true, 0.03f, rimIntensity: 0.32f);
        mSellerLanyard = MakeToon("SellerLanyard", Palette.Hex("#2FB84A"), outline: true, 0.022f, emission: Palette.Hex("#2FB84A") * 0.25f);
        mSellerTote = MakeToon("SellerTote", Palette.Hex("#CBB597"), outline: true, 0.028f, rimIntensity: 0.32f);
        mSellerRed = MakeToon("SellerPatchRed", Palette.Hex("#D8352A"), outline: false, rimIntensity: 0.2f);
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

    private static void BuildBouncyAwnings(Transform parent)
    {
        var aw = new GameObject("BouncyAwnings");
        aw.transform.SetParent(parent, false);
        Vector3[] spots =
        {
            new Vector3(-7f, 0f, -8f),    // Bazaar SW
            new Vector3(7f, 0f, -8f),     // Bazaar SE
            new Vector3(-11f, 0f, 8f),    // Bazaar NW
            new Vector3(11f, 0f, 8f),     // Bazaar NE
            new Vector3(0f, 0f, 13f),     // Pyramid Ramp Launch!
            new Vector3(-26f, 0f, 0f),    // West Oasis Launch
            new Vector3(26f, 0f, 0f),     // East Oasis Launch
            new Vector3(0f, 1.6f, 29f),   // Plateau Boss Arena!
        };
        Material[] tops = { mOrange, mTealGlow, mGold, mRed };
        for (int i = 0; i < spots.Length; i++)
        {
            var g = new GameObject($"BouncyAwning_{i}");
            g.transform.SetParent(aw.transform, false);
            g.transform.position = spots[i];
            var baseMat = tops[i % tops.Length];
            Box("Leg1", g.transform, new Vector3(-1.4f, 0.45f, -1.0f), new Vector3(0.22f, 0.9f, 0.22f), mTrim);
            Box("Leg2", g.transform, new Vector3(1.4f, 0.45f, -1.0f), new Vector3(0.22f, 0.9f, 0.22f), mTrim);
            Box("Leg3", g.transform, new Vector3(-1.4f, 0.45f, 1.0f), new Vector3(0.22f, 0.9f, 0.22f), mTrim);
            Box("Leg4", g.transform, new Vector3(1.4f, 0.45f, 1.0f), new Vector3(0.22f, 0.9f, 0.22f), mTrim);
            // Striped bouncy fabric cushion!
            Box("CanopyBase", g.transform, new Vector3(0f, 0.95f, 0f), new Vector3(3.4f, 0.26f, 2.5f), baseMat);
            Box("Stripe1", g.transform, new Vector3(-0.9f, 1.09f, 0f), new Vector3(0.55f, 0.06f, 2.54f), mWhite);
            Box("Stripe2", g.transform, new Vector3(0.9f, 1.09f, 0f), new Vector3(0.55f, 0.06f, 2.54f), mWhite);
            var ba = g.AddComponent<BouncyAwning>();
            ba.bounceRadius = 2.4f;
            ba.bounceHeightVelocity = 17.5f;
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

        // Black graphic t-shirt core (clearly visible down the open front!)
        var coreTee = Box("GraphicTee", torso.transform, new Vector3(0f, 0.16f, 0.04f), new Vector3(0.62f, 0.78f, 0.44f), mPeterTee);

        // Iconic open short-sleeve purple / lime-yellow / black tie-dye overshirt!
        var osBack = Box("OvershirtBack", torso.transform, new Vector3(0f, 0.17f, -0.17f), new Vector3(0.76f, 0.80f, 0.16f), mPeterTieDye);
        var osLeft = Box("OvershirtLeft", torso.transform, new Vector3(-0.275f, 0.17f, 0.05f), new Vector3(0.18f, 0.79f, 0.45f), mPeterTieDye);
        var osRight = Box("OvershirtRight", torso.transform, new Vector3(0.275f, 0.17f, 0.05f), new Vector3(0.18f, 0.79f, 0.45f), mPeterTieDye);
        var colL = Box("CollarL", torso.transform, new Vector3(-0.20f, 0.56f, 0.16f), new Vector3(0.16f, 0.11f, 0.18f), mPeterTieDye);
        colL.transform.localRotation = Quaternion.Euler(22f, -20f, -14f);
        var colR = Box("CollarR", torso.transform, new Vector3(0.20f, 0.56f, 0.16f), new Vector3(0.16f, 0.11f, 0.18f), mPeterTieDye);
        colR.transform.localRotation = Quaternion.Euler(22f, 20f, 14f);

        // Grey tank-top straps & upper bare skin shoulders (for Cairo Tank skin!)
        var tankShoulderL = Sph("TankShoulderL", torso.transform, new Vector3(-0.37f, 0.36f, 0.0f), new Vector3(0.24f, 0.22f, 0.24f), mSkin);
        var tankShoulderR = Sph("TankShoulderR", torso.transform, new Vector3(0.37f, 0.36f, 0.0f), new Vector3(0.24f, 0.22f, 0.24f), mSkin);
        var tankStrapL = Box("TankStrapL", torso.transform, new Vector3(-0.20f, 0.53f, 0.04f), new Vector3(0.10f, 0.12f, 0.36f), mPeterTank);
        var tankStrapR = Box("TankStrapR", torso.transform, new Vector3(0.20f, 0.53f, 0.04f), new Vector3(0.10f, 0.12f, 0.36f), mPeterTank);
        tankShoulderL.SetActive(false); tankShoulderR.SetActive(false); tankStrapL.SetActive(false); tankStrapR.SetActive(false);

        // Diagonal black crossbody bag strap (front & back!)
        Box("StrapFront", torso.transform, new Vector3(-0.02f, 0.22f, 0.265f), new Vector3(0.09f, 0.86f, 0.05f), mPeterBagTrim)
            .transform.localRotation = Quaternion.Euler(0f, 0f, -31f);
        Box("StrapBack", torso.transform, new Vector3(-0.02f, 0.22f, -0.275f), new Vector3(0.09f, 0.86f, 0.05f), mPeterBagTrim)
            .transform.localRotation = Quaternion.Euler(0f, 0f, 31f);

        // Grey square crossbody man-bag / pouch at his front-left hip!
        var pack = Box("Backpack", torso.transform, new Vector3(-0.22f, -0.24f, 0.28f), new Vector3(0.32f, 0.36f, 0.12f), mPeterBag);
        pack.transform.localRotation = Quaternion.Euler(0f, -16f, 4f);
        Box("BagFlap", pack.transform, new Vector3(0f, 0.30f, 0.54f), new Vector3(0.92f, 0.10f, 0.12f), mPeterBagTrim);
        Box("BagPocket", pack.transform, new Vector3(0f, -0.18f, 0.52f), new Vector3(0.84f, 0.38f, 0.14f), mPeterBagTrim);

        // Water bottle peeking out of his jeans pocket (straight from the Pyramid photo!)
        var bottle = Cyl("PocketBottle", torso.transform, new Vector3(0.36f, -0.26f, 0.16f), new Vector3(0.11f, 0.16f, 0.11f), mPeterLens);
        bottle.transform.localRotation = Quaternion.Euler(6f, 0f, -12f);
        Cyl("BottleCap", bottle.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.62f, 0.32f, 0.62f), mPeterBottleCap);

        // Head with fair skin, wild dark-brown hair poking out, black Vans cap, glasses, ginger goatee, & cigarette!
        var head = new GameObject("HeadPivot");
        head.transform.SetParent(torso.transform, false);
        head.transform.localPosition = new Vector3(0f, 0.64f, 0.02f);
        Sph("Head", head.transform, new Vector3(0f, 0.20f, 0f), new Vector3(0.54f, 0.54f, 0.52f), mSkin);
        Sph("EarL", head.transform, new Vector3(-0.27f, 0.19f, 0f), new Vector3(0.10f, 0.14f, 0.09f), mSkin);
        Sph("EarR", head.transform, new Vector3(0.27f, 0.19f, 0f), new Vector3(0.10f, 0.14f, 0.09f), mSkin);
        Sph("Nose", head.transform, new Vector3(0f, 0.18f, 0.275f), new Vector3(0.12f, 0.11f, 0.14f), mSkin);

        // Ginger / auburn goatee beard & softer mustache!
        Sph("Goatee", head.transform, new Vector3(0f, -0.02f, 0.21f), new Vector3(0.22f, 0.18f, 0.18f), mPeterBeard);
        Sph("GoateeTip", head.transform, new Vector3(0f, -0.09f, 0.22f), new Vector3(0.14f, 0.11f, 0.14f), mPeterBeard);
        Sph("Mustache", head.transform, new Vector3(0f, 0.088f, 0.255f), new Vector3(0.22f, 0.068f, 0.085f), mPeterBeard);

        // Eyebrows
        Box("BrowL", head.transform, new Vector3(-0.12f, 0.295f, 0.235f), new Vector3(0.14f, 0.032f, 0.04f), mPeterHair);
        Box("BrowR", head.transform, new Vector3(0.12f, 0.295f, 0.235f), new Vector3(0.14f, 0.032f, 0.04f), mPeterHair);

        // Thick black-rimmed rectangular glasses + subtle dark lenses + side arms
        Box("FrameL", head.transform, new Vector3(-0.125f, 0.22f, 0.255f), new Vector3(0.19f, 0.13f, 0.045f), mPeterBagTrim);
        Box("FrameR", head.transform, new Vector3(0.125f, 0.22f, 0.255f), new Vector3(0.19f, 0.13f, 0.045f), mPeterBagTrim);
        Box("LensL", head.transform, new Vector3(-0.125f, 0.22f, 0.270f), new Vector3(0.145f, 0.088f, 0.028f), mPeterLens);
        Box("LensR", head.transform, new Vector3(0.125f, 0.22f, 0.270f), new Vector3(0.145f, 0.088f, 0.028f), mPeterLens);
        Box("GlassesBridge", head.transform, new Vector3(0f, 0.24f, 0.265f), new Vector3(0.08f, 0.032f, 0.04f), mPeterBagTrim);
        Box("TempleL", head.transform, new Vector3(-0.24f, 0.235f, 0.11f), new Vector3(0.03f, 0.032f, 0.30f), mPeterBagTrim);
        Box("TempleR", head.transform, new Vector3(0.24f, 0.235f, 0.11f), new Vector3(0.03f, 0.032f, 0.30f), mPeterBagTrim);

        // Iconic cigarette sticking out of his mouth!
        var cig = new GameObject("Cigarette");
        cig.transform.SetParent(head.transform, false);
        cig.transform.localPosition = new Vector3(0.04f, 0.055f, 0.27f);
        cig.transform.localRotation = Quaternion.Euler(108f, 16f, 0f);
        Cyl("CigFilter", cig.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.042f, 0.042f, 0.042f), mPeterFilter);
        Cyl("CigPaper", cig.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.040f, 0.085f, 0.040f), mWhite);
        Sph("CigEmber", cig.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.042f, 0.042f, 0.042f), mPeterEmber);

        // Wild wavy dark-brown hair tufts flaring out left, right, and down the back under the cap!
        Sph("HairBackTop", head.transform, new Vector3(0f, 0.20f, -0.22f), new Vector3(0.56f, 0.36f, 0.28f), mPeterHair);
        Sph("HairBackCurlL", head.transform, new Vector3(-0.18f, 0.04f, -0.25f), new Vector3(0.24f, 0.24f, 0.20f), mPeterHair)
            .transform.localRotation = Quaternion.Euler(18f, -16f, 22f);
        Sph("HairBackCurlC", head.transform, new Vector3(0f, 0.01f, -0.26f), new Vector3(0.28f, 0.26f, 0.22f), mPeterHair);
        Sph("HairBackCurlR", head.transform, new Vector3(0.18f, 0.04f, -0.25f), new Vector3(0.24f, 0.24f, 0.20f), mPeterHair)
            .transform.localRotation = Quaternion.Euler(18f, 16f, -22f);
        // Messy side flares peeking straight out beneath the cap brim!
        Sph("HairFlareL1", head.transform, new Vector3(-0.31f, 0.24f, -0.06f), new Vector3(0.22f, 0.13f, 0.18f), mPeterHair)
            .transform.localRotation = Quaternion.Euler(0f, -10f, 28f);
        Sph("HairFlareL2", head.transform, new Vector3(-0.30f, 0.13f, -0.12f), new Vector3(0.18f, 0.14f, 0.16f), mPeterHair)
            .transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
        Sph("HairFlareR1", head.transform, new Vector3(0.31f, 0.24f, -0.06f), new Vector3(0.22f, 0.13f, 0.18f), mPeterHair)
            .transform.localRotation = Quaternion.Euler(0f, 10f, -28f);
        Sph("HairFlareR2", head.transform, new Vector3(0.30f, 0.13f, -0.12f), new Vector3(0.18f, 0.14f, 0.16f), mPeterHair)
            .transform.localRotation = Quaternion.Euler(0f, 0f, 18f);

        // Black Vans-style baseball cap (Pyramid Drip skin)
        var vansGroup = new GameObject("Headgear_VansCap");
        vansGroup.transform.SetParent(head.transform, false);
        Sph("CapDome", vansGroup.transform, new Vector3(0f, 0.34f, -0.02f), new Vector3(0.58f, 0.36f, 0.57f), mPeterCap);
        Sph("CapBrim", vansGroup.transform, new Vector3(0f, 0.30f, 0.26f), new Vector3(0.49f, 0.065f, 0.36f), mPeterCap)
            .transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
        Sph("CapButton", vansGroup.transform, new Vector3(0f, 0.515f, -0.02f), new Vector3(0.08f, 0.05f, 0.08f), mPeterCap);
        var patch = Box("VansPatch", vansGroup.transform, new Vector3(0f, 0.415f, 0.251f), new Vector3(0.20f, 0.10f, 0.006f), mPeterCapPatch);
        patch.transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);

        // White Desert Keffiyeh Wrap (Keffiyeh Legend skin — photo 4!)
        var keffGroup = new GameObject("Headgear_Keffiyeh");
        keffGroup.transform.SetParent(head.transform, false);
        Sph("KeffTop", keffGroup.transform, new Vector3(0f, 0.33f, -0.02f), new Vector3(0.62f, 0.40f, 0.60f), mPeterKeffiyeh);
        Sph("KeffSideL", keffGroup.transform, new Vector3(-0.27f, 0.12f, -0.02f), new Vector3(0.18f, 0.46f, 0.44f), mPeterKeffiyeh)
            .transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
        Sph("KeffSideR", keffGroup.transform, new Vector3(0.27f, 0.12f, -0.02f), new Vector3(0.18f, 0.46f, 0.44f), mPeterKeffiyeh)
            .transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
        Sph("KeffChin", keffGroup.transform, new Vector3(0f, -0.095f, 0.02f), new Vector3(0.56f, 0.20f, 0.42f), mPeterKeffiyeh);
        Box("KeffBand", keffGroup.transform, new Vector3(0f, 0.355f, 0.24f), new Vector3(0.38f, 0.075f, 0.14f), mPeterKeffiyehBand)
            .transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
        keffGroup.SetActive(false);

        // Charcoal Flat Cap (Cairo Tank skin — photo 5!)
        var flatGroup = new GameObject("Headgear_FlatCap");
        flatGroup.transform.SetParent(head.transform, false);
        Sph("FlatDome", flatGroup.transform, new Vector3(0f, 0.36f, 0.04f), new Vector3(0.60f, 0.25f, 0.66f), mPeterFlatCap)
            .transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
        Sph("FlatBrim", flatGroup.transform, new Vector3(0f, 0.30f, 0.28f), new Vector3(0.50f, 0.055f, 0.28f), mPeterFlatCap)
            .transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
        flatGroup.SetActive(false);

        // Arms: short tie-dye overshirt sleeves + pale bare forearms & hands
        var la = new GameObject("LeftArm"); la.transform.SetParent(torso.transform, false); la.transform.localPosition = new Vector3(-0.46f, 0.40f, 0f);
        var lSleeve = Cyl("LSleeve", la.transform, new Vector3(0f, -0.12f, 0f), new Vector3(0.22f, 0.15f, 0.22f), mPeterTieDye);
        Cyl("LArm", la.transform, new Vector3(0f, -0.28f, 0f), new Vector3(0.155f, 0.23f, 0.155f), mSkin);
        Sph("LHand", la.transform, new Vector3(0f, -0.52f, 0f), new Vector3(0.15f, 0.15f, 0.15f), mSkin);

        var ra = new GameObject("RightArm"); ra.transform.SetParent(torso.transform, false); ra.transform.localPosition = new Vector3(0.46f, 0.40f, 0f);
        var rSleeve = Cyl("RSleeve", ra.transform, new Vector3(0f, -0.12f, 0f), new Vector3(0.22f, 0.15f, 0.22f), mPeterTieDye);
        Cyl("RArm", ra.transform, new Vector3(0f, -0.28f, 0f), new Vector3(0.155f, 0.23f, 0.155f), mSkin);
        Sph("RHand", ra.transform, new Vector3(0f, -0.52f, 0f), new Vector3(0.15f, 0.15f, 0.15f), mSkin);

        // Light-blue acid-wash denim jeans + dark sneakers with white sole! (Plus bare calves for Cairo Tank jorts!)
        var ll = new GameObject("LeftLeg"); ll.transform.SetParent(visual.transform, false); ll.transform.localPosition = new Vector3(-0.18f, 0.65f, 0f);
        var lPant = Cyl("LPant", ll.transform, new Vector3(0f, -0.28f, 0f), new Vector3(0.205f, 0.28f, 0.205f), mPeterDenim);
        var lCalf = Cyl("LCalf", ll.transform, new Vector3(0f, -0.43f, 0f), new Vector3(0.165f, 0.14f, 0.165f), mSkin);
        lCalf.SetActive(false);
        Box("LShoe", ll.transform, new Vector3(0f, -0.56f, 0.08f), new Vector3(0.21f, 0.11f, 0.34f), mShoe);
        Box("LSole", ll.transform, new Vector3(0f, -0.625f, 0.08f), new Vector3(0.22f, 0.04f, 0.35f), mWhite);

        var rl = new GameObject("RightLeg"); rl.transform.SetParent(visual.transform, false); rl.transform.localPosition = new Vector3(0.18f, 0.65f, 0f);
        var rPant = Cyl("RPant", rl.transform, new Vector3(0f, -0.28f, 0f), new Vector3(0.205f, 0.28f, 0.205f), mPeterDenim);
        var rCalf = Cyl("RCalf", rl.transform, new Vector3(0f, -0.43f, 0f), new Vector3(0.165f, 0.14f, 0.165f), mSkin);
        rCalf.SetActive(false);
        Box("RShoe", rl.transform, new Vector3(0f, -0.56f, 0.08f), new Vector3(0.21f, 0.11f, 0.34f), mShoe);
        Box("RSole", rl.transform, new Vector3(0f, -0.625f, 0.08f), new Vector3(0.22f, 0.04f, 0.35f), mWhite);

        var skinApplier = root.AddComponent<PeterSkinApplier>();
        skinApplier.vansCapGroup = vansGroup;
        skinApplier.keffiyehGroup = keffGroup;
        skinApplier.flatCapGroup = flatGroup;
        skinApplier.cigaretteObject = cig;
        skinApplier.overshirtParts = new[] { osBack, osLeft, osRight, colL, colR };
        skinApplier.shortSleeves = new[] { lSleeve, rSleeve };
        skinApplier.tankOnlyParts = new[] { tankShoulderL, tankShoulderR, tankStrapL, tankStrapR };
        skinApplier.pocketBottle = bottle;
        skinApplier.torsoCoreRenderer = coreTee.GetComponent<Renderer>();
        skinApplier.leftPantRenderer = lPant.GetComponent<Renderer>();
        skinApplier.rightPantRenderer = rPant.GetComponent<Renderer>();
        skinApplier.bareCalves = new[] { lCalf, rCalf };
        skinApplier.graphicTeeMat = mPeterTee;
        skinApplier.tankTopMat = mPeterTank;
        skinApplier.acidDenimMat = mPeterDenim;
        skinApplier.darkJortsMat = mPeterJorts;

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

    private static GameObject BuildSkinPreviewStage(
        GameObject peterRoot,
        out Camera previewCam,
        out Transform previewPivot,
        out PeterSkinApplier previewApplier,
        out RenderTexture previewRT)
    {
        const string rtPath = "Assets/Data/PeterPreviewRT.renderTexture";
        previewRT = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
        if (previewRT == null)
        {
            previewRT = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32);
            previewRT.antiAliasing = 2;
            previewRT.name = "PeterPreviewRT";
            AssetDatabase.CreateAsset(previewRT, rtPath);
        }

        var stage = new GameObject("SkinPreviewStage");
        stage.transform.position = new Vector3(0f, -120f, 0f);

        // Sleek circular podium disc under preview Peter
        Cyl("TurntableBase", stage.transform, new Vector3(0f, -0.09f, 0f), new Vector3(1.55f, 0.08f, 1.55f), mTrim);
        Cyl("TurntableRing", stage.transform, new Vector3(0f, -0.04f, 0f), new Vector3(1.38f, 0.025f, 1.38f), mTealGlow);

        // Clone PeterRubclub so every single skin reference remaps automatically!
        var pivotGo = new GameObject("PreviewPivot");
        pivotGo.transform.SetParent(stage.transform, false);
        previewPivot = pivotGo.transform;

        var clone = Object.Instantiate(peterRoot, previewPivot, false);
        clone.name = "PeterPreviewClone";
        clone.transform.localPosition = Vector3.zero;
        clone.transform.localRotation = Quaternion.identity;

        // Strip gameplay scripts/colliders/weapon rings so it's a pure visual mannequin
        Object.DestroyImmediate(clone.GetComponent<ArenaPlayer>());
        Object.DestroyImmediate(clone.GetComponent<OrbitingBagWeapon>());
        Object.DestroyImmediate(clone.GetComponent<CigarAuraWeapon>());
        Object.DestroyImmediate(clone.GetComponent<PerfumePulseWeapon>());
        Object.DestroyImmediate(clone.GetComponent<AutoThrowWeapon>());
        Object.DestroyImmediate(clone.GetComponent<LightningStrikeWeapon>());
        var col = clone.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col);
        var rb = clone.GetComponent<Rigidbody>(); if (rb != null) Object.DestroyImmediate(rb);
        var cRing = clone.transform.Find("CigarRingVisual"); if (cRing != null) Object.DestroyImmediate(cRing.gameObject);
        var pRing = clone.transform.Find("PerfumePulseVisual"); if (pRing != null) Object.DestroyImmediate(pRing.gameObject);

        previewApplier = clone.GetComponent<PeterSkinApplier>();
        if (previewApplier != null)
        {
            previewApplier.ignoreGlobalSkinEvents = true;
            previewApplier.Apply(PeterSkinId.PyramidDrip);
        }

        // Studio backdrop camera framing full-body Peter cleanly
        var camGo = new GameObject("SkinPreviewCamera");
        camGo.transform.SetParent(stage.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.18f, -4.35f);
        camGo.transform.LookAt(stage.transform.position + new Vector3(0f, 0.85f, 0f));
        previewCam = camGo.AddComponent<Camera>();
        previewCam.clearFlags = CameraClearFlags.SolidColor;
        previewCam.backgroundColor = Palette.Hex("#1A2433");
        previewCam.fieldOfView = 38f;
        previewCam.nearClipPlane = 0.2f;
        previewCam.farClipPlane = 20f;
        previewCam.targetTexture = previewRT;
        previewCam.enabled = false; // Enabled only while shop is open!

        // Gentle studio fill light directly in front of the turntable
        var fillGo = new GameObject("PreviewFillLight");
        fillGo.transform.SetParent(stage.transform, false);
        fillGo.transform.localPosition = new Vector3(1.2f, 2.0f, -2.5f);
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Point;
        fill.range = 10f;
        fill.intensity = 1.6f;
        fill.color = Palette.Hex("#FFF3D6");

        return stage;
    }

    private static void BuildUI(Camera cam, ArenaDirector dir, Camera previewCam, Transform previewPivot, PeterSkinApplier previewApplier, RenderTexture previewRT)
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
        ui.promptText = Txt("Prompt", pBg, "SPACE: JUMP  •  C: BONK SLAM  •  SHIFT: DASH  •  E: HERO CAM", 19f, Palette.LightText, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // --- META SHOP ---
        var shop = Panel("MetaShopPanel", safe.transform, Palette.WithAlpha(Palette.ShadowDark, 0.78f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        ui.shopPanel = shop.gameObject;
        var shopCard = Panel("ShopCard", shop, Palette.PanelDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-540f, -330f), new Vector2(540f, 330f));
        Panel("ShopAccent", shopCard, Palette.AccentGold, new Vector2(0f, 0.965f), Vector2.one, Vector2.zero, Vector2.zero, false);
        Txt("ShopTitle", shopCard, "SPEND YOUR 2 ZILLA", 36f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.855f), new Vector2(0.95f, 0.955f), Vector2.zero, Vector2.zero);
        ui.bankText = Txt("BankTxt", shopCard, "2 ZILLA BANK: 0", 22f, Palette.PropTealLight, TextAlignmentOptions.Center, new Vector2(0.05f, 0.775f), new Vector2(0.95f, 0.855f), Vector2.zero, Vector2.zero);

        // Left column: 5 stat upgrades
        Txt("UpgradesHdr", shopCard, "STAT UPGRADES", 20f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.04f, 0.69f), new Vector2(0.46f, 0.76f), Vector2.zero, Vector2.zero);
        for (int i = 0; i < 5; i++)
        {
            var sb = Btn($"ShopBtn_{i}", shopCard, "...", Palette.WallPanel, Palette.LightText, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-270f, 70f - i * 62f), new Vector2(430f, 52f), 20f);
            ui.shopBuyButtons[i] = sb;
            ui.shopButtonLabels[i] = sb.GetComponentInChildren<TextMeshProUGUI>();
        }

        // Right column: Interactive 360-degree Peter Outfit Viewer! (Exact 1:1 square matching 512x512 RenderTexture!)
        Txt("OutfitsHdr", shopCard, "360° OUTFIT PREVIEW", 20f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.50f, 0.705f), new Vector2(0.96f, 0.77f), Vector2.zero, Vector2.zero);
        var previewFrame = Panel("PreviewFrame", shopCard, Palette.AccentGold, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(148f, -68f), new Vector2(352f, 136f), false);
        var rawGo = new GameObject("PreviewRawImage", typeof(RectTransform), typeof(RawImage));
        rawGo.transform.SetParent(previewFrame, false);
        var rawRT = rawGo.GetComponent<RectTransform>();
        rawRT.anchorMin = Vector2.zero; rawRT.anchorMax = Vector2.one;
        rawRT.offsetMin = new Vector2(4f, 4f); rawRT.offsetMax = new Vector2(-4f, -4f);
        var rawImg = rawGo.GetComponent<RawImage>();
        rawImg.texture = previewRT;
        rawImg.raycastTarget = true;
        var turntable = rawGo.AddComponent<SkinPreviewTurntable>();
        turntable.modelPivot = previewPivot;
        turntable.previewApplier = previewApplier;
        turntable.previewCamera = previewCam;
        ui.skinTurntable = turntable;

        var hintBg = Panel("SpinHintBg", previewFrame, Palette.WithAlpha(Palette.ShadowDark, 0.72f), new Vector2(0f, 0f), new Vector2(1f, 0.16f), new Vector2(4f, 4f), new Vector2(-4f, 0f), false);
        Txt("SpinHintTxt", hintBg, "DRAG TO SPIN 360°", 14f, Palette.AccentGold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        ui.previewSkinNameText = Txt("PreviewSkinName", shopCard, "PYRAMID DRIP", 22f, Palette.AccentGold, TextAlignmentOptions.Center, new Vector2(0.50f, 0.32f), new Vector2(0.96f, 0.39f), Vector2.zero, Vector2.zero);
        ui.previewSkinDescText = Txt("PreviewSkinDesc", shopCard, "Black VANS cap, tie-dye shirt, cig & pocket water", 15f, Palette.LightText, TextAlignmentOptions.Center, new Vector2(0.49f, 0.255f), new Vector2(0.97f, 0.325f), Vector2.zero, Vector2.zero);

        // 3 compact preview selector pills
        for (int i = 0; i < 3; i++)
        {
            var skb = Btn($"SkinBtn_{i}", shopCard, "...", Palette.WallPanel, Palette.LightText, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(88f + i * 162f, -184f), new Vector2(154f, 44f), 15f);
            ui.skinButtons[i] = skb;
            ui.skinButtonLabels[i] = skb.GetComponentInChildren<TextMeshProUGUI>();
        }

        // Action button (EQUIPPED / EQUIP OUTFIT / BUY FOR 150Z)
        ui.previewActionButton = Btn("PreviewActionBtn", shopCard, "EQUIPPED", Palette.PropTeal, Palette.LightText, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(250f, -242f), new Vector2(360f, 48f), 20f);
        ui.previewActionLabel = ui.previewActionButton.GetComponentInChildren<TextMeshProUGUI>();

        ui.closeShopButton = Btn("CloseShopBtn", shopCard, "BACK", Palette.PeterShirt, Palette.LightText, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-270f, -252f), new Vector2(240f, 46f), 22f);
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

        var dashBg = Panel("DashBg", hud, Palette.WithAlpha(Palette.PanelDark, 0.85f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 128f), new Vector2(490f, 168f), false);
        ui.dashText = Txt("DashTxt", dashBg, "SPACE: JUMP  •  SHIFT: DASH  •  E: CAM", 17f, Palette.PropTealLight, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // Live Messenger Group Chat popup ("CAIRO BOYS GC")
        var chatRoot = Panel("GroupChatBubble", hud, Palette.WithAlpha(Palette.PanelDark, 0.94f),
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 192f), new Vector2(416f, 286f), false);
        Panel("ChatAccent", chatRoot, Palette.Hex("#0084FF"), new Vector2(0f, 0.92f), Vector2.one, Vector2.zero, Vector2.zero, false);
        var gcHdr = Txt("ChatHdr", chatRoot, "CAIRO BOYS GC  •  NOW", 12f, Palette.MutedText, TextAlignmentOptions.Left,
            new Vector2(0.05f, 0.68f), new Vector2(0.95f, 0.90f), Vector2.zero, Vector2.zero);
        var dot = Panel("ChatAvatar", chatRoot, Palette.PropTealLight, new Vector2(0.04f, 0.24f), new Vector2(0.11f, 0.60f), Vector2.zero, Vector2.zero, false);
        var sndTxt = Txt("ChatSender", chatRoot, "PETER", 15f, Palette.AccentGold, TextAlignmentOptions.Left,
            new Vector2(0.14f, 0.42f), new Vector2(0.96f, 0.68f), Vector2.zero, Vector2.zero);
        var msgTxt = Txt("ChatMsg", chatRoot, "which gate to go to?", 16f, Palette.LightText, TextAlignmentOptions.Left,
            new Vector2(0.14f, 0.08f), new Vector2(0.96f, 0.46f), Vector2.zero, Vector2.zero);
        msgTxt.textWrappingMode = TextWrappingModes.Normal;
        var gc = hud.gameObject.AddComponent<GroupChatUI>();
        gc.bubbleRoot = chatRoot;
        gc.avatarDot = dot.GetComponent<Image>();
        gc.senderText = sndTxt;
        gc.messageText = msgTxt;
        gc.headerText = gcHdr;
        chatRoot.gameObject.SetActive(false);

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

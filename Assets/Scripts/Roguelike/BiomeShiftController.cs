using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Dramatic 3-stage comic biome shift mid-run:
    /// Stage 1 (0–38s): Cairo Noon — warm golden comic desert
    /// Stage 2 (38–76s): Bazaar Sunset — fiery terracotta-orange dusk
    /// Stage 3 (76s+): Pyramid Twilight — electric violet-amber dusk + neon pop!
    /// </summary>
    public class BiomeShiftController : MonoBehaviour
    {
        public Light sunLight;
        public Material skyMaterial;
        public float stage2Time = 38f;
        public float stage3Time = 76f;

        private int currentStage = 1;

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null) return;

            float t = dir.RunTime;
            int targetStage = t >= stage3Time ? 3 : (t >= stage2Time ? 2 : 1);

            if (targetStage != currentStage)
            {
                currentStage = targetStage;
                string banner = currentStage == 2
                    ? "STAGE 2: BAZAAR SUNSET!"
                    : "STAGE 3: PYRAMID TWILIGHT!";
                Color col = currentStage == 2 ? Palette.HazardOrange : Palette.PropTealLight;
                dir.NotifyBanner(banner, col);
            }

            Color targetSun;
            Color targetFog;
            Color targetSky;
            Color targetGround;
            float targetPitch;

            if (currentStage == 1)
            {
                targetSun = Palette.Hex("#FFF0D4");
                targetFog = Palette.Hex("#E6CFA7");
                targetSky = Palette.Hex("#7EB8E8");
                targetGround = Palette.Hex("#C89B54");
                targetPitch = 46f;
            }
            else if (currentStage == 2)
            {
                targetSun = Palette.Hex("#FF9457");
                targetFog = Palette.Hex("#C97556");
                targetSky = Palette.Hex("#D9624A");
                targetGround = Palette.Hex("#6B3B3A");
                targetPitch = 28f;
            }
            else
            {
                targetSun = Palette.Hex("#C88BFF");
                targetFog = Palette.Hex("#3B2B5C");
                targetSky = Palette.Hex("#281D45");
                targetGround = Palette.Hex("#1A1330");
                targetPitch = 22f;
            }

            float lerp = Mathf.Clamp01(Time.unscaledDeltaTime * 1.1f);
            if (sunLight != null)
            {
                sunLight.color = Color.Lerp(sunLight.color, targetSun, lerp);
                Quaternion wantRot = Quaternion.Euler(targetPitch, -40f, 0f);
                sunLight.transform.rotation = Quaternion.Slerp(sunLight.transform.rotation, wantRot, lerp);
            }
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, targetFog, lerp);
            if (skyMaterial != null)
            {
                if (skyMaterial.HasProperty("_SkyTint"))
                    skyMaterial.SetColor("_SkyTint", Color.Lerp(skyMaterial.GetColor("_SkyTint"), targetSky, lerp));
                if (skyMaterial.HasProperty("_GroundColor"))
                    skyMaterial.SetColor("_GroundColor", Color.Lerp(skyMaterial.GetColor("_GroundColor"), targetGround, lerp));
            }
        }
    }
}

using UnityEngine;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Live outfit switcher for Peter Rubclub driven by MetaShop.EquippedSkin.
    /// Lets players swap between Pyramid Drip, Keffiyeh Legend, and Cairo Tank!
    /// </summary>
    public class PeterSkinApplier : MonoBehaviour
    {
        [Header("Headgear")]
        public GameObject vansCapGroup;
        public GameObject keffiyehGroup;
        public GameObject flatCapGroup;
        public GameObject cigaretteObject;

        [Header("Torso & Limbs")]
        public GameObject[] overshirtParts;
        public GameObject[] shortSleeves;
        public GameObject[] tankOnlyParts;
        public GameObject pocketBottle;
        public Renderer torsoCoreRenderer;
        public Renderer leftPantRenderer;
        public Renderer rightPantRenderer;
        public GameObject[] bareCalves;

        [Header("Materials")]
        public Material graphicTeeMat;
        public Material tankTopMat;
        public Material acidDenimMat;
        public Material darkJortsMat;

        [Header("Behavior")]
        public bool ignoreGlobalSkinEvents;

        private void OnEnable()
        {
            if (!ignoreGlobalSkinEvents)
            {
                MetaShop.SkinChanged += Apply;
                Apply(MetaShop.EquippedSkin);
            }
        }

        private void OnDisable()
        {
            if (!ignoreGlobalSkinEvents)
                MetaShop.SkinChanged -= Apply;
        }

        public void Apply(PeterSkinId skin)
        {
            bool isPyramid = skin == PeterSkinId.PyramidDrip;
            bool isKeffiyeh = skin == PeterSkinId.KeffiyehLegend;
            bool isTank = skin == PeterSkinId.CairoTank;

            if (vansCapGroup != null) vansCapGroup.SetActive(isPyramid);
            if (keffiyehGroup != null) keffiyehGroup.SetActive(isKeffiyeh);
            if (flatCapGroup != null) flatCapGroup.SetActive(isTank);
            if (cigaretteObject != null) cigaretteObject.SetActive(!isKeffiyeh);
            if (pocketBottle != null) pocketBottle.SetActive(!isTank);

            SetActiveAll(overshirtParts, !isTank);
            SetActiveAll(shortSleeves, !isTank);
            SetActiveAll(tankOnlyParts, isTank);
            SetActiveAll(bareCalves, isTank);

            if (torsoCoreRenderer != null)
                torsoCoreRenderer.sharedMaterial = isTank ? tankTopMat : graphicTeeMat;

            var legMat = isTank ? darkJortsMat : acidDenimMat;
            float pantPosY = isTank ? -0.15f : -0.28f;
            float pantScaleY = isTank ? 0.16f : 0.28f;
            if (leftPantRenderer != null)
            {
                leftPantRenderer.sharedMaterial = legMat;
                var t = leftPantRenderer.transform;
                t.localPosition = new Vector3(0f, pantPosY, 0f);
                t.localScale = new Vector3(0.205f, pantScaleY, 0.205f);
            }
            if (rightPantRenderer != null)
            {
                rightPantRenderer.sharedMaterial = legMat;
                var t = rightPantRenderer.transform;
                t.localPosition = new Vector3(0f, pantPosY, 0f);
                t.localScale = new Vector3(0.205f, pantScaleY, 0.205f);
            }
        }

        private static void SetActiveAll(GameObject[] objs, bool active)
        {
            if (objs == null) return;
            foreach (var g in objs)
                if (g != null) g.SetActive(active);
        }
    }
}

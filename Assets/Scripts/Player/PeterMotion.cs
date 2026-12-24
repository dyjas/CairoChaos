using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.Player
{
    /// <summary>
    /// Procedural slapstick motion for Peter Rubclub:
    /// gait bob, frantic arm/leg swing, desperate waddle when bladder is high,
    /// lean into turns/acceleration, secondary backpack bounce, head look,
    /// and a gentle breathing idle that never freezes.
    /// </summary>
    public class PeterMotion : MonoBehaviour
    {
        [Header("References")]
        public PeterController controller;
        public Transform visualRoot;
        public Transform torsoPivot;
        public Transform headPivot;
        public Transform leftArm;
        public Transform rightArm;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform backpack;

        [Header("Motion Tuning (editable live!)")]
        public float stepFrequency = 2.65f;
        public float bobAmplitude = 0.08f;
        public float limbSwingAngle = 42f;
        public float leanAngle = 10f;
        public float waddleRollAngle = 12f;
        public float idleBreatheFreq = 0.55f;
        public float idleBreatheAmp = 0.025f;

        public Vector3 CurrentBodyLocalPos => torsoPivot != null ? torsoPivot.localPosition : Vector3.zero;
        public Quaternion CurrentLimbLocalRot => leftLeg != null ? leftLeg.localRotation : Quaternion.identity;

        private float gaitPhase;
        private float blendedSpeed;
        private float squashTimer;
        private float squashIntensity;
        private Vector3 baseVisualScale = Vector3.one;
        private Vector3 baseTorsoLocalPos;
        private Vector3 baseBackpackLocalPos;
        private float smoothedYawLean;

        private void Awake()
        {
            if (visualRoot != null) baseVisualScale = visualRoot.localScale;
            if (torsoPivot != null) baseTorsoLocalPos = torsoPivot.localPosition;
            if (backpack != null) baseBackpackLocalPos = backpack.localPosition;
        }

        public void TriggerSquash(float intensity = 0.18f, float duration = 0.16f)
        {
            squashIntensity = intensity;
            squashTimer = duration;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float targetSpeed = controller != null ? controller.NormalizedSpeed : 0f;
            bool urgent = GameLoop.Instance != null && GameLoop.Instance.IsUrgentBladder;

            // Smooth blend to zero over ~0.3s so Peter settles cleanly into idle breathing
            blendedSpeed = Mathf.MoveTowards(blendedSpeed, targetSpeed, dt * 3.5f);

            float freq = stepFrequency * (urgent ? 1.35f : 1f);
            if (blendedSpeed > 0.02f)
            {
                gaitPhase += dt * freq * Mathf.PI * 2f * Mathf.Max(0.45f, blendedSpeed);
            }

            float idleTime = Time.time * idleBreatheFreq * Mathf.PI * 2f;
            float idleBob = Mathf.Sin(idleTime) * idleBreatheAmp * (1f - blendedSpeed);
            float runBob = Mathf.Abs(Mathf.Sin(gaitPhase)) * bobAmplitude * blendedSpeed;

            if (torsoPivot != null)
            {
                torsoPivot.localPosition = baseTorsoLocalPos + new Vector3(0f, idleBob + runBob, 0f);

                float rollAmp = urgent ? waddleRollAngle : 3.5f;
                float roll = Mathf.Sin(gaitPhase * 0.5f) * rollAmp * blendedSpeed;
                if (urgent && blendedSpeed <= 0.05f)
                {
                    // Nervous pee dance even when standing still!
                    roll = Mathf.Sin(Time.time * 11f) * 5.5f;
                }
                float pitch = leanAngle * blendedSpeed;
                float targetYawLean = controller != null ? -controller.moveInput.x * 7f * blendedSpeed : 0f;
                smoothedYawLean = Mathf.Lerp(smoothedYawLean, targetYawLean, Mathf.Clamp01(dt * 8f));
                torsoPivot.localRotation = Quaternion.Euler(pitch, smoothedYawLean, roll);
            }

            float swing = Mathf.Sin(gaitPhase) * limbSwingAngle * blendedSpeed;
            float idleArmSway = Mathf.Sin(idleTime + 0.8f) * 4f * (1f - blendedSpeed);

            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(swing, 0f, urgent ? 8f : 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-swing, 0f, urgent ? -8f : 0f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-swing * 0.85f + idleArmSway, 0f, urgent ? 24f : 8f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(swing * 0.85f - idleArmSway, 0f, urgent ? -24f : -8f);

            if (headPivot != null)
            {
                float headNod = Mathf.Sin(idleTime * 1.1f) * 2.5f * (1f - blendedSpeed);
                float headLookYaw = controller != null ? Mathf.Clamp(controller.moveInput.x * 22f, -35f, 35f) : 0f;
                headPivot.localRotation = Quaternion.Lerp(
                    headPivot.localRotation,
                    Quaternion.Euler(headNod - pitchOffset(blendedSpeed), headLookYaw, -Mathf.Sin(gaitPhase * 0.5f) * 3f * blendedSpeed),
                    Mathf.Clamp01(dt * 7f));
            }

            if (backpack != null)
            {
                // Secondary motion: backpack bounces slightly delayed behind Peter's stride
                float packLag = Mathf.Sin(gaitPhase - 0.85f) * 0.045f * blendedSpeed;
                backpack.localPosition = baseBackpackLocalPos + new Vector3(0f, packLag, 0f);
            }

            if (visualRoot != null)
            {
                if (squashTimer > 0f)
                {
                    squashTimer -= dt;
                    float s = Mathf.Clamp01(squashTimer / 0.16f) * squashIntensity;
                    visualRoot.localScale = new Vector3(
                        baseVisualScale.x * (1f + s * 0.8f),
                        baseVisualScale.y * (1f - s),
                        baseVisualScale.z * (1f + s * 0.8f));
                }
                else
                {
                    visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, baseVisualScale, Mathf.Clamp01(dt * 12f));
                }
            }
        }

        private float pitchOffset(float s)
        {
            return 4f * s;
        }
    }
}

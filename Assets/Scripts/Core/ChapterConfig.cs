using UnityEngine;

namespace LostPassenger.Core
{
    /// <summary>
    /// Editable story & balance config for a chapter. Create one per chapter
    /// (Chapter 1 Frankfurt, Chapter 2 Wrong Currency, Chapter 3 Wild Cairo)
    /// so you can change timers, speeds, jokes, and messages right in the Inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "ChapterConfig", menuName = "Lost Passenger/Chapter Config")]
    public class ChapterConfig : ScriptableObject
    {
        [Header("Chapter Identity")]
        public string chapterId = "ch1_frankfurt";
        public string gameTitle = "LOST PASSENGER";
        public string chapterSubtitle = "CHAPTER 1: FRANKFURT LAST CALL";
        public string goalText = "REACH GATE B42 -> CAIRO";

        [Header("Timing & Bladder Pressure")]
        public float boardingTimeSeconds = 55f;
        public float startingBladder = 22f;
        public float bladderFillPerSecond = 2.6f;
        public float bladderWaddleThreshold = 68f;
        public float bladderSprintMultiplier = 1.45f;
        public float bathroomReliefDuration = 1.6f;
        public float bathroomReliefAmount = 100f;
        public float suitcaseBladderSpike = 14f;
        public float suitcaseTimePenalty = 0f;
        public float wetFloorSlipSeconds = 1.1f;

        [Header("Movement Tuning")]
        public float walkSpeed = 6.2f;
        public float sprintSpeed = 9.0f;
        public float waddleSpeedMultiplier = 0.58f;
        public float turnSpeed = 14f;

        [Header("Story Copy (edit freely!)")]
        [TextArea] public string titlePrompt = "TAP OR PRESS ENTER TO SPRINT FOR THE GATE";
        [TextArea] public string winHeadline = "BOARDED!";
        [TextArea] public string winSubtext = "Peter made it to Cairo... still holding only US Dollars and zero eSIM.";
        [TextArea] public string loseHeadline = "FLIGHT DEPARTED";
        [TextArea] public string losePhoneSender = "Peter Rubclub";
        [TextArea] public string losePhoneMessage = "which gate to go to?";
        [TextArea] public string loseSubtext = "Your friends watched the plane take off while you looked for the bathroom.";
    }
}

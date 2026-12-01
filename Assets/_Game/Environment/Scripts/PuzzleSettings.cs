using UnityEngine;

namespace LightsOut
{
    /// <summary>
    /// Values shared between the environment (Member B) and the interactions (Member A).
    /// A fresh random 4-digit door code is generated each run so the wall text and keypad always match.
    /// </summary>
    public static class PuzzleSettings
    {
        public const string DefaultDoorCode = "4071";

        public static string DoorCode { get; private set; } = DefaultDoorCode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void InitOnPlay()
        {
            RandomizeDoorCode();
        }

        /// <summary>Generates a new random 4-digit passcode (avoiding trivial all-identical digits).</summary>
        public static string RandomizeDoorCode()
        {
            int code;
            do
            {
                code = Random.Range(0, 10000);
            }
            while (code % 1111 == 0); // skip 0000, 1111, ..., 9999

            DoorCode = code.ToString("D4");
            return DoorCode;
        }
    }
}

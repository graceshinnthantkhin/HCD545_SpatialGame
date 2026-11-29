using System;
using UnityEngine;

namespace LightsOut.UI
{
    /// <summary>Where the player is in the escape. Drives the hint text and the menu status line.</summary>
    public enum GameStage
    {
        GrabFlashlight = 0,
        FindFuses = 1,
        InsertFuses = 2,
        PullBreaker = 3,
        EnterCode = 4,
        Escaped = 5,
    }

    /// <summary>
    /// The one place Member A's gameplay scripts and Member C's UI talk to each other,
    /// so neither side needs a scene reference to the other.
    ///
    /// Member A calls (all optional; the UI still works without them):
    ///   GameUIBridge.NotifyFlashlightGrabbed();      // first grab of the torch (also auto-detected)
    ///   GameUIBridge.SetFusesInserted(count);        // 0..3, from the fuse box sockets
    ///   GameUIBridge.SetStage(GameStage.EnterCode);  // after the breaker is pulled
    ///   GameUIBridge.NotifyGameWon();                // door opened
    ///
    /// Member A can read: IsPaused, HasStarted, IsSeated, Stage.
    /// </summary>
    public static class GameUIBridge
    {
        public const int FuseCount = 3;

        public static bool HasStarted { get; private set; }
        public static bool IsPaused { get; private set; }
        public static bool IsSeated { get; private set; }
        public static bool FlashlightHasBeenGrabbed { get; private set; }
        public static GameStage Stage { get; private set; }
        public static int FusesInserted { get; private set; }

        public static event Action GameStarted;
        public static event Action<bool> PausedChanged;
        public static event Action<bool> SeatedChanged;
        public static event Action<GameStage> StageChanged;
        public static event Action FlashlightGrabbed;
        public static event Action GameWon;

        public static void NotifyFlashlightGrabbed()
        {
            if (FlashlightHasBeenGrabbed) return;
            FlashlightHasBeenGrabbed = true;
            TestSessionLogger.Log("flashlight_grabbed");
            FlashlightGrabbed?.Invoke();
            if (Stage == GameStage.GrabFlashlight) SetStage(GameStage.FindFuses);
        }

        public static void SetFusesInserted(int count)
        {
            count = Mathf.Clamp(count, 0, FuseCount);
            if (count == FusesInserted) return;
            FusesInserted = count;
            TestSessionLogger.Log("fuses_inserted", count.ToString());

            if (count >= FuseCount && Stage < GameStage.PullBreaker) SetStage(GameStage.PullBreaker);
            else if (count > 0 && Stage < GameStage.InsertFuses) SetStage(GameStage.InsertFuses);
            else StageChanged?.Invoke(Stage); // refresh the "Fuses n/3" status line
        }

        public static void SetStage(GameStage stage)
        {
            if (stage == Stage) return;
            Stage = stage;
            TestSessionLogger.Log("stage", stage.ToString());
            StageChanged?.Invoke(stage);
        }

        public static void NotifyGameWon()
        {
            SetStage(GameStage.Escaped);
            TestSessionLogger.Log("game_won");
            GameWon?.Invoke();
        }

        internal static void MarkStarted()
        {
            if (HasStarted) return;
            HasStarted = true;
            GameStarted?.Invoke();
        }

        internal static void SetPausedInternal(bool paused)
        {
            if (paused == IsPaused) return;
            IsPaused = paused;
            PausedChanged?.Invoke(paused);
        }

        internal static void SetSeatedInternal(bool seated)
        {
            if (seated == IsSeated) return;
            IsSeated = seated;
            SeatedChanged?.Invoke(seated);
        }

        /// <summary>Clears round progress before a restart. Seated/standing is a player preference and is kept.</summary>
        internal static void ResetRound()
        {
            HasStarted = false;
            IsPaused = false;
            FlashlightHasBeenGrabbed = false;
            Stage = GameStage.GrabFlashlight;
            FusesInserted = 0;
        }

        // Domain reload can be off in the editor, so static state is cleared on every Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ResetRound();
            IsSeated = false;
            GameStarted = null;
            PausedChanged = null;
            SeatedChanged = null;
            StageChanged = null;
            FlashlightGrabbed = null;
            GameWon = null;
        }
    }
}

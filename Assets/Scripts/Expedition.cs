using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastDescent
{
    public enum ExpeditionMode { Solo, Host, Guest, VR }
    public enum SledPartKind { Frame, LeftRunner, RightRunner, Strap }

    public static class Expedition
    {
        public const int Complete = 15;
        public static ExpeditionMode Mode;
        public static string Address = "127.0.0.1";
        public static int Installed;
        public static int Seed;
        public static bool HardLanding;
        public static bool RescuingCrew;
        public static bool PracticeOnly;
        public static float LaunchSpeed;
        public static bool BoosterAttached;
        public static bool Evidence;
        public static float Volume = 0.75f;
        public static bool InvertLook;
        public static float Sensitivity = 1f;

        public static void Begin(ExpeditionMode mode, string address, bool practiceOnly = false)
        {
            Mode = mode;
            PracticeOnly = practiceOnly;
            HardLanding = RescuingCrew = false;
            LaunchSpeed = 0;
            BoosterAttached = Evidence = false;
            Address = address;
            Seed = mode is ExpeditionMode.Host or ExpeditionMode.Guest
                ? 1432 : Random.Range(1, int.MaxValue);
            Installed = 0;
            SceneManager.LoadScene(mode switch
            {
                ExpeditionMode.Solo => "Flight",
                ExpeditionMode.VR => "WorkshopVR",
                _ => "Crash"
            });
        }

        public static string PartName(SledPartKind kind) => kind switch
        {
            SledPartKind.Frame => "рама",
            SledPartKind.LeftRunner => "левый полоз",
            SledPartKind.RightRunner => "правый полоз",
            _ => "ремень"
        };
    }
}

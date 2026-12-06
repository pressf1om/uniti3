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
        public static float Volume = 0.75f;
        public static bool InvertLook;
        public static float Sensitivity = 1f;

        public static void Begin(ExpeditionMode mode, string address)
        {
            Mode = mode;
            Address = address;
            Seed = mode is ExpeditionMode.Host or ExpeditionMode.Guest
                ? 1432 : Random.Range(1, int.MaxValue);
            Installed = 0;
            SceneManager.LoadScene(mode == ExpeditionMode.VR ? "WorkshopVR" : "Crash");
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

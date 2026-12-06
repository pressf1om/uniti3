using UnityEngine;

namespace LastDescent
{
    public abstract class Salvage : MonoBehaviour
    {
        public abstract string Label { get; }
        public abstract bool Fit(CrashSite site);
    }
}

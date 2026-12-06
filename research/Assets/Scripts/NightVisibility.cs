using UnityEngine;

namespace LastDescent
{
    [RequireComponent(typeof(Camera))]
    public sealed class NightVisibility : MonoBehaviour
    {
        Material veil;

        void Awake()
        {
            GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth;
            veil=new Material(Resources.Load<Shader>("Shaders/NightVeil"));
        }

        void OnRenderImage(RenderTexture source,RenderTexture destination)
            => Graphics.Blit(source,destination,veil);

        void OnDestroy()
        {
            if(veil!=null)Destroy(veil);
        }
    }
}

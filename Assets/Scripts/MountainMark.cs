using System.Collections.Generic;
using UnityEngine;

namespace LastDescent
{
    public sealed class MountainMark : MonoBehaviour
    {
        static readonly Vector2[][] Glyph =
        {
            new Vector2[] {new(-.53f,-.25f),new(-.15f,.43f),new(.22f,-.40f),new(.57f,.21f)},
            new Vector2[] {new(-.55f,.03f),new(-.21f,.03f),new(-.04f,.22f),new(.21f,.03f),new(.59f,.03f)},
            new Vector2[] {new(.00f,-.51f),new(.08f,-.63f),new(.16f,-.49f)}
        };
        readonly List<LineRenderer> strokes = new();
        Material material;
        public bool Lit { get; private set; }

        public void Draw(Vector3 position,float scale,float angle = 0)
        {
            transform.SetPositionAndRotation(position,Quaternion.Euler(0,angle,0));
            material = new Material(Resources.Load<Shader>("Shaders/Marker"));
            foreach (var contour in Glyph)
            {
                var child = new GameObject("Насечка");
                child.transform.SetParent(transform,false);
                var line = child.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.sharedMaterial = material;
                line.widthMultiplier = scale*.048f;
                line.numCornerVertices = 2;
                line.positionCount = contour.Length;
                for (int i=0;i<contour.Length;i++) line.SetPosition(i,new Vector3(contour[i].x,contour[i].y,0)*scale);
                strokes.Add(line);
            }
            SetLit(false);
        }

        public void SetLit(bool lit)
        {
            Lit = lit;
            Color color = SetDesign.Hex(lit ? "FFD857" : "101923");
            foreach (var stroke in strokes) stroke.startColor=stroke.endColor=color;
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}

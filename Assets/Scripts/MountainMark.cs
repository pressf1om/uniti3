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
        float glow;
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
            Lit=lit;
            if (!lit)
            {
                glow=0;
                PaintGlow();
            }
        }

        void Update()
        {
            if (!Lit || glow>=1) return;
            glow=Mathf.MoveTowards(glow,1,Time.deltaTime*.91f);
            PaintGlow();
        }

        void PaintGlow()
        {
            for (int i=0;i<strokes.Count;i++)
            {
                float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(i*.16f,.66f+i*.15f,glow));
                Color color=Color.Lerp(SetDesign.Hex("101923"),SetDesign.Hex("FFD857"),t);
                strokes[i].startColor=strokes[i].endColor=color;
            }
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}

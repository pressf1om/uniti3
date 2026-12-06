using System.Collections.Generic;
using UnityEngine;

namespace LastDescent
{
    public static class MountainBackdrop
    {
        public static void Build(SetDesign art,bool day)
        {
            var tile=Resources.Load<Texture2D>("Models/Mountain/terrain-1518-858");
            if (tile == null) return;
            Color32[] samples=tile.GetPixels32();
            float bottom=float.MaxValue, top=float.MinValue;
            foreach (Color32 sample in samples)
            {
                float h=Elevation(sample);
                bottom=Mathf.Min(bottom,h);
                top=Mathf.Max(top,h);
            }
            const int columns=97;
            const int rows=121;
            var points=new List<Vector3>(columns*rows);
            var triangles=new List<int>((columns-1)*(rows-1)*6);
            for(int row=0;row<rows;row++)
            {
                float t=(float)row/(rows-1);
                float z=-155+t*795;
                for(int column=0;column<columns;column++)
                {
                    float fraction=(float)column/(columns-1);
                    float x=(fraction-.5f)*740;
                    int sx=Mathf.RoundToInt(fraction*(tile.width-1));
                    int sy=Mathf.RoundToInt(t*(tile.height-1));
                    float height=Mathf.InverseLerp(bottom,top,Elevation(samples[sy*tile.width+sx]));
                    float gap=26+6*Mathf.Sin(z*.017f)+10*Mathf.Clamp01((z-190)/110);
                    float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(gap,gap+89,Mathf.Abs(x)));
                    float y=Mathf.Lerp(-.36f,(day?148:109)*Mathf.Pow(height,1.32f)-6,edge);
                    points.Add(new Vector3(x,y,z));
                    if(column==0 || row==0) continue;
                    int d=points.Count-1,c=d-1,b=d-columns,a=b-1;
                    triangles.Add(a);triangles.Add(c);triangles.Add(b);
                    triangles.Add(b);triangles.Add(c);triangles.Add(d);
                }
            }
            var material=new Material(Resources.Load<Shader>("Shaders/AlpineTerrain"));
            material.SetTexture("_SnowTex",Resources.Load<Texture2D>("Models/Snow/snow_01_diff_1k"));
            material.SetTexture("_RockTex",Resources.Load<Texture2D>("Models/Mountain/aerial_rocks_02_diff_1k"));
            material.SetTexture("_RockNormal",Resources.Load<Texture2D>("Models/Mountain/aerial_rocks_02_nor_gl_1k"));
            art.GroundMesh("Горный массив · данные SRTM",points,new[]{triangles},new[]{material},false);
        }

        static float Elevation(Color32 sample) => sample.r*256f+sample.g+sample.b/256f-32768f;
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace LastDescent
{
    public sealed class SetDesign
    {
        public readonly Material Snow = Paint("E4F1F4");
        Material snowGround;
        public Material SnowGround
        {
            get
            {
                if (snowGround != null) return snowGround;
                snowGround = new Material(ImportedModels.Textured("Snow/snow_01_diff_1k",.20f));
                snowGround.color = Hex("D0DFEB");
                snowGround.mainTextureScale = Vector2.one*34;
                var normal = Resources.Load<Texture2D>("Models/Snow/snow_01_nor_gl_1k");
                if (normal != null)
                {
                    snowGround.EnableKeyword("_NORMALMAP");
                    snowGround.SetTexture("_BumpMap",normal);
                    snowGround.SetFloat("_BumpScale",.38f);
                }
                return snowGround;
            }
        }
        public readonly Material Ice = Paint("9CBCCD");
        public readonly Material Shade = Paint("B0CBD5");
        public readonly Material Slate = Paint("405665");
        public readonly Material Deep = Paint("20343C");
        public readonly Material Black = Paint("17272B");
        public readonly Material Metal = Paint("B4C6C7");
        public readonly Material White = Paint("E7E3D5");
        public readonly Material Orange = Paint("DE622C");
        public readonly Material Yellow = Paint("F6BC62");
        public readonly Material Red = Paint("903D2D");
        public readonly Material Pine = Paint("334D51");
        public readonly Material Glass = Paint("5A8E9F");
        public readonly Material Brown = Paint("624D41");


        public void Light(Camera camera, bool distant = false, bool night = false, bool blackOut = false)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = blackOut ? new Color(.008f,.010f,.015f) : Hex(night ? "080E1B" : "AEC7D5");
            camera.farClipPlane = blackOut ? 19 : distant ? 720 : 570;
            if (blackOut) camera.gameObject.AddComponent<NightVisibility>();
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = camera.backgroundColor;
            RenderSettings.fogStartDistance = blackOut ? 2.9f : night ? (distant ? 20 : 5) : (distant ? 65 : 38);
            RenderSettings.fogEndDistance = blackOut ? 10.2f : night ? (distant ? 130 : 40) : (distant ? 420 : 260);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = blackOut ? new Color(.014f,.018f,.024f) : Hex(night ? "34465D" : "B7CCD8");
            RenderSettings.ambientEquatorColor = blackOut ? Color.black : Hex(night ? "263449" : "9FAEBD");
            RenderSettings.ambientGroundColor = blackOut ? Color.black : Hex(night ? "161D2C" : "77848D");
            var sun = new GameObject("Морозное солнце").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Hex(night ? "B5D6FF" : "FFE3BF");
            sun.intensity = blackOut ? 0 : night ? (distant ? .43f : .17f) : 1.18f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .69f;
            sun.transform.rotation = Quaternion.Euler(37, -38, 0);
            QualitySettings.shadowDistance = distant ? 95 : 66;
            QualitySettings.antiAliasing = 4;
        }

        public static Light Lamp(string label, Vector3 pos, string color, float intensity, float range,
            Transform parent = null)
        {
            var lamp = new GameObject(label).AddComponent<Light>();
            lamp.transform.SetParent(parent,false);
            lamp.transform.localPosition = pos;
            lamp.type = LightType.Point;
            lamp.color = Hex(color);
            lamp.intensity = intensity;
            lamp.range = range;
            return lamp;
        }

        public void Stars()
        {
            var random = new System.Random(201);
            var points = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < 115; i++)
            {
                float angle = i*2.39996f;
                float y = 31+random.Next(84);
                var p = new Vector3(Mathf.Cos(angle)*114,y,Mathf.Sin(angle)*114);
                var side = Vector3.Cross(p.normalized,Vector3.up).normalized*(.035f+random.Next(8)*.012f);
                var up = Vector3.Cross(side,p.normalized);
                int n = points.Count;
                points.Add(p+up);
                points.Add(p+side);
                points.Add(p-up);
                points.Add(p-side);
                triangles.AddRange(new[] {n,n+1,n+2,n,n+2,n+3});
            }
            var material = new Material(Resources.Load<Shader>("Shaders/Stars"));
            GroundMesh("Звёзды",points,new[] { triangles },new[] { material },false);
        }

        public static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color;
        }

        static Material Paint(string value)
        {
            var material = new Material(Shader.Find("Standard")) { color = Hex(value) };
            material.SetFloat("_Glossiness", .14f);
            return material;
        }

        public GameObject Box(string name, Vector3 position, Vector3 size, Material material,
            Transform parent = null, bool solid = false)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            if (parent != null) box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            box.GetComponent<Collider>().enabled = solid;
            return box;
        }

        public GameObject Stretch(string name, Vector3 a, Vector3 b, float width, Material material,
            Transform parent = null)
        {
            var beam = Box(name, (a + b) * .5f, new Vector3(width, width, Vector3.Distance(a, b)), material, parent);
            beam.transform.localRotation = Quaternion.LookRotation(b - a);
            return beam;
        }

        public GameObject Rock(string name, Vector3 position, Vector3 size, Material material,
            float yaw, bool solid = false)
        {
            string file = (Mathf.Abs((int)yaw) % 3) switch
            {
                0 => "rock_smallA",
                1 => "rock_smallD",
                _ => "rock_smallF"
            };
            var obj = ImportedModels.Place(name,"Nature/"+file,position,Quaternion.Euler(0,yaw,0),
                new Vector3(size.x*1.75f,size.y,size.z*1.75f),null,material);
            if (solid)
            {
                var collider = obj.AddComponent<BoxCollider>();
                collider.center = new Vector3(0,size.y*.35f,0);
                collider.size = new Vector3(size.x*1.3f,size.y*.7f,size.z*1.3f);
            }
            return obj;
        }

        public void Tree(Vector3 position,float size)
        {
            bool alternate = (Mathf.RoundToInt(position.z) & 1) == 0;
            var id = alternate ? "tree_pineTallA_detailed" : "tree_pineTallC_detailed";
            ImportedModels.Place("Хвойное дерево","Nature/"+id,position,
                Quaternion.Euler(0,position.z*37,0),new Vector3(size*2.7f,0,0));
        }

        public void Ridge()
        {
            var random = new System.Random(102);
            for (int i = 0; i < 23; i++)
            {
                float angle = i * Mathf.PI * 2 / 23;
                float r = 106 + random.Next(35);
                var center = new Vector3(Mathf.Cos(angle) * r, -26, Mathf.Sin(angle) * r + 22);
                Peak(center, 21 + random.Next(25), 41 + random.Next(52), i * .91f, i % 2 == 0 ? Shade : Ice);
            }
        }

        public void Peak(Vector3 center, float width, float height, float phase, Material stone)
        {
            var vertices = new List<Vector3>();
            var baseFaces = new List<int>();
            var snowFaces = new List<int>();
            Vector3 summit = center + new Vector3(width * .15f, height, width * -.18f);
            for (int i = 0; i < 8; ++i)
            {
                Vector3 a = Ring(i), b = Ring(i + 1);
                var topA = Vector3.Lerp(a, summit, .46f + .18f * Mathf.Sin(i * 4.2f + phase));
                var topB = Vector3.Lerp(b, summit, .46f + .18f * Mathf.Sin((i + 1) % 8 * 4.2f + phase));
                Face(a, topB, b, baseFaces);
                Face(a, topA, topB, baseFaces);
                Face(topA, summit, topB, snowFaces);
            }
            GroundMesh("Горный хребет", vertices, new[] { baseFaces, snowFaces }, new[] { stone, Snow }, false);

            Vector3 Ring(int i)
            {
                int step = i % 8;
                float a = step * Mathf.PI / 4f + phase;
                return center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (width * (step % 2 == 0 ? 1 : .72f));
            }

            void Face(Vector3 a, Vector3 b, Vector3 c, List<int> faces)
            {
                for (int i = 0; i < 3; i++) faces.Add(vertices.Count + i);
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
            }
        }

        public GameObject GroundMesh(string name, List<Vector3> vertices, List<int>[] sections,
            Material[] materials, bool collision)
        {
            var mesh = new Mesh { name = name, subMeshCount = sections.Length };
            mesh.SetVertices(vertices);
            var coordinates = new List<Vector2>(vertices.Count);
            foreach (Vector3 vertex in vertices) coordinates.Add(new Vector2(vertex.x,vertex.z)*.019f);
            mesh.SetUVs(0,coordinates);
            for (int i = 0; i < sections.Length; i++) mesh.SetTriangles(sections[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            var root = new GameObject(name);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.AddComponent<MeshRenderer>().sharedMaterials = materials;
            if (collision) root.AddComponent<MeshCollider>().sharedMesh = mesh;
            return root;
        }

        public GameObject Wreck(Vector3 origin)
        {
            var root = ImportedModels.Place("Разбившийся Ан-2","Aircraft/an2_crashed",origin,
                Quaternion.Euler(0,-19,0),new Vector3(14.3f,0,0),null,
                ImportedModels.Textured("Aircraft/An2_aeroflot_crashed",.20f));
            foreach (Transform piece in root.GetComponentsInChildren<Transform>())
                if (piece.name.StartsWith("Wheel",System.StringComparison.OrdinalIgnoreCase))
                    piece.gameObject.SetActive(false);
            var fuselage = root.AddComponent<CapsuleCollider>();
            fuselage.center = new Vector3(.18f,1.12f,-.15f);
            fuselage.direction = 2;
            fuselage.radius = .93f;
            fuselage.height = 7.2f;
            return root;
        }

        public void Crate(Vector3 position, float yaw, bool tall = false)
        {
            float height = tall ? 1.07f : .55f;
            var root = ImportedModels.Place("Грузовой ящик","Survival/box-large",position,
                Quaternion.Euler(0,yaw,0),new Vector3(1.1f,height,.73f),null,
                ImportedModels.Textured("Survival/Textures/colormap",.16f));
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0,height*.48f,0);
            box.size = new Vector3(1.06f,height*.96f,.70f);
        }

        public void Flag(Vector3 pos, float yaw, bool tall = false)
        {
            var pole = new GameObject("Сигнальный флажок").transform;
            pole.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            float h = tall ? 2.45f : 1.05f;
            Box("Стойка", new Vector3(0,h/2,0), new Vector3(.045f,h,.045f), Deep,pole);
            Box("Флажок", new Vector3(.19f,h-.13f,0), new Vector3(.38f,.24f,.045f), Orange,pole);
        }

        public void Station(Vector3 pos)
        {
            var root = new GameObject("Метеостанция").transform;
            root.position = pos;
            Box("Фундамент", new Vector3(0,.22f,0),new Vector3(9,.45f,6),Deep,root);
            Box("Метеоблок",new Vector3(0,1.8f,0),new Vector3(8.3f,3,5.2f),White,root);
            Box("Крыша",new Vector3(0,3.45f,0),new Vector3(9,.3f,5.8f),Deep,root);
            Box("Панель двери",new Vector3(.2f,1.43f,-2.65f),new Vector3(1.1f,1.9f,.15f),Orange,root);
            Box("Габарит",new Vector3(.2f,2.6f,-2.73f),new Vector3(.6f,.15f,.08f),Yellow,root);
            for (int i = -2; i <= 2; ++i)
            {
                if (i == 0) continue;
                Box("Окно",new Vector3(i*1.37f,2,-2.64f),new Vector3(1.04f,.79f,.16f),Glass,root);
                Box("Свет",new Vector3(i*1.37f,2,-2.73f),new Vector3(.78f,.54f,.027f),Yellow,root);
            }
            Box("Антенна",new Vector3(2.8f,5.8f,.7f),new Vector3(.13f,4.4f,.13f),Deep,root);
            Box("Траверс",new Vector3(2.8f,7,.7f),new Vector3(2.7f,.07f,.08f),Metal,root);
            Box("Маяк",new Vector3(2.8f,8.1f,.7f),new Vector3(.2f,.22f,.2f),Orange,root);
        }
    }
}

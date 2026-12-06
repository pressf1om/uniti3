using System;
using UnityEngine;

namespace LastDescent
{
    public sealed class NeedleCreature : MonoBehaviour
    {
        sealed class Limb
        {
            public Transform Upper;
            public Transform Lower;
            public Transform End;
            public Vector3 LowerBind;
            public Vector3 EndBind;
            public Quaternion UpperBind;
            public Quaternion LowerRotation;
            public Quaternion EndRotation;
        }

        public float Pace { get; set; } = 1;
        Transform skin;
        Renderer[] renderers;
        Camera camera;
        bool visual = true;
        Limb[] limbs;
        float phase;

        public static NeedleCreature Create(SetDesign art,Transform parent,Vector3 local,float height)
        {
            var obj = new GameObject("Игла");
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition = local;
            obj.transform.localScale = Vector3.one*height/3.6f;
            var creature = obj.AddComponent<NeedleCreature>();
            creature.Begin(art);
            return creature;
        }

        void Begin(SetDesign art)
        {
            skin = ImportedModels.Place("Безликое существо","Creature/entity-rigged",
                Vector3.zero,Quaternion.identity,new Vector3(1.6f,3.8f,.77f),transform).transform;
            camera=Camera.main;
            skin.localPosition = new Vector3(0,-.31f,-.28f);
            skin.localRotation = Quaternion.Euler(37,0,0);
            foreach (var animation in skin.GetComponentsInChildren<Animation>())
                animation.enabled = false;
            var bones = skin.GetComponentsInChildren<Transform>();
            var head = Bone(bones,"Head");
            if (head != null) head.localScale = new Vector3(.86f,1.22f,1.03f);
            limbs = new[]
            {
                Map(bones,"LeftArm","LeftForeArm","LeftHand"),
                Map(bones,"RightArm","RightForeArm","RightHand"),
                Map(bones,"LeftUpLeg","LeftLeg","LeftFoot"),
                Map(bones,"RightUpLeg","RightLeg","RightFoot")
            };
            var boneTint = new Material(art.Metal) { color = SetDesign.Hex("788591") };
            for(int i=0;i<2;i++)
            {
                var limb = limbs[i];
                if (limb == null) continue;
                for (int needle=0;needle<2;needle++)
                {
                    var blade = Needle(boneTint);
                    blade.transform.SetParent(limb.End,false);
                    blade.transform.localPosition = new Vector3((needle-.5f)*.15f,0,0);
                    blade.transform.localRotation = Quaternion.Euler(0,-9+needle*17,0);
                    blade.transform.localScale = new Vector3(.059f,.061f,.72f-needle*.14f);
                }
            }
            renderers=GetComponentsInChildren<Renderer>();
            foreach (var renderer in renderers)
            {
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                if(renderer is SkinnedMeshRenderer skinned)
                {
                    skinned.updateWhenOffscreen=false;
                    skinned.quality=SkinQuality.Bone2;
                }
            }
        }

        static GameObject Needle(Material material)
        {
            var obj = new GameObject("Длинный отросток");
            var mesh = new Mesh { name = "Tapered needle" };
            mesh.vertices = new Vector3[] {new(-.5f,-.5f,0),new(.5f,-.5f,0),new(.5f,.5f,0),new(-.5f,.5f,0),new(0,0,1)};
            mesh.triangles = new[] {0,1,4,1,2,4,2,3,4,3,0,4,0,3,2,0,2,1};
            mesh.RecalculateNormals();
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
            return obj;
        }

        static Transform Bone(Transform[] bones,string id)
            => Array.Find(bones,b => b.name.Equals(id,StringComparison.OrdinalIgnoreCase)
                || b.name.EndsWith(":"+id,StringComparison.OrdinalIgnoreCase));

        static Limb Map(Transform[] bones,string upper,string lower,string end)
        {
            var a=Bone(bones,upper);
            var b=Bone(bones,lower);
            var c=Bone(bones,end);
            if (a == null || b == null || c == null) return null;
            return new Limb {Upper=a,Lower=b,End=c,UpperBind=a.localRotation,
                LowerBind=b.localPosition,LowerRotation=b.localRotation,EndBind=c.localPosition,EndRotation=c.localRotation};
        }

        void LateUpdate()
        {
            if(camera != null)
            {
                float distance=(camera.transform.position-transform.position).sqrMagnitude;
                bool show=distance>.40f && distance<4700;
                if (visual!=show)
                {
                    visual=show;
                    foreach(var renderer in renderers) renderer.enabled=show;
                }
                if(!show)return;
            }
            phase += Time.deltaTime*(Pace > .1f ? 2.5f+Pace*2.8f : 1.3f);
            skin.localPosition = new Vector3(0,-.31f+Mathf.Sin(2*phase)*.048f,-.28f);
            skin.localRotation = Quaternion.Euler(39+Mathf.Sin(phase)*3,0,Mathf.Sin(phase)*3.7f);
            for(int i=0;i<4;i++)
            {
                Limb limb = limbs[i];
                if (limb == null) continue;
                float side = i%2 == 0 ? -.85f : .85f;
                float cycle = phase+((i==0||i==3)?0:Mathf.PI);
                float stride = Mathf.Cos(cycle)*(Pace > .1f ? .43f : .09f);
                float lift = Mathf.Max(0,Mathf.Sin(cycle))*(i<2 ? .25f : .17f);
                Vector3 joint = i<2 ? new Vector3(side*1.03f,1.09f,.59f+stride*.49f)
                    : new Vector3(side*.5f,.66f,-.46f+stride*.35f);
                Vector3 contact = i<2 ? new Vector3(side,.18f+lift,1.34f+stride)
                    : new Vector3(side*.49f,.12f+lift,-.96f+stride*.53f);
                Pose(limb,transform.TransformPoint(joint),transform.TransformPoint(contact));
            }
        }

        static void Pose(Limb limb,Vector3 joint,Vector3 contact)
        {
            limb.Upper.localRotation = limb.UpperBind;
            limb.Lower.localPosition = limb.LowerBind;
            limb.Lower.localRotation = limb.LowerRotation;
            limb.End.localPosition = limb.EndBind;
            limb.End.localRotation = limb.EndRotation;
            limb.Upper.rotation = Quaternion.FromToRotation(limb.Lower.position-limb.Upper.position,joint-limb.Upper.position)*limb.Upper.rotation;
            limb.Lower.position=joint;
            limb.Lower.rotation = Quaternion.FromToRotation(limb.End.position-joint,contact-joint)*limb.Lower.rotation;
            limb.End.position=contact;
            limb.End.rotation=Quaternion.LookRotation((contact-joint).normalized,Vector3.up);
        }
    }
}

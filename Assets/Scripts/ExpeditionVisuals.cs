using System;
using UnityEngine;

namespace LastDescent
{
    public static class ExpeditionVisuals
    {
        public static GameObject Sled(SetDesign art, Vector3 position, Transform parent = null, bool field = false)
        {
            var sled = new GameObject("Сани");
            sled.transform.SetParent(parent, false);
            sled.transform.localPosition = position;
            for (int i = 0; i < 4; i++)
            {
                var part = (SledPartKind)i;
                if (field) FieldPiece(art,part,sled.transform,Mount(part));
                else Part(art,part,sled.transform,Mount(part));
            }
            return sled;
        }

        public static Vector3 Mount(SledPartKind kind) => kind switch
        {
            SledPartKind.LeftRunner => new Vector3(-.475f,0,0),
            SledPartKind.RightRunner => new Vector3(.475f,0,0),
            SledPartKind.Strap => new Vector3(0,.485f,-.15f),
            _ => new Vector3(0,.42f,0)
        };

        public static GameObject Part(SetDesign art, SledPartKind kind, Transform parent, Vector3 local)
        {
            var root = new GameObject(Expedition.PartName(kind));
            root.transform.SetParent(parent, false);
            root.transform.localPosition = local;
            ImportedModels.SledPiece(root.transform,kind);
            return root;
        }

        public static GameObject FieldMaterial(SetDesign art,SledPartKind kind,Vector3 position)
        {
            if (kind == SledPartKind.Strap) return Part(art,kind,null,position);
            string id = kind == SledPartKind.Frame ? "resource-planks" : "resource-wood";
            var root = ImportedModels.Place(Expedition.PartName(kind),"Survival/"+id,position,Quaternion.identity,
                kind == SledPartKind.Frame ? new Vector3(1.21f,.24f,1.12f) : new Vector3(.69f,.29f,1.73f),
                null,ImportedModels.Textured("Survival/Textures/colormap",.09f));
            root.transform.localPosition -= Vector3.up*.10f;
            return root;
        }

        public static GameObject FieldPiece(SetDesign art,SledPartKind kind,Transform parent,Vector3 position)
        {
            var root = new GameObject("Самодельная "+Expedition.PartName(kind));
            root.transform.SetParent(parent,false);
            root.transform.localPosition = position;
            var wood = ImportedModels.Textured("Survival/Textures/colormap",.08f);
            switch (kind)
            {
                case SledPartKind.Frame:
                    for (int i=0;i<3;i++)
                    {
                        float x = (i-1)*.28f;
                        var plank = ImportedModels.Place("Подогнанная доска","Survival/resource-planks",
                            new Vector3(x,-.025f,i*.08f-.10f),Quaternion.Euler(0,-6+i*5,0),
                            new Vector3(.25f,.105f,1.58f-i*.12f),root.transform,wood);
                        plank.transform.localRotation *= Quaternion.Euler(0,0,(i-1)*3.2f);
                    }
                    for (int i=-1;i<=1;i+=2)
                        art.Stretch("Перекошенная рейка",new Vector3(-.61f,-.04f,i*.50f),
                            new Vector3(.55f,-.10f,i*.43f),.105f,art.Brown,root.transform);
                    break;
                case SledPartKind.LeftRunner:
                case SledPartKind.RightRunner:
                    ImportedModels.SledPiece(root.transform,kind);
                    int side = kind == SledPartKind.LeftRunner ? -1 : 1;
                    root.transform.localRotation = Quaternion.Euler(0,side*4,side*2);
                    art.Stretch("Подпорка",new Vector3(0,.16f,-.44f),new Vector3(-side*.16f,.41f,-.57f),.08f,art.Brown,root.transform);
                    art.Stretch("Подпорка",new Vector3(0,.18f,.55f),new Vector3(-side*.13f,.40f,.36f),.085f,art.Brown,root.transform);
                    break;
                default:
                    ImportedModels.SledPiece(root.transform,kind);
                    for (int i=0;i<5;i++)
                        art.Stretch("Виток стропы",new Vector3(-.48f,.015f,-.48f+i*.041f),
                            new Vector3(.49f,.036f,-.46f+i*.041f),.024f,art.Red,root.transform);
                    art.Box("Кусок брезента",new Vector3(-.19f,.015f,.08f),
                        new Vector3(.57f,.043f,.83f),art.Pine,root.transform).transform.localRotation=Quaternion.Euler(0,10,0);
                    break;
            }
            return root;
        }

        public static ParticleSystem Snow(SetDesign art, Transform target, bool trail)
        {
            var obj = new GameObject(trail ? "Снег из-под полозьев" : "Ветер и снег");
            obj.transform.SetParent(target, false);
            obj.transform.localPosition = trail ? new Vector3(0,.15f,-.8f) : new Vector3(0,5,9);
            obj.transform.localRotation = Quaternion.Euler(trail ? -35 : 68,trail ? 180 : -30,0);
            var particles = obj.AddComponent<ParticleSystem>();
            particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var config = particles.main;
            config.loop = true;
            config.startLifetime = trail ? .49f : 3.9f;
            config.startSpeed = trail ? 4f : 2.4f;
            config.startSize = trail ? new ParticleSystem.MinMaxCurve(.06f,.21f) : new ParticleSystem.MinMaxCurve(.021f,.055f);
            config.startColor = new Color(.91f,.98f,1,.82f);
            config.maxParticles = trail ? 115 : 155;
            config.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = trail ? 0 : 38;
            var shape = particles.shape;
            shape.shapeType = trail ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Box;
            shape.angle = 31;
            shape.radius = .38f;
            shape.scale = trail ? Vector3.one : new Vector3(21,17,1);
            var renderer = obj.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = new Material(Resources.Load<Shader>("Shaders/Snow"));
            particles.Play();
            return particles;
        }

        public static AudioSource Wind(GameObject owner)
        {
            var source = owner.AddComponent<AudioSource>();
            source.loop = true;
            source.clip = Resources.Load<AudioClip>("Audio/Wind");
            source.volume = .35f;
            source.Play();
            return source;
        }

        public static AudioSource Detector(GameObject target)
        {
            const int rate = 22050;
            var data = new float[rate];
            for (int i=0;i<data.Length;i++)
            {
                float t = (float)i/rate;
                float pulse = (t*4.9f)%1f;
                data[i] = Mathf.Sin(2*Mathf.PI*1860*t)*Mathf.Exp(-93*pulse)*.42f;
            }
            var clip = AudioClip.Create("Вымышленный датчик груза",rate,1,rate,false);
            clip.SetData(data,0);
            var source = target.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.volume = 0;
            source.spatialBlend = .6f;
            source.Play();
            return source;
        }

        public static void Chime(AudioSource source, bool success = false)
        {
            const int rate = 22050;
            int length = success ? 17500 : 7800;
            var clip = AudioClip.Create(success ? "Сигнал станции" : "Защёлка",length,1,rate,false);
            var samples = new float[length];
            for(int i=0;i<length;i++)
            {
                float t = (float)i/rate;
                float hz = success ? (t < .19f ? 440 : t < .38f ? 554 : 659) : 520;
                samples[i] = Mathf.Sin(2*Mathf.PI*hz*t)*Mathf.Exp(-4*t)*.28f*Mathf.Clamp01(i/100f);
            }
            clip.SetData(samples,0);
            source.PlayOneShot(clip,Expedition.Volume);
        }
    }
}

using System;
using UnityEngine;

namespace LastDescent
{
    public static class ExpeditionVisuals
    {
        public static GameObject Sled(SetDesign art, Vector3 position, Transform parent = null)
        {
            var sled = new GameObject("Сани");
            sled.transform.SetParent(parent, false);
            sled.transform.localPosition = position;
            for (int i = 0; i < 4; i++) Part(art, (SledPartKind)i, sled.transform, Mount((SledPartKind)i));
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
            config.maxParticles = trail ? 170 : 250;
            config.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = trail ? 0 : 47;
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

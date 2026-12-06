using System.Collections.Generic;
using UnityEngine;

namespace LastDescent
{
    public sealed class DescentRun : MonoBehaviour
    {
        public const float FinishDistance = 232;
        const float Lane = 7.7f;
        public float Distance { get; private set; }
        public float Speed { get; private set; }
        public float Elapsed { get; private set; }
        public int Integrity { get; private set; } = 3;
        public bool Finished { get; private set; }
        public bool Crashed { get; private set; }
        public float Impact { get; private set; }
        public string RouteHint => Distance < 91 ? "Держитесь между флажками"
            : Distance < 146 ? "Развилка · обходите скалу по любой стороне"
            : "Вперёд к огням станции";

        static readonly Vector3[] Hazards =
        {
            new(-2.9f,1.05f,23), new(3.3f,1.45f,41), new(.15f,1.23f,57),
            new(-3.6f,1.3f,77), new(3.7f,1.6f,96), new(0,2.07f,117),
            new(-3.1f,1.3f,135), new(4.1f,1.1f,151), new(.09f,1.38f,164),
            new(-4.4f,1.2f,185), new(3.6f,1.67f,198),new(-.62f,1.07f,211)
        };
        readonly HashSet<int> touched = new();
        float lane;
        float sideSpeed;
        float wobble;
        float noHit;
        float steering;
        bool braking;
        bool tucking;
        public bool Driving;
        Camera view;
        Rigidbody body;
        Transform model;
        ParticleSystem trail;
        AudioSource wind;
        AudioSource effects;

        public void Build(Camera camera, SetDesign art)
        {
            view = camera;
            art.Light(camera,true);
            MakeTerrain(art);
            var snow = new GameObject("Траектория саней");
            snow.transform.position = OnTrack(0,0,.09f);
            body = snow.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            model = ExpeditionVisuals.Sled(art,Vector3.zero,snow.transform).transform;
            MakeRider(art);
            trail = ExpeditionVisuals.Snow(art,snow.transform,true);
            wind = ExpeditionVisuals.Wind(gameObject);
            effects = gameObject.AddComponent<AudioSource>();
            ExpeditionVisuals.Snow(art,view.transform,false);
            ResetRun();
        }

        static float Center(float z) => 6.4f*Mathf.Sin(z*.031f)+3.75f*Mathf.Sin(z*.061f);
        static float Height(float z)
        {
            if (z < 0) return 34;
            if (z > FinishDistance) return 34-FinishDistance*.217f;
            return 34-z*.217f+Mathf.Sin(z*.054f)*.96f;
        }

        static Vector3 OnTrack(float z, float lateral, float height = 0)
            => new(Center(z)+lateral,Height(z)+height,z);

        void MakeTerrain(SetDesign art)
        {
            var vertices = new List<Vector3>();
            var main = new List<int>();
            var shoulders = new List<int>();
            const int columns = 13;
            for (int row = 0; row <= 68; row++)
            {
                float z = -31+row*4.5f;
                for (int col = 0; col < columns; col++)
                {
                    float offset = (col-6)*4.6f;
                    float flank = Mathf.Max(0,Mathf.Abs(offset)-9.2f);
                    float lift = flank*(.24f+.19f*Mathf.Sin(z*.067f+col*1.34f));
                    vertices.Add(OnTrack(z,offset,lift));
                    if (row == 0 || col == 0) continue;
                    int d = vertices.Count-1, c = d-1, b = d-columns, a = b-1;
                    var section = col >= 5 && col <= 8 ? main : shoulders;
                    section.Add(a);
                    section.Add(c);
                    section.Add(b);
                    section.Add(b);
                    section.Add(c);
                    section.Add(d);
                }
            }
            art.GroundMesh("Горный спуск",vertices,new[] { main,shoulders },new[] { art.Snow,art.Shade },true);
            for (int i = 0; i < 20; i++)
            {
                float z = i*18-23;
                float y = Height(z);
                art.Peak(new Vector3(-64-(i%3)*14,y-8,z),26+i%5*4,30+i%4*11,i*.75f,art.Ice);
                art.Peak(new Vector3(65+(i%3)*13,y-11,z+6),28+i%4*7,37+i%5*11,i*.59f,art.Shade);
            }
            for (int i = 0; i < Hazards.Length; ++i)
            {
                Vector3 hazard = Hazards[i];
                Vector3 p = OnTrack(hazard.z,hazard.x,-.12f);
                float r = hazard.y;
                art.Rock("Камень на трассе",p,new Vector3(r,r*.86f,r*.87f),art.Slate,i*79);
                art.Rock("Снег на камне",p+Vector3.up*r*.34f,new Vector3(r*.67f,r*.55f,r*.64f),art.Snow,i*79);
            }
            var random = new System.Random(375);
            for (int i = 0; i < 95; i++)
            {
                float z = random.Next(6,253);
                float side = (i%2==0 ? -1 : 1)*(11f+(float)random.NextDouble()*9);
                if (z > 214 && side > 0) continue;
                Vector3 p = OnTrack(z,side,Mathf.Max(0,Mathf.Abs(side)-9)*.26f);
                if (i % 3 == 0 || z > 133) art.Tree(p,.8f+(float)random.NextDouble()*1.5f);
                else art.Rock("Камни у склона",p,new Vector3(1.3f,.9f,1.5f),art.Slate,i*87);
            }
            for (int z = 4; z < FinishDistance; z += 13)
            {
                art.Flag(OnTrack(z,-8.45f),22);
                art.Flag(OnTrack(z,8.45f),-20);
            }
            foreach(float side in new[] { -3.7f,3.7f })
                art.Flag(OnTrack(112,side),0,true);
            art.Station(OnTrack(FinishDistance+7,0,.05f));
            art.Flag(OnTrack(FinishDistance,-3.3f),5,true);
            art.Flag(OnTrack(FinishDistance,3.3f),-5,true);
        }

        void MakeRider(SetDesign art)
        {
            var rider = new GameObject("Пилот").transform;
            rider.SetParent(model,false);
            art.Box("Куртка",new Vector3(0,.87f,-.30f),new Vector3(.53f,.61f,.39f),art.Orange,rider)
                .transform.localRotation = Quaternion.Euler(13,0,0);
            art.Box("Капюшон",new Vector3(0,1.31f,-.25f),new Vector3(.38f,.39f,.4f),art.Orange,rider);
            art.Box("Рюкзак",new Vector3(0,.89f,-.55f),new Vector3(.39f,.47f,.20f),art.Deep,rider);
            foreach(int sign in new[] {-1,1})
            {
                art.Stretch("Ботинок",new Vector3(sign*.21f,.44f,.4f),new Vector3(sign*.21f,.53f,.79f),.18f,art.Deep,rider);
                art.Stretch("Нога",new Vector3(sign*.18f,.49f,-.24f),new Vector3(sign*.20f,.53f,.47f),.21f,art.Black,rider);
                art.Stretch("Перчатка",new Vector3(sign*.32f,.89f,-.17f),new Vector3(sign*.28f,.64f,.29f),.13f,art.Red,rider);
            }
        }

        public void ResetRun()
        {
            Distance = lane = sideSpeed = Elapsed = Impact = wobble = noHit = 0;
            Speed = 4.6f;
            Integrity = 3;
            Finished = Crashed = false;
            touched.Clear();
            body.position = OnTrack(0,0,.12f);
            body.rotation = Quaternion.identity;
            model.localRotation = Quaternion.identity;
            MoveCamera(true);
        }

        public void Drive(bool allowed, float axis, bool brake, bool tuck)
        {
            Driving = allowed && !Finished && !Crashed;
            steering = axis;
            braking = brake;
            tucking = tuck;
            wind.pitch = .89f+Speed*.023f;
            wind.volume = Expedition.Volume*(.28f+Speed*.024f);
            var emission = trail.emission;
            emission.rateOverTime = Driving ? Speed*(brake ? 6 : 3.1f) : 0;
            MoveCamera(false);
        }

        void FixedUpdate()
        {
            if (!Driving) return;
            float dt = Time.fixedDeltaTime;
            Elapsed += dt;
            Impact = Mathf.MoveTowards(Impact,0,dt*1.9f);
            noHit -= dt;
            float target = braking ? 4.4f : tucking ? 21.6f : 15.1f;
            Speed = Mathf.MoveTowards(Speed,target,dt*(braking ? 17 : 3.2f));
            float oldDistance = Distance;
            Distance = Mathf.Min(FinishDistance,Distance+Speed*dt);
            sideSpeed = Mathf.MoveTowards(sideSpeed,steering*(braking ? 8.4f : 7.35f),dt*(braking ? 16 : 13));
            lane = Mathf.Clamp(lane+sideSpeed*dt,-Lane,Lane);
            if (Mathf.Abs(lane) >= Lane) Speed = Mathf.Min(Speed,10.5f);
            CheckObstacles(oldDistance);
            body.MovePosition(OnTrack(Distance,lane,.12f));
            float turn = (Center(Distance+1)-Center(Distance))*.72f;
            body.MoveRotation(Quaternion.Euler(10,turn*26+sideSpeed*2.05f,0));
            wobble = Mathf.Lerp(wobble,-sideSpeed*(braking ? 2.8f : 2f),dt*9);
            model.localRotation = Quaternion.Euler(Mathf.Sin(Elapsed*22)*.8f,0,wobble);
            if (Distance < FinishDistance || Crashed) return;
            Finished = true;
            Speed = 0;
            ExpeditionVisuals.Chime(effects,true);
        }

        void CheckObstacles(float oldDistance)
        {
            float travel = Distance-oldDistance;
            for (int i = 0; i < Hazards.Length; ++i)
            {
                Vector3 hazard = Hazards[i];
                if (touched.Contains(i) || noHit > 0 ||
                    Mathf.Abs(hazard.z-Distance) > hazard.y*.75f+.32f+travel ||
                    Mathf.Abs(hazard.x-lane) > hazard.y*.77f+.44f) continue;
                touched.Add(i);
                noHit = .55f;
                if (Speed > 7.5f) Integrity--;
                Impact = 1;
                Speed *= .48f;
                float side = lane >= hazard.x ? 1 : -1;
                sideSpeed = side*6;
                lane = Mathf.Clamp(lane+side*.49f,-Lane,Lane);
                ExpeditionVisuals.Chime(effects);
                if (Integrity != 0) break;
                Crashed = true;
                Speed = 0;
                break;
            }
        }

        void MoveCamera(bool snap)
        {
            Vector3 point = OnTrack(Distance-5,lane*.78f,2.68f+Speed*.042f);
            point.x += Mathf.Sin(Time.time*42)*Impact*.18f;
            if (snap) view.transform.position = point;
            else view.transform.position = Vector3.Lerp(view.transform.position,point,1-Mathf.Exp(-10*Time.unscaledDeltaTime));
            Vector3 target = OnTrack(Distance+8,lane*.62f,1.06f);
            Quaternion facing = Quaternion.LookRotation(target-view.transform.position);
            view.transform.rotation = snap ? facing : Quaternion.Slerp(view.transform.rotation,facing,1-Mathf.Exp(-9*Time.unscaledDeltaTime));
            view.fieldOfView = Mathf.Lerp(view.fieldOfView,62+Speed*.59f,Time.unscaledDeltaTime*4);
        }
    }
}

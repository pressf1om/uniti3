using System.Collections.Generic;
using UnityEngine;

namespace LastDescent
{
    public sealed class DescentRun : MonoBehaviour
    {
        public const float FinishDistance = 420;
        internal const float ScoutEntrance = 28.5f;
        internal static Vector3 ScoutTarget(bool station)
        {
            float distance = station ? FinishDistance+7 : 2;
            return OnTrack(distance,0,1.2f)+ScoutOffset;
        }
        static Vector3 ScoutOffset => new(0,-Height(0)-.02f,ScoutEntrance);
        const float Lane = 7.7f;
        public float Distance { get; private set; }
        public float Speed { get; private set; }
        public float Elapsed { get; private set; }
        public int Integrity { get; private set; } = 3;
        public bool Finished { get; private set; }
        public bool Crashed { get; private set; }
        public float Impact { get; private set; }
        public bool FirstPerson { get; private set; }
        public string RouteHint => Distance < 91 ? "Держитесь между флажками"
            : Distance < 146 ? "Развилка · обходите скалу по любой стороне"
            : Distance < 227 ? "Камни впереди · держите проход в поле зрения"
            : Distance < 323 ? "Каменный слалом · сбросьте скорость в поворотах"
            : Distance < 397 ? "Ущелье · ищите просветы между скалами"
            : "Вперёд к огням станции";

        static readonly Vector3[] Hazards =
        {
            new(-2.9f,1.05f,23), new(3.3f,1.45f,41), new(.15f,1.23f,57),
            new(-3.6f,1.3f,77), new(3.7f,1.6f,96), new(0,2.07f,117),
            new(-3.1f,1.3f,135), new(4.1f,1.1f,151), new(.09f,1.38f,164),
            new(-4.4f,1.2f,185), new(3.6f,1.67f,198), new(-.62f,1.07f,211),
            new(-2.5f,1.85f,233), new(-.2f,1.35f,237), new(3.5f,1.85f,253),
            new(1.2f,1.2f,257), new(-.7f,1.6f,273), new(-4.4f,2.1f,285),
            new(2.2f,1.65f,302), new(.7f,1.25f,306), new(-3.8f,2.2f,332),
            new(3.65f,2.1f,334), new(.75f,1.6f,350), new(-2.4f,1.8f,368),
            new(3.8f,1.6f,375), new(-.2f,1.4f,391)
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
        Renderer[] riderTorso;
        ParticleSystem trail;
        AudioSource wind;
        AudioSource effects;

        public void Build(Camera camera, SetDesign art)
        {
            view = camera;
            art.Light(camera,true);
            MakeTerrain(art,Vector3.zero,-31f);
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
        internal static float Height(float z)
        {
            if (z < 0) return 34;
            z = Mathf.Min(z,FinishDistance);
            return 34-z*.217f+Mathf.Sin(z*.054f)*.96f;
        }

        static Vector3 OnTrack(float z, float lateral, float height = 0)
            => new(Center(z)+lateral,Height(z)+height,z);

        internal static Collider BuildScoutTerrain(SetDesign art) => MakeTerrain(art,ScoutOffset,0,true);

        static Collider MakeTerrain(SetDesign art,Vector3 offset,float terrainStart,bool scout=false)
        {
            var vertices = new List<Vector3>();
            var main = new List<int>();
            var shoulders = new List<int>();
            const int columns = 13;
            const float rowSpacing = 4.5f;
            const float runout = 44f;
            int rows = Mathf.CeilToInt((FinishDistance+runout-terrainStart)/rowSpacing);
            for (int row = 0; row <= rows; row++)
            {
                float z = terrainStart+row*rowSpacing;
                for (int col = 0; col < columns; col++)
                {
                    float lateral = (col-6)*4.6f;
                    float flank = Mathf.Max(0,Mathf.Abs(lateral)-9.2f);
                    float lift = flank*(.24f+.19f*Mathf.Sin(z*.067f+col*1.34f));
                    vertices.Add(offset+OnTrack(z,lateral,lift));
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
            var ground = art.GroundMesh("Горный спуск",vertices,new[] { main,shoulders },new[] { art.Snow,art.Shade },true);
            int peakPairs = Mathf.CeilToInt((FinishDistance+90)/18);
            for (int i = 0; i < peakPairs; i++)
            {
                float z = i*18-23;
                float y = Height(z);
                art.Peak(offset+new Vector3(-64-(i%3)*14,y-8,z),26+i%5*4,30+i%4*11,i*.75f,art.Ice);
                art.Peak(offset+new Vector3(65+(i%3)*13,y-11,z+6),28+i%4*7,37+i%5*11,i*.59f,art.Shade);
            }
            for (int i = 0; i < Hazards.Length; ++i)
            {
                Vector3 hazard = Hazards[i];
                Vector3 p = offset+OnTrack(hazard.z,hazard.x,-.12f);
                float r = hazard.y;
                art.Rock("Камень на трассе",p,new Vector3(r,r*.86f,r*.87f),art.Slate,i*79,solid:scout);
                art.Rock("Снег на камне",p+Vector3.up*r*.34f,new Vector3(r*.67f,r*.55f,r*.64f),art.Snow,i*79);
            }
            var random = new System.Random(375);
            for (int i = 0; i < 160; i++)
            {
                float z = random.Next(6,(int)FinishDistance+10);
                bool gorge = z >= 322 && z < 399;
                float side = (i%2==0 ? -1 : 1)*(11f+(float)random.NextDouble()*(gorge ? 4 : 9));
                if (z > FinishDistance-18 && side > 0) continue;
                Vector3 p = offset+OnTrack(z,side,Mathf.Max(0,Mathf.Abs(side)-9)*.26f);
                if (gorge) art.Rock("Скалы ущелья",p,new Vector3(2.8f,4.1f,3.4f),art.Slate,i*87,solid:scout);
                else if (i % 3 == 0 || z > 133) art.Tree(p,.8f+(float)random.NextDouble()*1.5f);
                else art.Rock("Камни у склона",p,new Vector3(1.3f,.9f,1.5f),art.Slate,i*87,solid:scout);
            }
            for (int z = 4; z < FinishDistance; z += 13)
            {
                art.Flag(offset+OnTrack(z,-8.45f),22);
                art.Flag(offset+OnTrack(z,8.45f),-20);
            }
            foreach(float side in new[] { -3.7f,3.7f })
                art.Flag(offset+OnTrack(112,side),0,true);
            foreach (float side in new[] { -2.1f,2.1f })
                art.Flag(offset+OnTrack(330,side),0,true);
            art.Station(offset+OnTrack(FinishDistance+7,0,.05f));
            art.HolidayTree(offset+OnTrack(FinishDistance+5,5.85f),4.6f);
            art.Flag(offset+OnTrack(FinishDistance,-3.3f),5,true);
            art.Flag(offset+OnTrack(FinishDistance,3.3f),-5,true);
            return ground.GetComponent<Collider>();
        }

        void MakeRider(SetDesign art)
        {
            var rider = new GameObject("Пилот").transform;
            rider.SetParent(model,false);
            var jacket = art.Box("Куртка",new Vector3(0,.70f,-.49f),new Vector3(.53f,.61f,.39f),art.Orange,rider);
            var hood = art.Box("Капюшон",new Vector3(0,.99f,-.75f),new Vector3(.38f,.39f,.4f),art.Orange,rider);
            var pack = art.Box("Рюкзак",new Vector3(0,.49f,-.74f),new Vector3(.39f,.42f,.19f),art.Deep,rider);
            jacket.transform.localRotation = pack.transform.localRotation = Quaternion.Euler(-43,0,0);
            riderTorso = new[] { jacket.GetComponent<Renderer>(),hood.GetComponent<Renderer>(),pack.GetComponent<Renderer>() };
            foreach (int sign in new[] {-1,1})
            {
                Vector3 hip = new Vector3(sign*.17f,.55f,-.31f);
                Vector3 knee = new Vector3(sign*.23f,.62f,.35f);
                Vector3 ankle = new Vector3(sign*.23f,.49f,.81f);
                art.Stretch("Бедро",hip,knee,.19f,art.Black,rider);
                art.Stretch("Голень",knee,ankle,.18f,art.Deep,rider);
                art.Box("Ботинок",new Vector3(sign*.23f,.53f,.93f),new Vector3(.20f,.18f,.34f),art.Black,rider)
                    .transform.localRotation = Quaternion.Euler(-14,sign*6,0);
                art.Stretch("Рукав",new Vector3(sign*.26f,.62f,-.44f),new Vector3(sign*.33f,.51f,.03f),.12f,art.Orange,rider);
                art.Stretch("Перчатка",new Vector3(sign*.33f,.51f,.01f),new Vector3(sign*.34f,.49f,.22f),.10f,art.Deep,rider);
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

        public void ToggleCamera()
        {
            FirstPerson = !FirstPerson;
            foreach (var piece in riderTorso)
                piece.shadowCastingMode = FirstPerson ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly
                    : UnityEngine.Rendering.ShadowCastingMode.On;
            MoveCamera(true);
        }

        void LateUpdate() => MoveCamera(false);

        void MoveCamera(bool snap)
        {
            Vector3 point = FirstPerson
                ? body.transform.TransformPoint(0,1.21f,-.63f)
                : OnTrack(Distance-5,lane*.78f,2.68f+Speed*.042f);
            point.x += Mathf.Sin(Time.time*42)*Impact*(FirstPerson ? .05f : .18f);
            Vector3 target = FirstPerson
                ? OnTrack(Distance+12,lane+sideSpeed*.12f,.72f)
                : OnTrack(Distance+8,lane*.62f,1.06f);
            float dt = Time.unscaledDeltaTime;
            Transform cameraRig = view.transform;
            cameraRig.position = snap || FirstPerson ? point : Vector3.Lerp(cameraRig.position,point,1-Mathf.Exp(-10*dt));
            Quaternion facing = Quaternion.LookRotation(target-cameraRig.position);
            cameraRig.rotation = snap ? facing : Quaternion.Slerp(cameraRig.rotation,facing,1-Mathf.Exp(-9*dt));
            float fov = FirstPerson ? 69+Speed*.55f : 62+Speed*.59f;
            view.fieldOfView = snap ? fov : Mathf.Lerp(view.fieldOfView,fov,1-Mathf.Exp(-4*dt));
        }
    }
}

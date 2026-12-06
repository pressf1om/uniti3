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
        public bool Field => Expedition.Mode == ExpeditionMode.Solo;
        public bool AvalancheActive => Field && avalancheStarted;
        public bool CaughtByAvalanche { get; private set; }
        public float AvalancheGap => Mathf.Max(0,Distance-avalancheFront);
        public bool Boosting { get; private set; }
        public float BoostLeft { get; private set; }
        public bool LookingBack { get; private set; }
        float boostHop;
        float windBurst;
        public float Whiteout => windBurst;
        public int LitMarks { get; private set; }
        public string RouteHint => Field ? (Distance < 75 ? "Мираетов: «Оно всё ещё за нами»"
            : Distance < 153 ? "Некоторые знаки оживают, когда вы проезжаете мимо"
            : "Ищите свет метеостанции внизу") : Distance < 91 ? "Держитесь между флажками"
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
        AudioSource rumble;
        Transform powder;
        ParticleSystem powderTrail;
        NeedleCreature pursuer;
        MountainMark[] marks;
        Light ridingLamp;
        float avalancheFront;
        bool avalancheStarted;
        readonly HashSet<int> marked = new();

        public void Build(Camera camera, SetDesign art)
        {
            view = camera;
            art.Light(camera,true,Field);
            if (Field) art.Stars();
            MakeTerrain(art);
            var snow = new GameObject("Траектория саней");
            snow.transform.position = OnTrack(0,0,.09f);
            body = snow.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            model = ExpeditionVisuals.Sled(art,Vector3.zero,snow.transform,Field).transform;
            if (Field) MakeHorror(art);
            else MakeRider(art);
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
            marks = new MountainMark[Hazards.Length];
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
            art.GroundMesh("Горный спуск",vertices,new[] { main,shoulders },new[] { Field ? art.SnowGround : art.Snow,art.Shade },true);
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
                if (Field)
                {
                    marks[i] = new GameObject("Знак на камне ущелья").AddComponent<MountainMark>();
                    marks[i].Draw(p+new Vector3(0,r*.44f,-r*.84f),r*.69f,i%2 == 0 ? -12 : 14);
                }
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
            if (!Field)
            {
                for (int z = 4; z < FinishDistance; z += 13)
                {
                    art.Flag(OnTrack(z,-8.45f),22);
                    art.Flag(OnTrack(z,8.45f),-20);
                }
                foreach(float side in new[] { -3.7f,3.7f })
                    art.Flag(OnTrack(112,side),0,true);
            }
            art.Station(OnTrack(FinishDistance+7,0,.05f));
            if (Field)
            {
                SetDesign.Lamp("Прожектор станции",OnTrack(FinishDistance+2,0,4.8f),"FFC382",8.2f,31);
                SetDesign.Lamp("Аварийный огонь",OnTrack(FinishDistance+2,-4,2.6f),"FFC278",6.5f,19);
                SetDesign.Lamp("Второй огонь",OnTrack(FinishDistance+2,4,2.6f),"FFC278",6.5f,19);
            }
            else
            {
                art.Flag(OnTrack(FinishDistance,-3.3f),5,true);
                art.Flag(OnTrack(FinishDistance,3.3f),-5,true);
            }
        }

        void MakeHorror(SetDesign art)
        {
            ridingLamp = SetDesign.Lamp("Фонарь на спуске",new Vector3(.22f,-.18f,.04f),"D9E9FF",1.45f,26,view.transform);
            ridingLamp.type = LightType.Spot;
            ridingLamp.spotAngle = 71;
            ridingLamp.innerSpotAngle = 42;
            ridingLamp.shadows = LightShadows.None;
            var eyes = SetDesign.Lamp("Лёд под полозьями",new Vector3(0,-.15f,0),"A5BEF5",.7f,4.6f,view.transform);
            eyes.shadows = LightShadows.None;
            powder = new GameObject("Фронт лавины").transform;
            powderTrail = ExpeditionVisuals.Snow(art,powder,true);
            powderTrail.transform.localPosition = Vector3.up*1.4f;
            powderTrail.transform.localRotation = Quaternion.Euler(-9,0,0);
            var particles = powderTrail.main;
            particles.startColor = new Color(.67f,.75f,.85f,.61f);
            particles.startSpeed = new ParticleSystem.MinMaxCurve(1.8f,8.4f);
            particles.startSize = new ParticleSystem.MinMaxCurve(1.9f,5.4f);
            particles.startLifetime = new ParticleSystem.MinMaxCurve(.5f,1.7f);
            var shape = powderTrail.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(16,3,3);
            rumble = ExpeditionVisuals.Wind(powder.gameObject);
            rumble.spatialBlend = .45f;
            rumble.pitch = .49f;
            rumble.volume = 0;
            pursuer = NeedleCreature.Create(art,null,OnTrack(-4,-3),3.7f);
            pursuer.Pace = 4;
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
            Speed = Field ? Mathf.Max(5.2f,Expedition.LaunchSpeed) : 4.6f;
            Integrity = 3;
            CaughtByAvalanche = avalancheStarted = false;
            avalancheFront = -39;
            LitMarks = 0;
            Boosting = LookingBack = false;
            boostHop = windBurst = 0;
            BoostLeft = Expedition.BoosterAttached ? 4.75f : 0;
            marked.Clear();
            foreach (var mark in marks) if (mark != null) mark.SetLit(false);
            Finished = Crashed = false;
            touched.Clear();
            body.position = OnTrack(0,0,.12f);
            body.rotation = Quaternion.identity;
            model.localRotation = Quaternion.identity;
            MoveCamera(true);
        }

        public void Drive(bool allowed, float axis, bool brake, bool tuck,bool boost = false,bool lookBack = false)
        {
            Driving = allowed && !Finished && !Crashed;
            steering = axis;
            braking = brake;
            tucking = tuck;
            LookingBack = Field && lookBack;
            Boosting = Field && Driving && boost && BoostLeft > 0;
            windBurst = Mathf.MoveTowards(windBurst,AvalancheActive && Driving ? .38f+(1+Mathf.Sin(Time.time*1.8f))*.21f : 0,Time.unscaledDeltaTime*.8f);
            wind.pitch = .89f+Speed*.023f;
            wind.volume = Expedition.Volume*(.28f+Speed*.024f);
            var emission = trail.emission;
            emission.rateOverTime = Driving ? Speed*(brake ? 6 : 3.1f) : 0;
            if (Field)
            {
                var cloud = powderTrail.emission;
                cloud.rateOverTime = avalancheStarted && Driving ? 78 : 0;
                rumble.volume = avalancheStarted ? Expedition.Volume * Mathf.Lerp(.39f,.08f,AvalancheGap/65) : 0;
                if (ridingLamp != null) ridingLamp.intensity = 1.41f+Impact*.25f;
            }
            MoveCamera(false);
        }

        void FixedUpdate()
        {
            if (!Driving) return;
            float dt = Time.fixedDeltaTime;
            Elapsed += dt;
            Impact = Mathf.MoveTowards(Impact,0,dt*1.9f);
            noHit -= dt;
            if (Boosting) BoostLeft = Mathf.Max(0,BoostLeft-dt);
            float target = Boosting ? 38 : braking ? 4.4f : tucking ? 21.6f : 15.1f;
            Speed = Mathf.MoveTowards(Speed,target,dt*(Boosting ? 28 : braking ? 17 : 3.2f));
            float oldDistance = Distance;
            Distance = Mathf.Min(FinishDistance,Distance+Speed*dt);
            sideSpeed = Mathf.MoveTowards(sideSpeed,steering*(braking ? 8.4f : 7.35f),dt*(braking ? 16 : 13));
            lane = Mathf.Clamp(lane+sideSpeed*dt,-Lane,Lane);
            if (Mathf.Abs(lane) >= Lane && !Boosting) Speed = Mathf.Min(Speed,10.5f);
            CheckObstacles(oldDistance);
            if (Field)
            {
                Chase(dt);
                boostHop = Mathf.MoveTowards(boostHop,0,dt*2.2f);
                if (Boosting && (oldDistance<89 && Distance>=89 || oldDistance<163 && Distance>=163)) boostHop=1.16f;
            }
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

        void Chase(float dt)
        {
            for (int i=0;i<Hazards.Length;i++)
            {
                if (Distance+7.2f < Hazards[i].z || !marked.Add(i)) continue;
                marks[i].SetLit(true);
                LitMarks++;
            }
            if (Distance >= 66 && !avalancheStarted)
            {
                avalancheStarted = true;
                avalancheFront = Distance-39;
                powder.position = OnTrack(avalancheFront,0,.6f);
            }
            float stalkDistance = Mathf.Max(0,Distance-(Boosting ? 16 : 7)-Elapsed*.26f);
            pursuer.transform.position = OnTrack(stalkDistance,-2.7f);
            pursuer.transform.rotation = Quaternion.LookRotation(OnTrack(stalkDistance+2,-2.7f)-pursuer.transform.position);
            if (!avalancheStarted) return;
            avalancheFront += dt * Mathf.Lerp(11.2f,13.6f,Distance/FinishDistance);
            powder.position = OnTrack(avalancheFront,0,.62f);
            if (AvalancheGap >= 2.1f || Distance >= FinishDistance) return;
            CaughtByAvalanche = true;
            Crashed = true;
            Speed = 0;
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
            Vector3 point = Field ? OnTrack(Distance-.37f,lane,1.06f+boostHop)
                : OnTrack(Distance-5,lane*.78f,2.68f+Speed*.042f);
            point.x += Mathf.Sin(Time.time*42)*Impact*.18f;
            if (snap) view.transform.position = point;
            else view.transform.position = Vector3.Lerp(view.transform.position,point,1-Mathf.Exp(-10*Time.unscaledDeltaTime));
            Vector3 target = OnTrack(Distance+(LookingBack ? -13f : Field ? 15.5f : 8),lane*.62f,Field ? .43f : 1.06f);
            Quaternion facing = Quaternion.LookRotation(target-view.transform.position);
            view.transform.rotation = snap ? facing : Quaternion.Slerp(view.transform.rotation,facing,1-Mathf.Exp(-9*Time.unscaledDeltaTime));
            view.fieldOfView = Mathf.Lerp(view.fieldOfView,62+Speed*(Boosting ? .89f : .59f),Time.unscaledDeltaTime*4);
        }
    }
}

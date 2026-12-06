using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastDescent
{
    public sealed class EmergencyFlight : MonoBehaviour
    {
        public float Distance { get; private set; }
        public float Height => Mathf.Max(0, altitude-7);
        public float Control => Mathf.Clamp01(1-Distance/310f);
        public bool AtLanding => Distance >= 235 && !Landed;
        public bool InCorridor => Mathf.Abs(lateral) < 9;
        public bool Landed { get; private set; }
        public bool HardLanding { get; private set; }
        public string Transmission => Distance < 30 ? "Пилот: «Что мы везём?»  Мираетов: «Опечатанный ящик. В описи только знак»."
            : Distance < 67 ? "Мираетов: Видимость падает. Держись светлого просвета."
            : Distance < 128 ? "Мираетов: Потеряли тягу! Держи машину между скалами."
            : Distance < 205 ? "Мираетов: За хребтом есть метеостанция. Четыре километра, если по старой дороге."
            : "Мираетов: В радиобудке передай «Борт семнадцать. Нужна эвакуация».";

        Camera view;
        Transform aircraft;
        Transform propeller;
        Quaternion propellerRest;
        Transform[] looseParts;
        AudioSource engine;
        Transform horizon;
        float altitude = 56;
        float lateral;
        float roll;
        float impactTime;
        float nextRockContact;
        int detached;

        public void Build(Camera camera, SetDesign art)
        {
            view = camera;
            art.Light(camera,true);
            art.Box("Нижнее плато",new Vector3(0,-1.43f,164),new Vector3(80,2,422),art.SnowGround,null,true);
            art.Box("Снежная площадка",new Vector3(0,.06f,270),new Vector3(19,.12f,105),art.Shade);
            aircraft = ImportedModels.Place("Ан-2 в полёте","Aircraft/an2",new Vector3(0,altitude,0),
                Quaternion.identity,new Vector3(13,0,0),null,ImportedModels.Textured("Aircraft/An2_aeroflot",.22f)).transform;
            foreach (var child in aircraft.GetComponentsInChildren<Transform>())
            {
                if (child.name != "Prop") continue;
                propeller = child;
                propellerRest = child.localRotation;
                break;
            }
            var candidates = new System.Collections.Generic.List<Transform>();
            foreach (var child in aircraft.GetComponentsInChildren<Transform>())
            {
                if (child.name.StartsWith("Aileron") || child.name.StartsWith("Flap") || child.name == "Elevator")
                    candidates.Add(child);
            }
            looseParts = candidates.ToArray();
            MountainBackdrop.Build(art,true);
            RenderSettings.skybox=new Material(Resources.Load<Shader>("Shaders/AlpineSky"));
            view.clearFlags=CameraClearFlags.Skybox;
            for (int i=0; i<7; i++)
            {
                float z = 226+i*10;
                art.Flag(new Vector3(-10,0,z),24,true);
                art.Flag(new Vector3(10,0,z),-24,true);
                SetDesign.Lamp("Огонь площадки",new Vector3(i%2==0 ? -9f : 9f,1,z),"FFC084",3.0f,9f);
            }
            SetDesign.Lamp("Огонь кабины",new Vector3(0,2.9f,2),"E4F4FF",2.3f,10,aircraft);
            SetDesign.Lamp("Аварийный маяк",new Vector3(0,3.8f,-2),"FF6A35",2.7f,13,aircraft);
            engine = ExpeditionVisuals.Wind(gameObject);
            ExpeditionVisuals.Snow(art,view.transform,false);
            DrawCabin(art);
            MoveView(true);
        }

        void DrawCabin(SetDesign art)
        {
            var shell = new GameObject("Пилотская кабина").transform;
            shell.SetParent(view.transform,false);
            art.Box("Панель приборов",new Vector3(0,-.53f,1.08f),new Vector3(2.5f,.34f,.33f),art.Black,shell);
            art.Box("Обшивка кабины",new Vector3(0,-.58f,.53f),new Vector3(3.1f,.22f,1.48f),art.Deep,shell);
            for (int i=-1;i<=1;i+=2)
            {
                art.Stretch("Стойка лобового стекла",new Vector3(i*.81f,-.48f,1.28f),new Vector3(i*.61f,.58f,1.08f),.065f,art.Deep,shell);
                art.Stretch("Боковая рама",new Vector3(i*1.16f,-.48f,1.28f),new Vector3(i*1.21f,.62f,.55f),.12f,art.Deep,shell);
            }
            art.Box("Верхняя рама",new Vector3(0,.58f,1.08f),new Vector3(2.24f,.081f,.12f),art.Deep,shell);
            for (int i=-3;i<=3;i++)
            {
                art.Box("Прибор",new Vector3(i*.18f,-.48f,.896f),new Vector3(.142f,.115f,.019f),art.Glass,shell);
                art.Box("Шкала",new Vector3(i*.18f,-.46f,.882f),new Vector3(.095f,.009f,.007f),art.White,shell);
            }
            horizon = art.Box("Указатель крена",new Vector3(0,-.49f,.874f),new Vector3(.14f,.012f,.008f),art.Orange,shell).transform;
            SetDesign.Lamp("Подсветка приборов",new Vector3(.04f,-.20f,.28f),"FED8A2",1.7f,1.8f,shell);
        }

        public void Fly(Vector2 input, bool flare)
        {
            float dt = Time.deltaTime;
            if (Landed)
            {
                impactTime += dt;
                MoveView(false);
                if (impactTime >= 2.2f)
                {
                    Expedition.HardLanding = HardLanding;
                    SceneManager.LoadScene("Crash");
                }
                return;
            }
            float speed = Mathf.Lerp(26,18,Mathf.Clamp01(Distance/270));
            float targetRoll = -input.x*27 + Mathf.Sin(Time.time*5.1f)*(1-Control)*5;
            roll = Mathf.Lerp(roll,targetRoll,1-Mathf.Exp(-4.5f*dt));
            lateral += (input.x*15 + Mathf.Sin(Time.time*1.4f)*(1-Control)) * dt;
            float wall = Distance < 175 ? 20 : 24;
            if (Mathf.Abs(lateral) > wall)
            {
                lateral = Mathf.Clamp(lateral,-wall,wall);
                if (Time.time > nextRockContact)
                {
                    altitude -= 3.1f;
                    nextRockContact = Time.time+1.1f;
                    Detach();
                }
            }
            Distance += speed*dt;
            float targetAltitude = Mathf.Lerp(56,3.5f,Mathf.Clamp01(Distance/280f));
            targetAltitude += input.y*(AtLanding ? 3.2f : 7f);
            altitude = Mathf.MoveTowards(altitude,targetAltitude,dt*(AtLanding ? 6.4f : 7f));
            aircraft.SetPositionAndRotation(new Vector3(lateral,altitude,Distance),Quaternion.Euler(-7-input.y*7,input.x*14,roll));
            if (propeller != null) propeller.localRotation = propellerRest*Quaternion.Euler(0,0,Time.time*(450+Control*650));
            int scriptedLosses = Distance > 195 ? 3 : Distance > 139 ? 2 : Distance > 81 ? 1 : 0;
            if (scriptedLosses > detached) Detach();
            engine.pitch = .68f+Control*.52f+Mathf.Sin(Time.time*24)*(1-Control)*.045f;
            engine.volume = Expedition.Volume*.84f;
            MoveView(false);
            if (AtLanding && flare && InCorridor)
                Land(false);
            else if (Distance > 280)
                Land(true);
        }

        void Detach()
        {
            if (detached >= looseParts.Length) return;
            Transform piece = looseParts[detached++];
            piece.SetParent(null,true);
            var rigid = piece.gameObject.AddComponent<Rigidbody>();
            rigid.linearVelocity = new Vector3(roll*.11f,-2,9);
            rigid.angularVelocity = new Vector3(1.4f,3.2f,2.5f);
            Destroy(piece.gameObject,4);
        }

        void Land(bool hard)
        {
            HardLanding = hard;
            Landed = true;
            ExpeditionVisuals.Chime(engine);
            Detach();
        }

        void MoveView(bool snap)
        {
            float shake = Landed ? Mathf.Max(0,1-impactTime)*.42f : (1-Control)*.12f;
            Vector3 target = aircraft.TransformPoint(new Vector3(0,3.5f,6.55f));
            target.x += Mathf.Sin(Time.time*47)*shake;
            Quaternion orientation = Quaternion.Euler(Mathf.Lerp(1,11,Distance/270f),roll*-.16f,roll*.79f);
            if (snap) view.transform.SetPositionAndRotation(target,orientation);
            else
            {
                float blend = 1-Mathf.Exp(-8*Time.deltaTime);
                view.transform.position = Vector3.Lerp(view.transform.position,target,blend);
                view.transform.rotation = Quaternion.Slerp(view.transform.rotation,orientation,blend);
            }
            horizon.localRotation = Quaternion.Euler(0,0,-roll);
        }
    }
}

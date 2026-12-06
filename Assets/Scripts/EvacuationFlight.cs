using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LastDescent
{
    public sealed class EvacuationFlight : MonoBehaviour
    {
        public float Distance { get; private set; }
        public float Integrity { get; private set; } = 1;
        public float Altitude { get; private set; } = 4;
        public bool Escort => Distance >= 207;
        public bool RadioAcknowledged { get; private set; }
        public bool Failed { get; private set; }
        public int Rounds => weapon.Rounds;
        public float Flash => weapon.Flash;
        public string Message => RadioAcknowledged ? "U.S. Air Force: «We copy. Hold your course. We’re taking you home.»"
            : Escort ? "U.S. Air Force: «Unidentified helicopter, identify yourself. We can escort you.»"
            : Distance < 62 ? "Мираетов: «Малые лезут на борта! Поднимай машину!»"
            : "Мираетов: «На другой стороне перевала должен быть патруль».";
        static readonly Vector3[] Cling = {new(-1.25f,-.08f,4.5f),new(1.35f,-.12f,4.7f),new(.65f,-.45f,5.37f)};
        readonly NeedleCreature[] attackers = new NeedleCreature[3];
        readonly Transform[] jets = new Transform[2];
        Camera view;
        Transform craft;
        Transform rotor;
        CampaignFire weapon;
        AudioSource engine;
        float lateral;
        float bank;
        float yaw;
        float pitch;
        float contactAt;
        float radioAt;
        int[] stamina = {2,2,2};
        int wave;

        public void Build(Camera camera,SetDesign art)
        {
            view=camera;
            art.Light(camera,true,true);
            art.Stars();
            art.Box("Долина",new Vector3(0,-.7f,145),new Vector3(179,1,391),art.SnowGround);
            MountainBackdrop.Build(art,false);
            view.cullingMask &= ~(1<<27);
            craft=new GameObject("Вертолёт эвакуации").transform;
            var outside = ImportedModels.Place("Вертолёт","RescueAircraft/helicopter",Vector3.zero,
                Quaternion.Euler(0,180,0),new Vector3(9.6f,0,0),craft);
            foreach (var part in outside.GetComponentsInChildren<Transform>()) part.gameObject.layer=27;
            rotor=art.Box("Размытый винт",new Vector3(0,2.77f,-.1f),new Vector3(10,.034f,.18f),art.Deep,craft).transform;
            rotor.gameObject.layer=27;
            for(int i=0;i<attackers.Length;i++)
            {
                attackers[i]=NeedleCreature.Create(art,craft,Cling[i],1.36f);
                attackers[i].transform.rotation=Quaternion.Euler(12,i%2==0?82:-68,0);
                attackers[i].Pace=3.2f;
                attackers[i].gameObject.SetActive(false);
            }
            for(int i=0;i<jets.Length;i++)
            {
                jets[i]=ImportedModels.Place("Истребитель сопровождения","RescueAircraft/fighter",Vector3.zero,
                    Quaternion.Euler(0,0,0),new Vector3(12.8f,0,0),null,
                    ImportedModels.Textured("RescueAircraft/fighter-0-base",.19f)).transform;
                SetDesign.Lamp("Ходовой огонь",new Vector3(0,1,0),i==0?"A6EBFF":"FF7765",3.3f,11,jets[i]);
                jets[i].gameObject.SetActive(false);
            }
            var dashboard=new GameObject("Интерьер кабины").transform;
            dashboard.SetParent(view.transform,false);
            art.Box("Приборная панель",new Vector3(0,-.61f,1.10f),new Vector3(2.74f,.43f,.6f),art.Deep,dashboard);
            art.Stretch("Створка стекла",new Vector3(-.98f,-.48f,1.15f),new Vector3(-.80f,.62f,.78f),.072f,art.Black,dashboard);
            art.Stretch("Створка стекла",new Vector3(.98f,-.48f,1.15f),new Vector3(.80f,.62f,.78f),.072f,art.Black,dashboard);
            for(int i=0;i<6;i++)
                art.Box("Светящийся индикатор",new Vector3(-.51f+i*.184f,-.48f,.81f),new Vector3(.105f,.06f,.012f),art.Glass,dashboard);
            SetDesign.Lamp("Приборы",new Vector3(.1f,-.22f,.28f),"BAF4CC",2.1f,1.5f,dashboard);
            var beam=SetDesign.Lamp("Поисковый прожектор",new Vector3(0,.42f,3.1f),"DAEBFF",6.8f,26,craft);
            beam.type=LightType.Spot;
            beam.spotAngle=70;
            beam.transform.localRotation=Quaternion.Euler(19,0,0);
            weapon=gameObject.AddComponent<CampaignFire>();
            weapon.Build(art,view.transform);
            engine=ExpeditionVisuals.Wind(craft.gameObject);
            ExpeditionVisuals.Snow(art,camera.transform,false);
            Pose(true);
        }

        public void Step(bool enabled)
        {
            if(!enabled)return;
            var key=Keyboard.current;
            Vector2 motion=Controls.Move;
            Vector2 sight=Mouse.current?.delta.ReadValue()??Vector2.zero;
            Fly(motion,sight,key?.spaceKey.isPressed==true,key?.leftCtrlKey.isPressed==true,
                Mouse.current?.leftButton.isPressed==true,key?.rKey.wasPressedThisFrame==true,key?.eKey.wasPressedThisFrame==true);
        }

        public void Fly(Vector2 motion,Vector2 sight,bool climb,bool lower,bool fire,bool reload,bool talk)
        {
            if (Failed)return;
            float dt=Time.deltaTime;
            float speed=16.7f+motion.y*6.3f;
            Distance += speed*dt;
            float setHeight=(climb?24:lower?3:Distance<31?12:15);
            Altitude=Mathf.MoveTowards(Altitude,setHeight,dt*5.5f);
            lateral=Mathf.Clamp(lateral+motion.x*dt*9,-15,15);
            bank=Mathf.Lerp(bank,-motion.x*20,dt*4);
            yaw=Mathf.Clamp(yaw+sight.x*.14f,-43,43);
            pitch=Mathf.Clamp(pitch-sight.y*.13f,-24,22);
            weapon.Step(reload);
            if (fire && weapon.Fire()) Hit();
            int nextWave=Distance>148?3:Distance>86?2:Distance>25?1:0;
            if (wave<nextWave && !Escort)
            {
                wave=nextWave;
                int i=wave-1;
                stamina[i]=2;
                attackers[i].gameObject.SetActive(true);
            }
            if (!Escort && Time.time>=contactAt)
            {
                contactAt=Time.time+1.25f;
                foreach(var crawler in attackers)
                    if(crawler.gameObject.activeSelf) Integrity=Mathf.Max(0,Integrity-.038f);
                if (Integrity<=0) {Failed=true; return;}
            }
            if(Escort)
            {
                foreach(var crawler in attackers) crawler.gameObject.SetActive(false);
                for(int i=0;i<2;i++)
                {
                    jets[i].gameObject.SetActive(true);
                    float side=i==0?-1:1;
                    float spacing=Mathf.Lerp(29,10,Mathf.Clamp01((Distance-207)/57));
                    jets[i].position=craft.position+new Vector3(side*spacing,3.9f,14+i*2.8f);
                }
                if(talk && !RadioAcknowledged)
                {
                    RadioAcknowledged=true;
                    radioAt=Time.time+4.9f;
                }
                if(RadioAcknowledged && Time.time>=radioAt) SceneManager.LoadScene("Epilogue");
            }
            engine.pitch=.69f+speed*.028f;
            engine.volume=Expedition.Volume*.65f;
            Pose(false);
        }

        void Hit()
        {
            int nearest=-1;
            float best=.86f;
            for(int i=0;i<attackers.Length;i++)
            {
                if(!attackers[i].gameObject.activeSelf)continue;
                Vector3 direction=(attackers[i].transform.position+Vector3.up*.45f-view.transform.position).normalized;
                float value=Vector3.Dot(direction,view.transform.forward);
                if(value<=best)continue;
                best=value;
                nearest=i;
            }
            if(nearest>=0 && --stamina[nearest]<=0)attackers[nearest].gameObject.SetActive(false);
        }

        void Pose(bool instant)
        {
            craft.SetPositionAndRotation(new Vector3(lateral+Mathf.Sin(Distance*.034f)*2.8f,Altitude,Mathf.Min(335,Distance)),
                Quaternion.Euler(2,0,bank));
            rotor.Rotate(0,1100*Time.deltaTime,0,Space.Self);
            Vector3 seat=craft.TransformPoint(new Vector3(0,1.86f,2.74f));
            Quaternion facing=Quaternion.Euler(pitch+2,yaw,bank*.62f);
            if(instant)view.transform.SetPositionAndRotation(seat,facing);
            else
            {
                view.transform.position=Vector3.Lerp(view.transform.position,seat,1-Mathf.Exp(-10*Time.deltaTime));
                view.transform.rotation=Quaternion.Slerp(view.transform.rotation,facing,1-Mathf.Exp(-12*Time.deltaTime));
            }
        }
    }
}

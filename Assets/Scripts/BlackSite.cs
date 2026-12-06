using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LastDescent
{
    public sealed class BlackSite : MonoBehaviour
    {
        public static readonly Vector3 Entry = new(0,.08f,-2);
        public static readonly Vector3 Supply = new(-3.1f,0,5);
        public static readonly Vector3 Archive = new(4.1f,0,19.8f);
        public static readonly Vector3 Power = new(-4,0,27.8f);
        public static readonly Vector3 Helicopter = new(0,0,47);
        public bool Armed { get; private set; }
        public bool FoundEvidence { get; private set; }
        public bool ReadEvidence { get; private set; }
        public bool Repaired { get; private set; }
        public float Health { get; private set; } = 1;
        public float DamageFlash { get; private set; }
        public string Subtitle { get; private set; } = "";
        public string Prompt { get; private set; } = "";
        public string Goal => !Armed ? "НАЙДИТЕ СНАРЯЖЕНИЕ В ОХРАНЕ" : !FoundEvidence ? "НАЙДИТЕ АРХИВ ЛАБОРАТОРИИ"
            : !ReadEvidence ? "ПРОЧИТАЙТЕ ЖУРНАЛ" : !Repaired ? "ПОДАЙТЕ ПИТАНИЕ НА ВЕРТОЛЁТ" : "ДОБЕРИТЕСЬ ДО ВЕРТОЛЁТА";
        public Vector3 Objective => !Armed ? Supply : !ReadEvidence ? Archive : !Repaired ? Power : Helicopter;
        public int Rounds => weapon.Rounds;
        public float Flash => weapon.Flash;
        public Walker Player { get; private set; }
        public Camera View { get; private set; }

        readonly LabSubject[] subjects = new LabSubject[6];
        static readonly Vector3[] Dens =
        {
            new(-4,0,14),new(5,0,17),new(-5,0,23.5f),new(4.8f,0,29),
            new(-4.5f,0,40),new(4.2f,0,43)
        };
        CampaignFire weapon;
        GameObject rifle;
        GameObject folder;
        Light status;
        float subtitleEnd;
        float protectedUntil;
        bool alarm;

        public void Build(Camera camera,SetDesign art)
        {
            View=camera;
            art.Light(camera,night:true);
            RenderSettings.fogStartDistance=5;
            RenderSettings.fogEndDistance=28;
            var concrete = new Material(ImportedModels.Textured("Mountain/aerial_rocks_02_diff_1k",.12f))
            { color = SetDesign.Hex("76888B"), mainTextureScale = new Vector2(6,13) };
            art.Box("Пол комплекса",new Vector3(0,-.45f,21),new Vector3(17,.9f,55),concrete,null,true);
            art.Box("Перекрытие",new Vector3(0,3.65f,13),new Vector3(15,.35f,37),art.Deep,null,true);
            art.Box("Улица у ангара",new Vector3(0,-.51f,38),new Vector3(36,1,53),art.SnowGround,null,true);
            for (int i=-1;i<=1;i+=2)
                art.Box("Наружная стена",new Vector3(i*7.5f,1.78f,13),new Vector3(.38f,3.6f,37),art.Deep,null,true);
            Wall(art,8.6f,-1.73f);
            Wall(art,15,2.1f);
            Wall(art,24.2f,-.8f);
            Wall(art,31.1f,.4f);
            for(int i=0;i<14;i++)
            {
                float z=2+i*2.4f;
                int side=i%2==0 ? -1 : 1;
                art.Box("Кабельный лоток",new Vector3(side*5.2f,2.65f,z),new Vector3(.22f,.18f,2.9f),art.Metal);
                if (i%2==0)
                {
                    art.Box("Плафон",new Vector3(side*2.1f,3.2f,z),new Vector3(1.38f,.12f,.24f),art.Glass);
                    SetDesign.Lamp("Лампа комплекса",new Vector3(side*2.1f,3.02f,z),
                        i<4 ? "DDE8FB" : i%3==0 ? "EA9744" : "7CEE91",2.24f,7.4f);
                }
            }
            for(int i=0;i<6;i++)
                art.Crate(new Vector3(i%2==0 ? -5.1f : 5.3f,0,4+i*3.4f),i*29,i%2==0);
            for(int i=0;i<3;i++)
            {
                var p=new Vector3(-4.85f+i*.64f,0,20.1f);
                art.Stretch("Выбитая решётка",p+Vector3.up*.12f,p+new Vector3(2.1f,.12f,1.36f),.067f,art.Metal);
            }
            Text("СЕВЕР / СЛУЖЕБНЫЙ ВХОД",new Vector3(0,2.65f,.1f),.012f);
            Text("СЕКТОР 04 / ДОСТУП ЗАКРЫТ",new Vector3(0,2.68f,14.77f),.015f);
            Text("АРХИВ / N-01",new Vector3(4.1f,2.12f,20.6f),.019f);
            Text("АНГАР  →",new Vector3(.7f,2.7f,30.8f),.026f);
            art.Box("Стол охраны",Supply+Vector3.up*.42f,new Vector3(1.8f,.83f,1.08f),art.Brown,null,true);
            rifle=ImportedModels.Place("Автомат охраны","Equipment/rifle",Supply+Vector3.up*.87f,
                Quaternion.Euler(0,32,0),new Vector3(.85f,0,0),null,art.Slate);
            art.Box("Архивный стол",Archive+Vector3.up*.44f,new Vector3(1.55f,.86f,.78f),art.Brown,null,true);
            folder=art.Box("Архивное дело N-01",Archive+Vector3.up*.89f,new Vector3(.38f,.075f,.26f),art.Orange);
            art.Box("Распределительный узел",Power+Vector3.up*.61f,new Vector3(1.02f,1.2f,.70f),art.Deep,null,true);
            status=SetDesign.Lamp("Питание ангара",Power+Vector3.up*1.35f,"F97557",5.0f,10.3f);
            ImportedModels.Place("Вертолёт на площадке","RescueAircraft/helicopter",Helicopter,
                Quaternion.Euler(0,79,0),new Vector3(11,0,0));
            for(int i=0;i<3;i++)
            {
                float z=36.8f+i*2.85f;
                art.Box("Световая метка подхода",new Vector3(-2.75f,.12f,z),new Vector3(.24f,.24f,.26f),art.Metal);
                SetDesign.Lamp("Освещение подхода",new Vector3(-2.75f,.55f,z),"EDBD85",1.15f,5.2f);
            }
            SetDesign.Lamp("Посадочный прожектор",Helicopter+new Vector3(-2,5,0),"F3C990",8.3f,19);
            SetDesign.Lamp("След пожара",new Vector3(6,1,33),"E45D41",4.2f,8);
            Player=new GameObject("Пилот Джек Хейл").AddComponent<Walker>();
            Player.Setup(camera,Entry,0);
            var light=SetDesign.Lamp("Фонарь в лаборатории",new Vector3(.18f,-.2f,.12f),"DBF2FF",2.21f,11,camera.transform);
            light.type=LightType.Spot;
            light.spotAngle=68;
            weapon=gameObject.AddComponent<CampaignFire>();
            weapon.Build(art,camera.transform);
            weapon.Show(false);
            var nav = new GameObject("Навигация комплекса").AddComponent<NavMeshSurface>();
            nav.collectObjects=CollectObjects.Volume;
            nav.center=new Vector3(0,0,23);
            nav.size=new Vector3(21,4,65);
            nav.layerMask=Physics.DefaultRaycastLayers;
            nav.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
            nav.BuildNavMesh();
            for(int i=0;i<subjects.Length;i++)
            {
                subjects[i]=new GameObject("Малый образец").AddComponent<LabSubject>();
                subjects[i].Begin(art,Dens[i],i);
                if (i >= 4) subjects[i].gameObject.SetActive(false);
            }
            Say("Мираетов: «Наверху метеостанция. Но откуда здесь лифт и охрана?»",6);
        }

        void Wall(SetDesign art,float z,float door)
        {
            float left=door+7.5f-1.05f;
            float right=7.5f-door-1.05f;
            art.Box("Перегородка",new Vector3(-7.5f+left*.5f,1.7f,z),new Vector3(left,3.45f,.29f),art.Deep,null,true);
            art.Box("Перегородка",new Vector3(7.5f-right*.5f,1.7f,z),new Vector3(right,3.45f,.29f),art.Slate,null,true);
            art.Box("Перемычка двери",new Vector3(door,3.0f,z),new Vector3(2.08f,.88f,.3f),art.Deep,null,true);
            SetDesign.Lamp("Аварийный указатель двери",new Vector3(door,2.62f,z-.3f),"A3EAC2",3.3f,5.4f);
        }

        static void Text(string message,Vector3 position,float size)
        {
            var mesh=new GameObject(message).AddComponent<TextMesh>();
            mesh.transform.position=position;
            mesh.text=message;
            mesh.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.GetComponent<MeshRenderer>().sharedMaterial=mesh.font.material;
            mesh.fontSize=54;
            mesh.characterSize=size;
            mesh.anchor=TextAnchor.MiddleCenter;
            mesh.color=SetDesign.Hex("C3DECE");
        }

        public void Step(bool input)
        {
            if(!input)return;
            var key=Keyboard.current;
            Player.Walk();
            DamageFlash=Mathf.MoveTowards(DamageFlash,0,Time.deltaTime*1.8f);
            if (Time.time>=subtitleEnd) Subtitle="";
            weapon.Step(Armed && key?.rKey.wasPressedThisFrame==true);
            if (Armed && Mouse.current?.leftButton.isPressed==true) Fire();
            Prompt=Near(Objective,Repaired?4.2f:2.25f) ? (!Armed?"E · взять автомат"
                : !FoundEvidence?"E · взять документы" : !ReadEvidence?"E · открыть журнал"
                : !Repaired ? repairing ? "Подключение питания" : "E · подать питание" : "E · сесть в вертолёт") : "";
            if (key?.eKey.wasPressedThisFrame==true) Use();
            if (repairing && !Repaired && Near(Power,2.25f))
            {
                repairTime += Time.deltaTime;
                if (repairTime >= 2.15f)
                {
                    Repaired=true;
                    for(int i=4;i<subjects.Length;i++) subjects[i].gameObject.SetActive(true);
                    status.color=SetDesign.Hex("85F2AD");
                    Say("Мираетов: «Скопируй журнал. Если выберемся, отдадим его американской комиссии».",6);
                }
            }
            else if (!Repaired)
            {
                repairing=false;
                repairTime=0;
            }
            foreach(var subject in subjects)
            {
                if(subject==null || !subject.gameObject.activeSelf)continue;
                bool bite=subject.Step(Player.transform,alarm);
                if (bite && Time.time>=protectedUntil)
                {
                    protectedUntil=Time.time+1.15f;
                    Health=Mathf.Max(0,Health-.19f);
                    DamageFlash=.75f;
                }
            }
            if(Health<=0)
            {
                Player.ReturnTo(Entry);
                Health=1;
                protectedUntil=Time.time+6;
                Say("Вы укрылись у входа. Собранные документы при вас.",4);
                for(int i=0;i<subjects.Length;i++) subjects[i].BackToDen(Dens[i]);
            }
        }

        float repairTime;
        bool repairing;
        public float RepairProgress => repairTime/2.15f;

        public bool Fire()
        {
            if (!Armed || !weapon.Fire()) return false;
            if (Physics.Raycast(View.transform.position,View.transform.forward,out var hit,24,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))
                hit.collider.GetComponentInParent<LabSubject>()?.Hit();
            return true;
        }

        public bool Use()
        {
            if (!Near(Objective,Repaired?4.2f:2.25f)) return false;
            if (!Armed)
            {
                Armed=true;
                rifle.SetActive(false);
                weapon.Show(true);
                alarm=true;
                Say("Мираетов: «Паутина проводов… Держи свет на проходах».",5);
            }
            else if(!FoundEvidence)
            {
                FoundEvidence=true;
                Expedition.Evidence=true;
                folder.SetActive(false);
                Say("Папка N-01. Дата последней записи совпадает с нашим вылетом.",5);
            }
            else if(!ReadEvidence)
            {
                ReadEvidence=true;
                Say("Журнал N-01: «Людей скрещивали с местным видом. Одна особь пережила зачистку. Контур удержания разрушен».",10);
            }
            else if(!Repaired) repairing=true;
            else if(Repaired) SceneManager.LoadScene("Evacuation");
            return true;
        }

        bool Near(Vector3 point,float radius) => Vector3.Distance(Player.transform.position,point)<=radius;
        void Say(string text,float duration) { Subtitle=text; subtitleEnd=Time.time+duration; }
    }

    public sealed class LabSubject : MonoBehaviour
    {
        NavMeshAgent agent;
        NeedleCreature mesh;
        float nextPath;
        int stability=3;
        float ready;

        public void Begin(SetDesign art,Vector3 point,int index)
        {
            transform.position=point;
            agent=gameObject.AddComponent<NavMeshAgent>();
            agent.radius=.30f;
            agent.height=1.05f;
            agent.speed=2.75f+index*.12f;
            agent.acceleration=9;
            var hitbox=gameObject.AddComponent<CapsuleCollider>();
            hitbox.isTrigger=true;
            hitbox.height=1.08f;
            hitbox.radius=.40f;
            hitbox.center=Vector3.up*.52f;
            mesh=NeedleCreature.Create(art,transform,Vector3.zero,1.23f+index*.09f);
        }

        public bool Step(Transform target,bool active)
        {
            if(!agent.isOnNavMesh)return false;
            float range=Vector3.Distance(target.position,transform.position);
            if(active && Time.time>=ready && range<14 && Time.time>=nextPath)
            {
                nextPath=Time.time+.28f;
                agent.isStopped=false;
                Vector3 away=transform.position-target.position;
                away.y=0;
                agent.SetDestination(target.position+away.normalized*.70f);
            }
            mesh.Pace=agent.velocity.magnitude;
            return active && Time.time>=ready && range<1.08f;
        }

        public void Hit()
        {
            stability--;
            if(stability<=0)gameObject.SetActive(false);
            else
            {
                if(agent.isOnNavMesh)agent.isStopped=true;
                ready=Time.time+.27f;
            }
        }

        public void BackToDen(Vector3 point)
        {
            if(!gameObject.activeSelf || !agent.isOnNavMesh)return;
            agent.Warp(point);
            agent.ResetPath();
        }
    }
}

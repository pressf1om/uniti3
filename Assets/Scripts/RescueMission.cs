using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LastDescent
{
    public sealed class RescueMission : MonoBehaviour
    {
        public static readonly Vector3 Fire = new(3.45f,0,-6);
        public static readonly Vector3 Radio = new(-14.0f,0,17.1f);
        public static readonly Vector3 Crew = new(-17.55f,0,17.65f);
        public static readonly Vector3 Flashlight = new(.82f,0,-14.45f);
        public static readonly Vector3 Shelter = new(-5.15f,0,-.25f);
        public static readonly Vector3 BarricadeSupplies = new(-8.1f,0,-4.1f);
        static readonly Vector3 Cargo = new(-1.1f,0,6.4f);
        public static readonly Vector3 BoosterPoint = new(10.25f,0,17.7f);
        static readonly Vector3[] FlareSupply = {new(-8.1f,0,8.7f),new(-16.9f,0,19.12f),new(11.6f,0,22.6f)};
        static readonly Vector3[] Rations = {new(-2.8f,0,-9f),new(-15.9f,0,19.1f),new(5.9f,0,16.2f)};
        static readonly Vector3 CampRest = new(6.1f,.07f,-3.6f);
        static readonly Vector3[] WoodPiles = { new(3.7f,0,-10.7f),new(-9,0,7),new(-24,0,21) };
        static readonly int[] Frequency = { 2, 1, 3 };
        static readonly string[] Instructions = { "сбейте доски поперечинами", "закрепите левый полоз",
            "прикрутите правый полоз", "затяните страховочную стропу" };

        public float Warmth { get; private set; }
        public float CraftProgress => craft / CraftTime;
        public const float CraftTime = 1.46f;
        public bool HasFlashlight { get; private set; }
        public bool AssemblyAllowed => spoke && SignalSent && survivedStorm;
        public bool InShelter => Near(Shelter,2.3f) && site.Player.transform.position.z > -2.45f;
        public float Darkness { get; private set; }
        public float Vision { get; private set; }
        public float VisionReveal { get; private set; }
        public bool FlaresAvailable => flareFound;
        public float Exposure { get; private set; }
        public int Flares { get; private set; } = 20;
        public int Snacks { get; private set; }
        public int Injections { get; private set; } = 2;
        public float DigProgress => digTime/.72f;
        public bool FireLit => fireTime > 0;
        public bool SignalSent { get; private set; }
        public bool RadioOpen { get; private set; }
        public int SignalSteps { get; private set; }
        public bool CreatureNear => stalker.Hunting;
        public bool LampOn => torch.enabled;
        public int Fuel { get; private set; }
        public FieldSled Sled { get; private set; }
        public string Subtitle => Time.time < subtitleEnd ? subtitle : "";
        public string CraftPrompt(SledPart part) => "Держите E · "+Instructions[(int)part.Kind];
        public string Status => !HasFlashlight ? "НАЙДИТЕ ФОНАРИК"
            : Sled != null ? (Sled.Passenger ? "ДОСТАВЬТЕ МИРАЕТОВА К СПУСКУ" : "УЛОЖИТЕ МИРАЕТОВА В САНИ")
            : !litOnce && !spoke ? "РАЗВЕДИТЕ КОСТЁР У ОБЛОМКОВ"
            : !spoke ? "НАЙДИТЕ МИРАЕТОВА В РАДИОБУДКЕ"
            : !SignalSent ? "ПЕРЕДАЙТЕ СИГНАЛ БЕДСТВИЯ"
            : !fortified ? (hasBarricade ? "УКРЕПИТЕ ФЮЗЕЛЯЖ" : "ВОЗЬМИТЕ ОБЛОМКИ ДЛЯ УКРЫТИЯ")
            : !survivedStorm ? "ПЕРЕЖДИТЕ БУРЮ В ФЮЗЕЛЯЖЕ"
            : "СМАСТЕРИТЕ САНИ";
        public string CargoName(SledPart part) => part.Label;

        SetDesign art;
        CrashSite site;
        Transform survivor;
        Transform navigator;
        bool ambushSeen;
        float ambushAt;
        Transform hammer;
        Transform flame;
        Light fireLight;
        Light torch;
        Light radioLight;
        TextMesh radioDisplay;
        AudioSource audioSource;
        Transform flashlightModel;
        GameObject barricade;
        Light ember;
        Light immediateSight;
        Light lens;
        Transform flareGlow;
        float flareEnd;
        float flareTime;
        Vector3 flareVelocity;
        float shelterTime;
        float visionUntil;
        float visionStart;
        float recoveredAt;
        SledPart digging;
        float digTime;
        bool hasBarricade;
        bool fortified;
        bool survivedStorm;
        bool eyesArrived;
        bool mentionedNavigator;
        bool flareFound;
        bool chargedModule;
        bool holdingBooster;
        GameObject boosterModel;
        readonly GameObject[] flareBoxes = new GameObject[FlareSupply.Length];
        AudioSource detector;
        Light cargoLight;
        readonly GameObject[] rations = new GameObject[Rations.Length];
        readonly Light[] eyes = new Light[3];
        SnowStalker stalker;
        float fireTime;
        float subtitleEnd;
        float craft;
        float safeUntil;
        float footCycle;
        int crewWaypoint;
        bool litOnce;
        bool spoke;
        bool nearHut;
        bool crewInCamp;
        readonly float[] replenish = new float[WoodPiles.Length];

        string subtitle = "";

        public void Build(CrashSite crash,SetDesign design)
        {
            art = design;
            site = crash;
            Warmth = Expedition.HardLanding ? .58f : .76f;
            audioSource = gameObject.AddComponent<AudioSource>();
            Darkness = 1;
            immediateSight = SetDesign.Lamp("Снег у ног",new Vector3(0,-.65f,.22f),"8098B7",.54f,3.25f,site.View.transform);
            torch = SetDesign.Lamp("Фонарь пилота", new Vector3(.22f,-.18f,.07f),"D9F0FF",2.9f,4.75f,site.View.transform);
            torch.type = LightType.Spot;
            torch.spotAngle = 64;
            torch.innerSpotAngle = 25;
            torch.shadows = LightShadows.None;
            torch.enabled = false;
            flashlightModel = ImportedModels.Place("Фонарик под снегом","Equipment/SM_Flashlight",Flashlight+Vector3.up*.06f,
                Quaternion.Euler(0,22,5),new Vector3(.34f,0,0),null,art.Metal).transform;
            lens = SetDesign.Lamp("Светодиод фонарика",Flashlight+Vector3.up*.15f,"A8DBFF",.9f,1.45f);
            BuildShelter();
            BuildSupplies();
            BuildFire();
            BuildHut();
            BuildGateAndForest();
            var crewVisual = new GameObject("Мираетов");
            survivor = crewVisual.transform;
            survivor.position = Crew;
            var model = ImportedModels.Place("Мираетов · бортмеханик","RescueAircraft/winterman",Vector3.zero,
                Quaternion.Euler(0,180,0),new Vector3(.69f,1.66f,.51f),survivor,ImportedModels.Textured("RescueAircraft/winterman-0-base",.12f));
            model.transform.localRotation *= Quaternion.Euler(9,0,0);
            hammer = ImportedModels.Place("Молоток","Survival/tool-hammer",new Vector3(.46f,-.40f,.75f),
                Quaternion.Euler(4,16,21),new Vector3(.55f,0,0),site.View.transform,
                ImportedModels.Textured("Survival/Textures/colormap",.16f)).transform;
            hammer.gameObject.SetActive(false);
            Say("Под снегом мигает фонарик. Он позади вас.",7);
        }

        public void StartThreat()
        {
            stalker = new GameObject("Снежный человек").AddComponent<SnowStalker>();
            stalker.Build(art);
        }

        void BuildShelter()
        {
            var body = new GameObject("Оторванная секция фюзеляжа").transform;
            body.position = Shelter;
            art.Box("Пол самолёта",new Vector3(0,.035f,0),new Vector3(3.7f,.11f,6.25f),art.Metal,body,true);
            art.Box("Панель слева",new Vector3(-1.71f,1.14f,0),new Vector3(.15f,2.3f,6.2f),art.Metal,body,true);
            art.Box("Панель справа",new Vector3(1.71f,1.14f,0),new Vector3(.15f,2.3f,6.2f),art.Metal,body,true);
            art.Box("Крыша фюзеляжа",new Vector3(0,2.54f,.11f),new Vector3(3.65f,.18f,6.45f),art.Metal,body,true);
            art.Box("Торец кабины",new Vector3(0,1.21f,3.04f),new Vector3(3.66f,2.53f,.22f),art.Deep,body,true);
            for (int i=0;i<6;i++)
            {
                float z = -2.45f+i*.95f;
                art.Stretch("Шпангоут",new Vector3(-1.57f,2.24f,z),new Vector3(1.57f,2.24f,z),.085f,art.Deep,body);
                art.Box("Разбитый иллюминатор",new Vector3(1.62f,1.56f,z),new Vector3(.06f,.33f,.40f),art.Glass,body);
            }
            navigator=ImportedModels.Place("Раненый штурман","RescueAircraft/winterman",new Vector3(-1.15f,.065f,2.15f),
                Quaternion.Euler(-90,0,22),new Vector3(.68f,1.67f,.54f),body,ImportedModels.Textured("RescueAircraft/winterman-0-base",.15f)).transform;
            ImportedModels.Place("Аварийное одеяло","Survival/bedroll-packed",new Vector3(1.08f,.06f,1.8f),Quaternion.identity,
                new Vector3(.64f,0,0),body,ImportedModels.Textured("Survival/Textures/colormap",.10f));
            barricade = new GameObject("Укрепление входа");
            barricade.transform.SetParent(body,false);
            for (int i=0;i<3;i++)
                art.Box("Прибитая планка",new Vector3(i%2==0 ? -.91f : .91f,.43f+i*.49f,-2.81f),
                    new Vector3(1.14f,.19f,.115f),art.Brown,barricade.transform).transform.localRotation=Quaternion.Euler(0,0,9-i*7);
            barricade.SetActive(false);
            ember = SetDesign.Lamp("Угли в жестяном поддоне",new Vector3(-.89f,.32f,-.50f),"FF8E42",2.24f,6.8f,body);
            ember.enabled = false;
            ImportedModels.Place("Листы обшивки","Survival/metal-panel-screws",BarricadeSupplies+Vector3.up*.10f,
                Quaternion.Euler(82,28,0),new Vector3(1.50f,0,0),null,ImportedModels.Textured("Survival/Textures/colormap",.18f));
            for (int i=0;i<3;i++)
            {
                var point = Shelter+new Vector3(3.5f+i*2.15f,1.8f+(i%2)*.33f,2.1f+1.8f*i);
                eyes[i] = SetDesign.Lamp("Взгляд из темноты",point,"FFAC66",1.8f,1.3f);
                eyes[i].enabled = false;
                var eyesRoot=eyes[i].transform;
                var eyeMaterial = new Material(art.Orange);
                eyeMaterial.EnableKeyword("_EMISSION");
                eyeMaterial.SetColor("_EmissionColor",SetDesign.Hex("FF913E")*1.8f);
                for(int k=-1;k<=1;k+=2)
                    art.Box("Отблеск глаза",new Vector3(k*.17f,0,0),new Vector3(.074f,.043f,.056f),eyeMaterial,eyesRoot);
                eyesRoot.gameObject.SetActive(false);
            }
        }

        void BuildSupplies()
        {
            for (int i=0;i<Rations.Length;i++)
                rations[i] = ImportedModels.Place("Аварийный паёк","Survival/box-open",Rations[i],Quaternion.Euler(0,i*24,0),
                    new Vector3(.56f,0,0),null,ImportedModels.Textured("Survival/Textures/colormap",.13f));
            for(int i=0;i<FlareSupply.Length;i++)
                flareBoxes[i] = ImportedModels.Place("Запас сигнальных патронов","Survival/box-open",FlareSupply[i],
                    Quaternion.Euler(0,34*i,0),new Vector3(.68f,0,0),null,ImportedModels.Textured("Survival/Textures/colormap",.13f));
            boosterModel = ImportedModels.Place("Аварийный ускоритель","Survival/bottle",BoosterPoint,
                Quaternion.Euler(65,12,0),new Vector3(.65f,0,0),null,art.Metal);
            SetDesign.Lamp("Контрольный огонь ускорителя",BoosterPoint+Vector3.up*.19f,"FFA75F",.7f,1.8f, null)
                .transform.SetParent(boosterModel.transform,true);
            for (int i=0;i<6;i++)
            {
                var point = new Vector3(-8.1f+i*3.3f,0,4.7f+(i*7%9));
                art.Rock("Камень с насечками",point,new Vector3(.82f,1.23f,.61f),art.Deep,i*17);
                new GameObject("Знак на камне").AddComponent<MountainMark>().Draw(point+new Vector3(0,.51f,-.50f),.74f);
            }
            var container = ImportedModels.Place("Опечатанный груз","Survival/box-large",Cargo,Quaternion.Euler(0,22,0),
                new Vector3(1.2f,.93f,.75f),null,ImportedModels.Textured("Survival/Textures/colormap",.18f));
            art.Box("Пломба груза",Cargo+new Vector3(0,.71f,-.39f),new Vector3(.19f,.20f,.06f),art.Yellow);
            new GameObject("Знак груза").AddComponent<MountainMark>().Draw(Cargo+new Vector3(0,.66f,-.45f),.45f);
            detector = ExpeditionVisuals.Detector(container);
            cargoLight = SetDesign.Lamp("Датчик груза",Cargo+new Vector3(.11f,.88f,-.42f),"D9E683",1.4f,3.2f);
            flareGlow = new GameObject("Сигнальная вспышка").transform;
            SetDesign.Lamp("Свет сигнальной ракеты",Vector3.zero,"FF764F",5.8f,12.5f,flareGlow);
            flareGlow.gameObject.SetActive(false);
        }

        void BuildFire()
        {
            ImportedModels.Place("Кострище","Survival/campfire-pit",Fire,Quaternion.identity,
                new Vector3(1.9f,0,0),null,ImportedModels.Textured("Survival/Textures/colormap",.12f));
            for (int i=0;i<WoodPiles.Length;i++)
                ImportedModels.Place("Валежник","Survival/resource-wood",WoodPiles[i],Quaternion.Euler(0,i*72,0),
                    new Vector3(1.35f,0,0),null,ImportedModels.Textured("Survival/Textures/colormap",.12f));
            flame = new GameObject("Огонь и искры").transform;
            flame.position = Fire+Vector3.up*.22f;
            var sparks = ExpeditionVisuals.Snow(art,flame,true);
            sparks.transform.localPosition = new Vector3(0,.25f,0);
            sparks.transform.localRotation = Quaternion.Euler(-90,0,0);
            var config = sparks.main;
            config.startColor = new ParticleSystem.MinMaxGradient(SetDesign.Hex("FF7B2D"),SetDesign.Hex("FFD585"));
            config.startSpeed = new ParticleSystem.MinMaxCurve(.4f,1.95f);
            config.startLifetime = .64f;
            config.startSize = new ParticleSystem.MinMaxCurve(.07f,.29f);
            var emission = sparks.emission;
            emission.rateOverTime = 35;
            var shape = sparks.shape;
            shape.angle = 17;
            shape.radius = .25f;
            fireLight = SetDesign.Lamp("Тепло костра",new Vector3(0,.85f,0),"FF8B43",5,15,flame);
            flame.gameObject.SetActive(false);
        }

        void BuildHut()
        {
            var cabin = new GameObject("Радиобудка «Север»").transform;
            cabin.position = new Vector3(-15.6f,0,17.6f);
            art.Box("Крыша",new Vector3(0,2.93f,0),new Vector3(6.25f,.26f,6.1f),art.Deep,cabin,true);
            art.Box("Задняя стена",new Vector3(0,1.4f,2.85f),new Vector3(6.1f,2.8f,.24f),art.Slate,cabin,true);
            art.Box("Западная стена",new Vector3(-2.91f,1.4f,0),new Vector3(.22f,2.8f,5.7f),art.Brown,cabin,true);
            art.Box("Восточная стена",new Vector3(2.91f,1.4f,0),new Vector3(.22f,2.8f,5.7f),art.Slate,cabin,true);
            art.Box("Фасад слева",new Vector3(-1.98f,1.4f,-2.85f),new Vector3(2.13f,2.8f,.25f),art.Brown,cabin,true);
            art.Box("Фасад справа",new Vector3(1.98f,1.4f,-2.85f),new Vector3(2.13f,2.8f,.25f),art.Brown,cabin,true);
            art.Box("Рама выломанной двери",new Vector3(0,2.64f,-2.85f),new Vector3(1.89f,.34f,.32f),art.Deep,cabin,true);
            art.Box("Окно",new Vector3(1.89f,1.72f,-3),new Vector3(1.06f,.58f,.10f),art.Glass,cabin);
            art.Box("Антенна",new Vector3(1.95f,4.84f,1.36f),new Vector3(.13f,3.7f,.13f),art.Metal,cabin);
            art.Box("Траверса",new Vector3(1.95f,6.35f,1.36f),new Vector3(2.3f,.08f,.08f),art.Metal,cabin);
            art.Box("Табличка радиобудки",new Vector3(-1.94f,2.08f,-3.02f),new Vector3(1.85f,.45f,.09f),art.Deep,cabin);
            WorldText("РАДИО / СЕВЕР",new Vector3(-17.54f,2.09f,14.5f),.0105f,SetDesign.Hex("FFD1A1"));
            art.Box("Радиоприёмник",Radio + Vector3.up*.9f,new Vector3(1.35f,.48f,.81f),art.Deep,null,true);
            art.Box("Шкала настройки",Radio+new Vector3(0,.94f,-.43f),new Vector3(1.01f,.21f,.06f),art.Glass);
            radioDisplay = WorldText("1   2   3",Radio+new Vector3(0,.94f,-.47f),.012f,SetDesign.Hex("D9F7F2"));
            art.Box("Табличка с подсказкой",new Vector3(-14.79f,1.67f,20.3f),new Vector3(2.52f,.74f,.11f),art.Deep);
            WorldText("ПОРЯДОК ВЫЗОВА\nРЕЗЕРВ → АНТЕННА → ПЕРЕДАЧА",
                new Vector3(-14.79f,1.67f,20.21f),.0109f,SetDesign.Hex("FFE9C8"));
            SetDesign.Lamp("Лампа над входом",new Vector3(-15.6f,2.41f,14.2f),"FFB768",4.1f,11);
            radioLight = SetDesign.Lamp("Аварийная лампа радиобудки",new Vector3(-15.6f,2.19f,17.54f),"FF6044",3.6f,8.4f);
        }

        void BuildGateAndForest()
        {
            for (int i=0;i<55;i++)
            {
                float x = -10-(i*97%241)*.10f;
                float z = 4+(i*71%268)*.13f;
                if (Vector2.Distance(new Vector2(x,z),new Vector2(-15.6f,17.6f)) < 6.1f ||
                    Mathf.Abs(z - (x * -.81f + 2.1f)) < 2.0f) continue;
                art.Tree(new Vector3(x,-.08f,z),1.12f+i%6*.38f);
            }
            for (int i=0;i<5;i++)
            {
                float x = 12-3.2f*i;
                float z = 23.4f-2.05f*i;
                art.Flag(new Vector3(x,0,z),15,false);
                SetDesign.Lamp("Маршрут к спуску",new Vector3(x,1.10f,z),"E9B46E",2.1f,5.3f);
            }
            for (int i=-1;i<=1;i+=2)
            {
                float x = FieldSled.Gate.x+i*2.7f;
                art.Flag(new Vector3(x,0,27.6f),-12,true);
                art.Flag(new Vector3(x,0,30.2f),13,true);
                SetDesign.Lamp("Фонарь стартовых ворот",new Vector3(x,1.6f,27.5f),"FF9E52",3.4f,7);
                ImportedModels.Place("Снежное ограждение","Survival/fence",new Vector3(x,0,29),Quaternion.Euler(0,90,0),
                    new Vector3(2.65f,0,0),null,ImportedModels.Textured("Survival/Textures/colormap",.12f));
            }
            art.Box("Разметка старта",FieldSled.Gate+Vector3.down*.125f,new Vector3(4.65f,.025f,1.27f),art.Ice);
            WorldText("СПУСК",FieldSled.Gate+new Vector3(0,1.42f,1),.025f,SetDesign.Hex("FFE5A8"));
        }

        TextMesh WorldText(string label,Vector3 position,float size,Color tint)
        {
            var text = new GameObject(label).AddComponent<TextMesh>();
            text.transform.position = position;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontSize = 52;
            text.characterSize = size;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.color = tint;
            text.text = label;
            return text;
        }

        public void Step(bool allowInput,bool crafting)
        {
            if (!allowInput) return;
            var keys = Keyboard.current;
            if (HasFlashlight && keys?.fKey.wasPressedThisFrame == true) torch.enabled = !torch.enabled;
            if (flareFound && Mouse.current?.leftButton.wasPressedThisFrame == true) SignalFlare();
            if (keys?.hKey.wasPressedThisFrame == true && Snacks > 0)
            {
                Snacks--;
                Warmth = Mathf.Min(1,Warmth+.31f);
                Say("Паёк съеден. Силы возвращаются.");
            }
            if (keys?.vKey.wasPressedThisFrame == true && Injections > 0 && (Vision > .07f || Time.time < visionUntil))
            {
                Injections--;
                visionUntil = 0;
                recoveredAt = Time.time+38;
                Say("Дрожь отступила. Дышите медленно.");
            }
            if (Sled != null && !Sled.Dragging && Near(Sled.Position,3) && keys != null)
            {
                if (keys.zKey.isPressed) Sled.Turn(-1);
                if (keys.xKey.isPressed) Sled.Turn(1);
            }
            if (!ambushSeen && HasFlashlight && Near(Shelter,7.8f) && !spoke)
            {
                ambushSeen=true;
                ambushAt=Time.time;
                safeUntil=Time.time+8.4f;
                stalker?.Appear(Shelter+new Vector3(0,0,-4.15f));
                Say("Штурман: «Джек… берегись…» Из-за обшивки тянутся длинные руки.",4.4f);
            }
            if (ambushSeen && ambushAt > 0)
            {
                navigator.localPosition += new Vector3(-.25f,0,.55f)*Time.deltaTime;
                if (Time.time>ambushAt+2.2f)
                {
                    ambushAt=0;
                    navigator.gameObject.SetActive(false);
                    stalker?.Repel();
                    Say("Штурман замолк. Мираетов отвечает из радиобудки.",5.4f);
                }
            }
            nearHut = Near(new Vector3(-15.6f,0,17.6f),3);
            if (!Near(Radio,2.4f)) RadioOpen = false;
            if (RadioOpen && keys != null)
            {
                if (keys.digit1Key.wasPressedThisFrame) Tune(1);
                if (keys.digit2Key.wasPressedThisFrame) Tune(2);
                if (keys.digit3Key.wasPressedThisFrame) Tune(3);
            }
            float dt = Time.deltaTime;
            Darkness = Mathf.MoveTowards(Darkness,0,dt*.68f);
            ImmediateEffects(dt);
            if (fortified && !survivedStorm)
            {
                if (InShelter)
                {
                    shelterTime += dt;
                    if (shelterTime >= 6.5f)
                    {
                        survivedStorm = true;
                        Darkness = 1;
                        ember.enabled = false;
                        fireTime = 0;
                        stalker?.Repel();
                        safeUntil = Time.time+16;
                        Say("Час спустя. Угли погасли. Снаружи тихо. Пора собирать сани.",9);
                    }
                }
                else shelterTime = Mathf.Max(0,shelterTime-dt*.28f);
            }
            if (SignalSent && !eyesArrived && !survivedStorm && !nearHut)
            {
                eyesArrived = true;
                stalker?.Appear(new Vector3(-9,0,6.9f));
                Say("Мираетов: «В снегу глаза. Укрепи вход и спрячься в фюзеляже».",7);
            }
            foreach (Light eye in eyes)
                eye.transform.gameObject.SetActive(eyesArrived && !survivedStorm && (InShelter || fortified));
            fireTime = Mathf.Max(0,fireTime-dt);
            flame.gameObject.SetActive(FireLit);
            if (FireLit) fireLight.intensity = 4.3f+Mathf.PerlinNoise(Time.time*6.7f,0)*2.2f;
            bool warm = FireLit && Near(Fire,5f) || nearHut || InShelter;
            Warmth = Mathf.Clamp01(Warmth+dt*(warm ? .118f : -.0053f));
            if (!crafting) craft = Mathf.MoveTowards(craft,0,dt*1.9f);
            hammer.gameObject.SetActive(crafting && craft > 0);
            hammer.localRotation = Quaternion.Euler(5+Mathf.Sin(Time.time*22)*38,23,18);
            stalker?.Step(site.Player.transform,site.View,LampOn,FireLit,Fire,
                (eyesArrived || ambushAt > 0) && (survivedStorm || !nearHut),InShelter);
            if (CreatureNear && Time.time >= recoveredAt && survivedStorm)
            {
                recoveredAt = Time.time+33;
                BeginVision();
            }
            if (Time.time < visionUntil)
            {
                float age = Time.time-visionStart;
                VisionReveal = Mathf.SmoothStep(0,1,Mathf.Clamp01(age/5.1f));
                Vision = Mathf.SmoothStep(.055f,.96f,Mathf.Clamp01(age/5.5f)) *
                    (1-Mathf.SmoothStep(0,1,Mathf.Clamp01((age-6.0f)/2.25f)));
            }
            else
            {
                Vision=Mathf.MoveTowards(Vision,0,dt*1.47f);
                if (Vision<=0) VisionReveal=0;
            }
            if (Time.time >= safeUntil && (Warmth <= 0 || stalker != null && stalker.Caught(site.Player.transform)))
                Recover(Warmth > 0);
            UpdateCrew(dt);
            if (Sled != null && Sled.Position.y < -1) Sled.Recover();
            site.Player.MoveScale = Sled != null && Sled.Dragging ? .59f : Warmth < .25f || Vision > .5f ? .82f : 1f;
        }

        void BeginVision()
        {
            visionStart=Time.time;
            visionUntil=Time.time+8.25f;
            Say("Что-то проступает перед глазами. V · аптечка",5);
        }

        void ImmediateEffects(float dt)
        {
            immediateSight.intensity = HasFlashlight ? .27f : .88f;
            if (!HasFlashlight) lens.intensity = .67f + Mathf.Sin(Time.time*5)*.25f;
            float distance = Vector3.Distance(site.Player.transform.position,Cargo);
            Exposure = Mathf.MoveTowards(Exposure,Mathf.Clamp01((6.1f-distance)/4.5f),dt*1.3f);
            if (detector != null)
            {
                detector.volume = Expedition.Volume * Exposure * .40f;
                detector.pitch = .65f+Exposure*1.5f;
            }
            if (cargoLight != null) cargoLight.intensity = .65f + Mathf.PerlinNoise(Time.time*4.5f,0)*.89f;
            if (flareGlow.gameObject.activeSelf)
            {
                flareGlow.position += flareVelocity*dt;
                flareVelocity += Vector3.down*(dt*2.8f);
                if (flareGlow.position.y < .32f)
                {
                    flareGlow.position = new Vector3(flareGlow.position.x,.32f,flareGlow.position.z);
                    flareVelocity = Vector3.zero;
                }
                if (Time.time > flareEnd) flareGlow.gameObject.SetActive(false);
            }
        }

        void SignalFlare()
        {
            if (Flares <= 0 || Time.time < flareTime) return;
            Flares--;
            flareTime = Time.time+.48f;
            flareEnd = Time.time+2.6f;
            flareGlow.SetPositionAndRotation(site.View.transform.position+site.View.transform.forward*.7f,Quaternion.identity);
            flareGlow.gameObject.SetActive(true);
            flareVelocity = site.View.transform.forward*15.4f + Vector3.up*1.22f;
            stalker?.RepelLight(site.View.transform.position,site.View.transform.forward,chargedModule);
            ExpeditionVisuals.Chime(audioSource);
        }

        public void Dig(SledPart part,bool pressing)
        {
            if (part != digging)
            {
                digging = part;
                digTime = 0;
            }
            if (part == null || !pressing) { digTime = 0; return; }
            digTime += Time.deltaTime;
            if (digTime < .72f) return;
            part.Unearth();
            digTime = 0;
            Say("Из-под снега показалась деталь",2.5f);
        }

        public bool AdvanceCraft(SledPart part)
        {
            if (craft <= 0) ExpeditionVisuals.Chime(audioSource);
            craft += Time.deltaTime;
            if (craft < CraftTime) return false;
            craft = 0;
            return part.Fit(site);
        }

        public bool Interact()
        {
            if (!HasFlashlight && Near(Flashlight,2.08f))
            {
                if (!FacingFlashlight()) return true;
                HasFlashlight = true;
                torch.enabled = true;
                lens.enabled = false;
                flashlightModel.gameObject.SetActive(false);
                Say("Фонарик включился. Я вижу обломки. Надо найти остальных.",6.5f);
                return true;
            }
            if (!HasFlashlight) return false;
            if (!chargedModule && flareFound && Near(Cargo,1.85f))
            {
                chargedModule = true;
                Say("Найден световой модуль. Вспышка теперь отпугивает существ шире.",5.1f);
                return true;
            }
            if (flareFound && Flares < 20)
                for (int i=0;i<FlareSupply.Length;i++)
                    if (flareBoxes[i].activeSelf && Near(FlareSupply[i],1.65f))
                    {
                        Flares = Mathf.Min(20,Flares+8);
                        flareBoxes[i].SetActive(false);
                        Say("В коробке восемь сигнальных патронов.");
                        return true;
                    }
            if (AssemblyAllowed && boosterModel.activeSelf && Near(BoosterPoint,1.55f))
            {
                holdingBooster = true;
                boosterModel.SetActive(false);
                Say("Найден аварийный ускоритель. Его можно закрепить на санях.");
                return true;
            }
            if (holdingBooster && Sled != null && Near(Sled.Position,3.45f) && !Sled.Dragging)
            {
                holdingBooster = false;
                Expedition.BoosterAttached = true;
                Sled.AttachBoost(art);
                Say("Ускоритель закреплён. На спуске нажмите Shift.");
                return true;
            }
            if (InShelter && !mentionedNavigator)
            {
                mentionedNavigator = true;
                flareFound = true;
                Say("Штурман замолк. Под его сиденьем — сигнальная ракетница. ЛКМ · отпугнуть светом.",8);
                return true;
            }
            if (SignalSent && !fortified && !hasBarricade && Near(BarricadeSupplies,2.1f))
            {
                hasBarricade = true;
                Say("Обшивка подойдёт, чтобы прикрыть вход.",4);
                return true;
            }
            if (SignalSent && !fortified && hasBarricade && Near(Shelter+Vector3.back*2,2.4f))
            {
                fortified = true;
                barricade.SetActive(true);
                ember.enabled = true;
                ExpeditionVisuals.Chime(audioSource);
                Say("Вход укреплён. Зайдите внутрь и переждите бурю.",6);
                return true;
            }
            for(int i=0;i<Rations.Length;i++)
            {
                if (!rations[i].activeSelf || !Near(Rations[i],1.55f)) continue;
                rations[i].SetActive(false);
                Snacks++;
                Say("Найден паёк · H съесть",3.2f);
                return true;
            }
            if (Sled != null && Sled.Dragging)
            {
                Sled.SetDragging(false);
                return true;
            }
            if (Sled != null && Near(Sled.Position,3.45f))
            {
                if (!Sled.Passenger && ReadyPassenger())
                {
                    Sled.Load();
                    survivor.SetParent(Sled.transform,false);
                    survivor.localPosition = new Vector3(0,.42f,-.12f);
                    survivor.localRotation = Quaternion.Euler(-66,0,0);
                    survivor.localScale = Vector3.one*.78f;
                    Expedition.RescuingCrew = true;
                    Say("Мираетов: «Станция ждёт нас. Продержись до её огней».",6);
                }
                else if (Sled.Pushed && Sled.Speed > .30f)
                {
                    Expedition.Installed = Expedition.Complete;
                    Expedition.LaunchSpeed = Sled.Speed;
                    SceneManager.LoadScene("Descent");
                }
                else if (Sled.AtGate && Sled.Passenger)
                {
                    if (site.Player.transform.position.z>Sled.Position.z+.46f)
                    {
                        Say("Обойдите сани и встаньте сзади.");
                        return true;
                    }
                    stalker?.Appear(FieldSled.Gate+new Vector3(-3.45f,0,-6.2f));
                    safeUntil = Time.time+3;
                    Sled.Push();
                    Say("Мираетов: «Сзади! Прыгай!»",3);
                }
                else
                    Sled.SetDragging(!Sled.Dragging);
                return true;
            }
            if (Sled != null && Near(FieldSled.Start,3) && !Near(Sled.Position,4))
            {
                Sled.Recover();
                Say("Сани подтянуты к верстаку");
                return true;
            }
            if (!spoke && Near(Crew,2.05f))
            {
                spoke = true;
                Say("Мираетов: «Станция в четырёх километрах. Нога не держит. Передай: борт семнадцать, нужна эвакуация».",8);
                return true;
            }
            if (!SignalSent && Near(Radio,1.9f))
            {
                RadioOpen = true;
                Say("На дальней стене табличка с порядком вызова.",4);
                return true;
            }
            if (Near(Fire,2))
            {
                if (Fuel == 0) Say("Нужен валежник. Ближайшая куча у тропы.");
                else
                {
                    Fuel--;
                    litOnce = true;
                    fireTime = Mathf.Min(175,fireTime+100);
                    ExpeditionVisuals.Chime(audioSource);
                    Say("Огонь отпугивает существо. Рядом с ним можно согреться.");
                }
                return true;
            }
            for (int i=0;i<WoodPiles.Length;i++)
            {
                if (!Near(WoodPiles[i],1.8f)) continue;
                if (Fuel >= 3) Say("Больше дров не унести");
                else if (Time.time >= replenish[i])
                {
                    Fuel++;
                    replenish[i] = Time.time+13;
                    Say("Сухие дрова подобраны");
                }
                return true;
            }
            return false;
        }

        public void Tune(int channel)
        {
            if (!RadioOpen || SignalSent) return;
            if (channel == Frequency[SignalSteps])
            {
                SignalSteps++;
                ExpeditionVisuals.Chime(audioSource,SignalSteps == Frequency.Length);
                if (SignalSteps == Frequency.Length)
                {
                    SignalSent = true;
                    RadioOpen = false;
                    radioLight.color = SetDesign.Hex("A0F3BC");
                    radioDisplay.text = "SOS / ПРИНЯТО";
                    Say("Станция: «Борт 17, приём. Спускайтесь по световым меткам. Идёт снежный ураган, возможна лавина. Укройтесь».",8);
                }
            }
            else
            {
                SignalSteps = 0;
                Say("Помехи. Начните с первого положения.",2.6f);
            }
        }

        public string Hint()
        {
            if (!HasFlashlight)
                return Near(Flashlight,2.08f) && FacingFlashlight() ? "E · поднять фонарик" : "Развернитесь к мигающему огоньку";
            if (holdingBooster && Sled != null && Near(Sled.Position,3.45f) && !Sled.Dragging) return "E · закрепить ускоритель на санях";
            if (AssemblyAllowed && boosterModel.activeSelf && Near(BoosterPoint,1.55f)) return "E · взять аварийный ускоритель";
            if (flareFound && Flares < 20)
                for (int i=0;i<FlareSupply.Length;i++)
                    if (flareBoxes[i].activeSelf && Near(FlareSupply[i],1.65f)) return "E · взять сигнальные патроны";
            if (!chargedModule && flareFound && Near(Cargo,1.85f)) return "E · взять световой модуль рядом с грузом";
            if (SignalSent && !fortified && !hasBarricade && Near(BarricadeSupplies,2.1f)) return "E · взять обломки обшивки";
            if (SignalSent && !fortified && hasBarricade && Near(Shelter+Vector3.back*2,2.4f)) return "E · укрепить вход";
            if (InShelter && !mentionedNavigator) return "E · осмотреть кабину";
            if (InShelter && fortified && !survivedStorm) return "Оставайтесь внутри · переждите бурю";
            for (int i=0;i<Rations.Length;i++)
                if (rations[i].activeSelf && Near(Rations[i],1.55f)) return "E · забрать паёк";
            if (Sled != null)
            {
                if (Sled.Dragging) return "E · опустить сани";
                if (Near(Sled.Position,3.45f))
                {
                    if (!Sled.Passenger && ReadyPassenger()) return "E · уложить Мираетова";
                    if (Sled.Pushed && Sled.Speed > .30f) return "E · запрыгнуть в сани";
                    if (Sled.AtGate && Sled.Passenger) return site.Player.transform.position.z>Sled.Position.z+.46f
                        ? "Обойдите сани сзади" : "E · толкнуть сани";
                    return "E · взять верёвку и тащить";
                }
                if (Near(FieldSled.Start,3) && !Near(Sled.Position,4)) return "E · подтянуть сани к верстаку";
            }
            if (!spoke && Near(Crew,2.05f)) return "E · поговорить с Мираетовым";
            if (!SignalSent && Near(Radio,1.9f)) return RadioOpen ? "Настройте рацию клавишами 1–3" : "E · открыть радиостанцию";
            if (Near(Fire,2f)) return FireLit ? "E · подбросить дрова" : "E · разжечь костёр";
            for (int i=0;i<WoodPiles.Length;i++)
                if (Near(WoodPiles[i],1.8f) && Time.time >= replenish[i]) return "E · взять дрова";
            return "";
        }

        public bool Goal(out Vector3 position,out string label)
        {
            if (!HasFlashlight)
            {
                position = Flashlight;
                label = "ФОНАРИК";
                return false;
            }
            if (!litOnce && !spoke)
            {
                position = Fuel > 0 ? Fire : WoodPiles[0];
                label = Fuel > 0 ? "КОСТРИЩЕ" : "ДРОВА";
                return true;
            }
            if (!spoke || !SignalSent)
            {
                position = spoke ? Radio : Crew;
                label = "РАДИОБУДКА";
                return true;
            }
            if (!fortified || !survivedStorm)
            {
                position = hasBarricade ? Shelter : BarricadeSupplies;
                label = hasBarricade ? "ФЮЗЕЛЯЖ" : "ОБЛОМКИ ОБШИВКИ";
                return true;
            }
            if (Sled != null)
            {
                position = Sled.Dragging ? (Sled.Passenger ? FieldSled.Gate : CampRest) : Sled.Position;
                label = Sled.Dragging ? (Sled.Passenger ? "СТАРТ СПУСКА" : "МИРАЕТОВ") : "САНИ";
                return true;
            }
            position = Vector3.zero;
            label = "";
            return false;
        }

        public void FinishSled()
        {
            if (Sled != null) return;
            Sled = new GameObject("Сани, собранные на верстаке").AddComponent<FieldSled>();
            Sled.Begin(art,site.Player.transform);
            Say("Сани на снегу. Подтащите их к Мираетову у лагеря.",6);
        }

        bool FacingFlashlight()
        {
            Vector3 delta = Flashlight-site.Player.transform.position;
            delta.y = 0;
            return Vector3.Dot(site.Player.transform.forward,delta.normalized) > .18f;
        }

        bool ReadyPassenger() => crewInCamp && (survivor.position-Sled.Position).sqrMagnitude < 24;
        bool Near(Vector3 target,float radius)
            => Vector2.Distance(new Vector2(site.Player.transform.position.x,site.Player.transform.position.z),
                new Vector2(target.x,target.z)) <= radius;

        void UpdateCrew(float dt)
        {
            if (!spoke || !SignalSent || crewInCamp || Sled != null && Sled.Passenger) return;
            var point = survivor.position;
            Vector3 route = crewWaypoint switch
            {
                0 => new Vector3(-15.6f,.07f,13.8f),
                1 => new Vector3(-12.6f,.07f,5.8f),
                2 => new Vector3(-10.4f,.07f,-4.6f),
                _ => CampRest
            };
            Vector3 step = Vector3.MoveTowards(point,route,dt*2.55f);
            var motion = Vector3.ProjectOnPlane(step-point,Vector3.up);
            if (motion.sqrMagnitude > .000001f)
                survivor.rotation = Quaternion.Slerp(survivor.rotation,Quaternion.LookRotation(motion),dt*7);
            footCycle += dt*9;
            survivor.position = new Vector3(step.x,.06f+Mathf.Abs(Mathf.Sin(footCycle))*.065f,step.z);
            if (crewWaypoint < 3 && (step-route).sqrMagnitude < .12f) crewWaypoint++;
            crewInCamp = crewWaypoint == 3 && (step-CampRest).sqrMagnitude < .30f;
            if (crewInCamp && survivedStorm) Say("Мираетов: «Я добрался до костра. Дальше мне нужны сани».",5);
        }

        void Recover(bool creature)
        {
            safeUntil = Time.time+6;
            site.Player.ReturnTo(litOnce ? Fire+new Vector3(0,.10f,-2) : CrashSite.Spawn);
            Warmth = .72f;
            Sled?.Recover();
            stalker?.Repel();
            Say(creature ? "Существо отбросило вас к лагерю." : "От холода темнеет в глазах. Вы пришли в себя в лагере.",5);
        }

        public void Say(string message,float duration=3.2f)
        {
            subtitle = message;
            subtitleEnd = Time.time+duration;
        }
    }
}

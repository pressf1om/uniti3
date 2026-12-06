using System;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LastDescent
{
    public sealed class CrashSite : MonoBehaviour
    {
        public static readonly Vector3 Spawn = new(0,.09f,-13);
        public static readonly Vector3 Bench = new(8,.62f,-1);
        static readonly Vector3[] StartParts =
        {
            new(-4.9f,.28f,-2.5f), new(-7.6f,.15f,4.4f),
            new (2.3f,.21f,9.7f), new(6.8f,.28f,5.1f)
        };
        static readonly Vector3[] VrParts =
        {
            new(5.8f,.35f,-1.4f), new(6.2f,.30f,1.05f),
            new(9.85f,.30f,1.25f), new(10.2f,.33f,-1.7f)
        };

        static readonly Vector3[] FieldParts =
        {
            new(-5.9f,.14f,-5.85f), new(-21.7f,.08f,24.4f),
            new(7.8f,.08f,18.3f), new(-10.35f,.24f,13.0f)
        };
        static readonly string[] FieldNames = { "сломанные доски", "погнутый левый полоз", "погнутый правый полоз", "оборванная стропа" };
        public RescueMission Survival { get; private set; }
        public Camera View { get; private set; }
        public Walker Player { get; private set; }
        public SledPart Held { get; private set; }
        public SledPart Focus { get; private set; }
        public string Hint { get; private set; } = "";
        public string Toast { get; private set; } = "";
        public string NetworkStatus => network?.Status;
        public string VrStatus => vr?.Status;
        public bool IsVR => vr != null;
        public bool HeadsetActive => vr != null && vr.Active;
        public int Installed { get; private set; }
        public Vector3 Objective { get; private set; }
        public string ObjectiveLabel { get; private set; }
        public bool Complete => Installed == Expedition.Complete;

        readonly SledPart[] parts = new SledPart[4];
        readonly GameObject[] mounted = new GameObject[4];
        readonly GameObject[] partnerCargo = new GameObject[4];
        SetDesign art;
        CrashNetwork network;
        VrHands vr;
        AudioSource wind;
        AudioSource effects;
        TextMesh workshopSign;
        Transform display;
        Transform partner;
        Vector3 partnerPosition;
        Quaternion partnerRotation;
        float toastEnd;
        bool nearBench;
        int reserved;
        int pending = -1;
        bool fitting;
        float pendingUntil;

        public void Build(Camera camera, SetDesign design, bool workshop)
        {
            art = design;
            View = camera;
            bool solo = !workshop && Expedition.Mode == ExpeditionMode.Solo;
            if (solo) Survival = gameObject.AddComponent<RescueMission>();
            art.Light(camera,night:solo,blackOut:solo);
            art.Ridge();
            art.Box("Снежное плато",new Vector3(0,-.52f,1),solo ? new Vector3(91,1,88) : new Vector3(55,1,55),
                solo ? art.SnowGround : art.Snow,null,true);
            art.Wreck(solo ? new Vector3(-5,0,7.1f) : new Vector3(-3,0,4));
            var random = new System.Random(98);
            for (int i = 0; i < 95; i++)
            {
                float a = i*Mathf.PI*2/95;
                float r = (solo ? 42 : 23) + random.Next(10);
                var pos = new Vector3(Mathf.Cos(a)*r,-.65f,Mathf.Sin(a)*r);
                float scale = 1.3f + (float)random.NextDouble()*3;
                art.Rock("Край плато",pos,new Vector3(scale,scale*.85f,scale),i%4 == 0 ? art.Shade : art.Slate,i*29,true);
                if (i % 3 == 0) art.Rock("Снежная шапка",pos+Vector3.up*scale*.37f,new Vector3(scale*.73f,scale*.58f,scale*.7f),art.Snow,i*29);
            }
            for (int i = 0; i < 28; i++)
            {
                float x = (float)random.NextDouble()*30-15;
                float z = (float)random.NextDouble()*23-8;
                if (Mathf.Abs(x) < 2 || Vector3.Distance(new Vector3(x,0,z),Bench) < 3) continue;
                art.Rock("Мелкие обломки",new Vector3(x,-.04f,z),new Vector3(.28f,.26f,.29f),art.Ice,i*35);
            }
            art.Crate(new Vector3(-6.7f,0,-5),-16);
            art.Crate(solo ? new Vector3(3.3f,0,7.3f) : new Vector3(4.7f,0,5.4f),14,true);
            art.Crate(solo ? new Vector3(16.4f,0,6.5f) : new Vector3(8.5f,0,5.7f),-25);
            art.Crate(new Vector3(-8.7f,0,2.5f),37);
            art.Flag(new Vector3(6.7f,0,-2.3f),-9,true);
            art.Flag(new Vector3(9.4f,0,-2.3f),-9,true);
            art.Flag(new Vector3(0,0,-8),39);
            MakeBench();
            MakeParts(workshop);
            Vector3 start = workshop ? new Vector3(8,.09f,-4.6f) : Spawn;
            Player = new GameObject("Контроллер экспедиции").AddComponent<Walker>();
            Player.Setup(camera,start,workshop ? 0 : 5);
            if (Survival != null) Survival.Build(this,art);
            if (workshop)
            {
                vr = new GameObject("XR Origin · мастерская").AddComponent<VrHands>();
                vr.Begin(camera,art,start);
                MakeVrSign(art);
            }
            ExpeditionVisuals.Snow(art,camera.transform,false);
            wind = ExpeditionVisuals.Wind(gameObject);
            effects = gameObject.AddComponent<AudioSource>();
            MakeDrone();
            if (Survival != null) Survival.StartThreat();
            if (!workshop && Expedition.Mode is ExpeditionMode.Host or ExpeditionMode.Guest)
            {
                network = gameObject.AddComponent<CrashNetwork>();
                network.OnCamp = ApplyCamp;
                network.OnPartner = ApplyPartner;
                network.OnPartnerLeft = () => { if (partner != null) partner.gameObject.SetActive(false); };
                network.Open(Expedition.Mode == ExpeditionMode.Host,Expedition.Address);
            }
        }

        void MakeVrSign(SetDesign design)
        {
            var text = new GameObject("Инструкция XR").AddComponent<TextMesh>();
            workshopSign = text;
            text.transform.SetPositionAndRotation(new Vector3(8,1.28f,1.05f),Quaternion.identity);
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontSize = 52;
            text.characterSize = .032f;
            text.color = SetDesign.Hex("19343E");
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.text = "МАСТЕРСКАЯ  /  0 из 4\nКурок · взять или установить\nХват · отпустить";
            var rig = design.Box("Стойка мастерской",new Vector3(8,1.2f,1.14f),new Vector3(2.6f,1.24f,.08f),design.White);
            rig.transform.rotation = Quaternion.identity;
        }

        void MakeBench()
        {
            var root = new GameObject("Сборочный стол").transform;
            root.position = Bench;
            ImportedModels.Place("Верстак","Survival/workbench",Bench-Vector3.up*.61f,Quaternion.identity,
                new Vector3(2.22f,.63f,2.76f),null,ImportedModels.Textured("Survival/Textures/colormap",.16f));
            var surface = root.gameObject.AddComponent<BoxCollider>();
            surface.center = new Vector3(0,-.04f,0);
            surface.size = new Vector3(2.22f,.15f,2.76f);
            art.Box("Разметка",new Vector3(0,.025f,0),new Vector3(1.71f,.02f,2.55f),art.Glass,root);
            for (int sign = -1; sign <= 1; sign += 2)
            {

                art.Box("Монтажная направляющая",new Vector3(sign*.67f,.075f,0),new Vector3(.035f,.055f,2.51f),art.Yellow,root);
            }
            display = new GameObject("Сборка саней").transform;
            display.SetParent(root,false);
            display.localPosition = new Vector3(0,.04f,0);
            for (int i = 0; i < mounted.Length; i++)
            {
                var part = (SledPartKind)i;
                mounted[i] = Survival != null
                    ? ExpeditionVisuals.FieldPiece(art,part,display,ExpeditionVisuals.Mount(part))
                    : ExpeditionVisuals.Part(art,part,display,ExpeditionVisuals.Mount(part));
                mounted[i].SetActive(false);
            }
            var beacon = art.Box("Сигнал готовности", new Vector3(1.08f,.04f,-1.18f),new Vector3(.2f,.17f,.22f),art.Yellow,root);
            var animator = beacon.AddComponent<Animator>();
            animator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("BenchBeacon");
        }

        void MakeParts(bool workshop)
        {
            var random = new System.Random(Expedition.Seed);
            for (int i = 0; i < parts.Length; i++)
            {
                var kind = (SledPartKind)i;
                Vector3 point = workshop ? VrParts[i]
                    : (Survival != null ? FieldParts[i] : StartParts[i]) + new Vector3((float)random.NextDouble()-.5f,0,(float)random.NextDouble()-.5f)*1.38f;
                if (Survival == null)
                    art.Box("Сигнальная подложка",point-Vector3.up*(point.y-.015f),new Vector3(1.38f,.028f,1.24f),art.Red);
                var obj = Survival != null ? ExpeditionVisuals.FieldMaterial(art,kind,point) : ExpeditionVisuals.Part(art,kind,null,point);
                var part = obj.AddComponent<SledPart>();
                part.Configure(kind,point,Survival != null ? FieldNames[i] : null,Survival != null && i is 1 or 2);
                part.ResetToOrigin();
                parts[i] = part;
            }
        }

        void MakeDrone()
        {
            var nav = new GameObject("Навигация дрона").AddComponent<NavMeshSurface>();
            nav.collectObjects = CollectObjects.Volume;
            nav.center = Vector3.zero;
            nav.size = Survival == null ? new Vector3(35,5,34) : new Vector3(83,5,80);
            nav.layerMask = Physics.DefaultRaycastLayers;
            nav.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            nav.BuildNavMesh();
            var drone = new GameObject("Дрон метеостанции").AddComponent<SurveyDrone>();
            drone.transform.position = new Vector3(3,0,-8);
            drone.Begin(art,new Vector3[] {new(9,0,-6),new(11,0,6),new(2,0,12),new(-11,0,3),new(-8,0,-8)});
        }

        public void Step(bool allowInput)
        {
            wind.volume = Expedition.Volume*.55f;
            if (Time.unscaledTime > toastEnd) Toast = "";
            if (pending >= 0 && Time.unscaledTime > pendingUntil) pending = -1;
            if (vr != null) vr.Track(allowInput);
            if (allowInput && !HeadsetActive) Player.Walk();
            if (allowInput && vr != null && vr.ExitPressed)
            {
                SceneManager.LoadScene("Menu");
                return;
            }
            if (allowInput && Survival != null && Held != null && Keyboard.current != null)
            {
                int rotate = (Keyboard.current.xKey.isPressed ? 1 : 0)-(Keyboard.current.zKey.isPressed ? 1 : 0);
                Held.transform.Rotate(0,rotate*114*Time.deltaTime,0,Space.Self);
            }
            Transform hand = HeadsetActive ? vr.Hand : View.transform;
            if (network != null) network.SharePose(Player.transform,Held);
            if (partner != null && partner.gameObject.activeSelf)
            {
                partner.position = Vector3.Lerp(partner.position,partnerPosition,Time.deltaTime*12);
                partner.rotation = Quaternion.Slerp(partner.rotation,partnerRotation,Time.deltaTime*12);
            }
            foreach (var part in parts)
                if (part.gameObject.activeSelf && part != Held && part.transform.position.y < -.9f)
                    part.ResetToOrigin();

            // The desktop uses a short sight ray. XR uses the tracked pointing controller.
            Focus = Physics.Raycast(hand.position,hand.forward,out RaycastHit hit,HeadsetActive ? 3.7f : 3.05f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                ? hit.collider.GetComponentInParent<SledPart>() : null;
            Vector3 position = HeadsetActive ? vr.HeadPosition : Player.transform.position;
            nearBench = Vector2.Distance(new Vector2(position.x,position.z),new Vector2(Bench.x,Bench.z)) < 2.72f;
            UpdateHint(position);
            bool crafting = Survival != null && Held != null && nearBench && Survival.AssemblyAllowed
                && CanFitHeld() && Keyboard.current?.eKey.isPressed == true;
            Survival?.Step(allowInput,crafting);
            if (!allowInput) return;
            if (crafting) Survival.AdvanceCraft(Held);
            if (Survival != null && Survival.AssemblyAllowed && Held == null && Focus != null && Focus.Buried)
                Survival.Dig(Focus,Keyboard.current?.eKey.isPressed == true);
            else Survival?.Dig(null,false);
            bool use = HeadsetActive ? vr.UsePressed : Keyboard.current?.eKey.wasPressedThisFrame == true;
            bool drop = HeadsetActive ? vr.DropPressed : Keyboard.current?.qKey.wasPressedThisFrame == true;
            if (use) Use(hand);
            if (drop && Held != null && network == null)
            {
                var part = Held;
                Held = null;
                part.Release(hand.position+hand.forward*.8f,hand.forward*1.9f);
            }
        }

        void UpdateHint(Vector3 position)
        {
            Objective = Bench + Vector3.up*.55f;
            ObjectiveLabel = Complete ? (IsVR ? "ГОТОВО" : "НА СКЛОН") : "СБОРКА";
            Hint = "";
            if (Survival != null)
            {
                Hint = Survival.Hint();
                if (Held != null && nearBench)
                    Hint = !Survival.AssemblyAllowed ? "Сначала помогите Мираетову"
                        : CanFitHeld() ? Survival.CraftPrompt(Held) : "Начните с рамы. Q · отпустить";
                else if (Survival.AssemblyAllowed && Held == null && Focus != null)
                    Hint = (Focus.Buried ? "Держите E · откопать " : "E · взять ")+Focus.Label;
                if (Survival.Goal(out Vector3 goal,out string label))
                {
                    Objective = goal + Vector3.up*.55f;
                    ObjectiveLabel = label;
                    return;
                }
            }
            else if (Held != null && nearBench)
                Hint = (HeadsetActive ? "Курок" : "E")+"  ·  установить "+Held.Label;
            else if (Complete && nearBench)
                Hint = IsVR ? "Сани собраны" : "E  ·  выйти на склон";
            else if (Held == null && Focus != null)
                Hint = (HeadsetActive ? "Курок" : "E")+"  ·  взять "+Focus.Label;
            if (Held != null || Complete) return;
            float best = float.MaxValue;
            foreach (var part in parts)
            {
                if (!part.gameObject.activeSelf) continue;
                float distance = (position-part.transform.position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                Objective = part.transform.position+Vector3.up*.49f;
                ObjectiveLabel = part.Label.ToUpperInvariant();
            }
        }

        void Use(Transform hand)
        {
            if (pending >= 0 || network != null && !network.Ready) return;
            if (Held != null)
            {
                if (nearBench && Survival == null) Held.Fit(this);
                return;
            }
            if (Survival != null && Survival.AssemblyAllowed && Focus != null)
            {
                if (!Focus.Buried) Hold(Focus,hand);
                return;
            }
            if (Survival != null && Survival.Interact()) return;
            if (Complete && nearBench && !IsVR && Survival == null)
            {
                Expedition.Installed = Installed;
                SceneManager.LoadScene("Descent");
                return;
            }
            if (Focus == null || Focus.Buried || Survival != null && !Survival.AssemblyAllowed) return;
            if (network == null) Hold(Focus,hand);
            else Send(Focus.Kind,false);
        }

        void Hold(SledPart part, Transform hand)
        {
            Held = part;
            part.gameObject.SetActive(true);
            part.Hold(hand,HeadsetActive);
        }

        bool CanFitHeld() => Held != null && (Held.Kind == SledPartKind.Frame || (Installed & 1) != 0);

        public bool Install(SledPart part)
        {
            if (part != Held) return false;
            if (network != null)
            {
                Send(part.Kind,true);
                return true;
            }
            int mask = Installed | 1 << (int)part.Kind;
            FinishPart(part);
            RenderState(mask,0);
            if (Complete && Survival != null)
            {
                display.gameObject.SetActive(false);
                Survival.FinishSled();
            }
            return true;
        }

        void Send(SledPartKind kind, bool install)
        {
            pending = (int)kind;
            fitting = install;
            pendingUntil = Time.unscaledTime + 8;
            network.Request(kind,install);
        }

        void ApplyCamp(CampPacket message)
        {
            int old = Installed;
            if (message.ReplyPart >= 0 && message.ReplyPart == pending)
            {
                var part = parts[pending];
                pending = -1;
                if (!message.Accepted) Notify("Напарник уже взял эту деталь");
                else if (fitting) FinishPart(part);
                else Hold(part,View.transform);
            }
            RenderState(message.Installed,message.Reserved);
            if (message.Installed != old && Held == null && Toast == "")
                Notify(Complete ? "Сани готовы" : "Напарник установил деталь");
        }

        void FinishPart(SledPart part)
        {
            Held = null;
            part.transform.SetParent(null);
            part.gameObject.SetActive(false);
            Notify("Установлено: "+part.Label);
        }

        void RenderState(int mask, int taken)
        {
            if (mask != Installed)
                ExpeditionVisuals.Chime(effects,mask == Expedition.Complete);
            Installed = mask;
            if (mask == Expedition.Complete && IsVR)
            {
                workshopSign.text = "САНИ ГОТОВЫ  /  4 из 4\nКнопка меню слева · выход";
                Notify("Сани готовы · мастерская завершена");
            }
            if (IsVR && mask != Expedition.Complete)
            {
                int count = 0;
                for (int i=0;i<parts.Length;i++) if ((mask & 1 << i) != 0) count++;
                workshopSign.text = "МАСТЕРСКАЯ  /  "+count+" из 4\nКурок · взять или установить\nХват · отпустить";
            }
            int previouslyReserved = reserved;
            reserved = taken;
            for (int i = 0; i < parts.Length; i++)
            {
                bool done = (mask & 1 << i) != 0;
                bool busy = (reserved & 1 << i) != 0;
                mounted[i].SetActive(done);
                if (parts[i] == Held) continue;
                if (!done && !busy && (previouslyReserved & 1 << i) != 0) parts[i].ResetToOrigin();
                parts[i].gameObject.SetActive(!done && !busy);
            }
        }

        void Notify(string text)
        {
            Toast = text;
            toastEnd = Time.unscaledTime + 2.6f;
        }

        void ApplyPartner(PartnerPacket packet)
        {
            if (partner == null)
            {
                partner = new GameObject("Напарник").transform;
                partner.position = packet.Position;
                art.Box("Куртка",new Vector3(0,1,0),new Vector3(.52f,.72f,.32f),art.Orange,partner);
                art.Box("Капюшон",new Vector3(0,1.53f,0),new Vector3(.34f,.37f,.34f),art.Orange,partner);
                art.Box("Очки",new Vector3(0,1.55f,.17f),new Vector3(.31f,.13f,.09f),art.Deep,partner);
                art.Box("Штанины",new Vector3(0,.38f,0),new Vector3(.42f,.61f,.23f),art.Deep,partner);
                for (int i = 0; i < partnerCargo.Length; i++)
                    partnerCargo[i] = ExpeditionVisuals.Part(art,(SledPartKind)i,partner,new Vector3(.37f,1.1f,.64f));
            }
            partner.gameObject.SetActive(true);
            partnerPosition = packet.Position;
            partnerRotation = Quaternion.Euler(0,packet.Yaw,0);
            for (int i = 0; i < partnerCargo.Length; i++) partnerCargo[i].SetActive(packet.Carrying == i);
        }
    }
}

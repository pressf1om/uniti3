#if LAST_DESCENT_SMOKE
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace LastDescent
{
    sealed class PlaythroughVerification : MonoBehaviour
    {
        const string Folder = "/tmp/lastdescent-v2-verification";
        string mode;
        bool failed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfRequested()
        {
            string mode = Array.Find(Environment.GetCommandLineArgs(),a => a.StartsWith("-verify-"));
            if (mode == null || FindAnyObjectByType<PlaythroughVerification>() != null) return;
            var runner = new GameObject("CONTINUOUS PLAYTHROUGH").AddComponent<PlaythroughVerification>();
            runner.mode = mode;
            DontDestroyOnLoad(runner);
        }

        IEnumerator Start()
        {
            Application.logMessageReceived += OnLog;
            Directory.CreateDirectory(Folder);
            float start = Time.realtimeSinceStartup;
            if (mode == "-verify-solo") yield return Solo();
            else if (mode == "-verify-late") yield return Ending();
            else if (mode == "-verify-vision") yield return VisionReveal();
            else yield return Cooperative(mode == "-verify-host");
            Debug.Log("PLAYTHROUGH VERIFIED "+mode+" "+(Time.realtimeSinceStartup-start));
            Application.Quit(failed ? 1 : 0);
        }

        void OnLog(string message,string stack,LogType kind)
        {
            if (kind is not (LogType.Error or LogType.Exception or LogType.Assert)) return;
            failed = true;
            if (kind is LogType.Exception or LogType.Assert) Application.Quit(1);
        }

        IEnumerator Solo()
        {
            yield return new WaitForSeconds(.7f);
            yield return Capture("menu");
            Expedition.Begin(ExpeditionMode.Solo,"");
            yield return Await(() => SceneManager.GetActiveScene().name == "Flight","flight scene loads",8);
            var game = FindAnyObjectByType<LastDescentGame>();
            yield return Capture("flight");
            yield return Await(() => game.Flight.AtLanding,"plane crosses the pass",18);
            Require(game.Flight.InCorridor,"plane entered landing corridor");
            game.Flight.Fly(Vector2.zero,true);
            Require(game.Flight.Landed && !game.Flight.HardLanding,"player makes emergency landing");
            yield return Await(() => SceneManager.GetActiveScene().name == "Crash","landing transitions to night",8);
            var site = FindAnyObjectByType<CrashSite>();
            var mission = site.Survival;
            yield return new WaitForSeconds(1.75f);
            Require(!mission.LampOn,"flashlight begins on the ground");
            yield return Capture("night");
            MoveWalker(site,CrashSite.Spawn,RescueMission.Flashlight);
            Use(site);
            Require(mission.HasFlashlight && mission.LampOn,"turn, retrieve flashlight, and illuminate wreck");
            yield return Capture("crash-site");

            var wood = new Vector3(3.7f,0,-10.7f);
            MoveWalker(site,wood+Vector3.back*.35f,wood);
            Use(site);
            Require(mission.Fuel == 1,"collected wood");
            MoveWalker(site,RescueMission.Fire+Vector3.back*.9f,RescueMission.Fire);
            Use(site);
            Require(mission.FireLit && mission.Fuel == 0,"lit campfire from gathered wood");
            MoveWalker(site,RescueMission.Shelter+Vector3.back,RescueMission.Shelter+Vector3.up);
            Use(site);
            Require(mission.FlaresAvailable && mission.Flares == 40,"found flare gun in the fuselage");
            typeof(RescueMission).GetMethod("SignalFlare",BindingFlags.Instance|BindingFlags.NonPublic)?.Invoke(mission,null);
            Require(mission.Flares == 39,"flare uses one charge");
            MoveWalker(site,RescueMission.Crew+Vector3.back*.7f,RescueMission.Crew+Vector3.up);
            Use(site);
            MoveWalker(site,RescueMission.Radio+Vector3.back*.8f,RescueMission.Radio+Vector3.up);
            Use(site);
            Require(mission.RadioOpen,"interacted with radio");
            mission.Tune(1);
            Require(mission.SignalSteps == 0,"radio resets an incorrect sequence");
            mission.Tune(2);
            mission.Tune(1);
            mission.Tune(3);
            Require(mission.SignalSent,"correct radio code sends distress message");
            yield return Capture("radio");

            MoveWalker(site,RescueMission.BarricadeSupplies+Vector3.back*.75f,RescueMission.BarricadeSupplies);
            Use(site);
            MoveWalker(site,RescueMission.Shelter+Vector3.back*2.48f,RescueMission.Shelter);
            Use(site);
            MoveWalker(site,RescueMission.Shelter+Vector3.back*.74f,RescueMission.Shelter+Vector3.forward);
            yield return Capture("shelter");
            Time.timeScale = 2;
            yield return Await(() => mission.AssemblyAllowed,"storm passed in reinforced fuselage",8);
            Time.timeScale = 1;
            var parts = FindObjectsByType<SledPart>(FindObjectsSortMode.None);
            Require(parts.Length == 4,"four scavenged materials generated");
            Array.Sort(parts,(a,b) => a.Kind.CompareTo(b.Kind));
            var keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            foreach (var part in parts)
            {
                MoveWalker(site,part.transform.position + new Vector3(.79f,0,-1.06f),part.transform.position);
                Require(site.Focus == part,"found "+part.Label);
                if (part.Buried)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                    yield return Await(() => !part.Buried,"held E while digging",2);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                    Require(!part.Buried,"dug out "+part.Label);
                    MoveWalker(site,part.transform.position + new Vector3(.79f,0,-1.06f),part.transform.position);
                }
                Use(site);
                Require(site.Held == part,"picked up "+part.Label);
                MoveWalker(site,CrashSite.Bench+new Vector3(0,0,-2.1f),CrashSite.Bench);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                yield return Await(() => site.Held == null,"held E at the workbench",3);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Require(site.Held == null,"worked material on the bench: "+part.Label);
            }
            Require(site.Complete && mission.Sled != null,"assembled a physical field sled");
            var sled = mission.Sled;
            typeof(RescueMission).GetField("safeUntil",BindingFlags.NonPublic|BindingFlags.Instance)?.SetValue(mission,Time.time+70f);
            MoveWalker(site,sled.Position+Vector3.back*2,sled.Position+Vector3.up*.2f);
            yield return Capture("assembled");
            MoveWalker(site,sled.Position+Vector3.back*2,sled.Position+Vector3.up*.2f);
            Use(site);
            Require(sled.Dragging,"attached pull rope "+sled.Position+" / "+site.Player.transform.position+" / "+site.Hint);
            Time.timeScale = 2.5f;
            yield return WalkTo(site,keyboard,new Vector3(11.3f,0,-4.9f));
            yield return WalkTo(site,keyboard,new Vector3(6.2f,0,-4.9f));
            yield return Await(() => Vector3.Distance(sled.Position,new Vector3(6.1f,0,-3.6f)) < 4.8f,
                "sled can be dragged to camp",8);
            Use(site);
            Use(site);
            Require(sled.Passenger,"loaded Mirayetov on the sled");
            Use(site);
            Require(sled.Dragging,"started dragging loaded sled");
            Require(mission.Goal(out var exit,out var label) && exit == RescueMission.PastWorkbench && label == "ДО СПУСКА",
                "exit remains the navigation target when hauling loaded sled");
            var stalker = FindAnyObjectByType<SnowStalker>();
            var atLoading = site.Player.transform.position;
            site.Player.AimAt(atLoading+Vector3.forward*5+Vector3.up*1.66f);
            stalker.Appear(atLoading+Vector3.back*1.4f);
            stalker.Step(site.Player.transform,site.View,false,false,Vector3.zero,true);
            Require(stalker.Caught(site.Player.transform),"creature reaches player while hauling");
            typeof(RescueMission).GetField("safeUntil",BindingFlags.NonPublic|BindingFlags.Instance)?.SetValue(mission,0f);
            mission.Step(true,false);
            Require(site.Player.transform.position == atLoading && sled.Dragging && sled.Passenger,
                "attack leaves walker and sled progress in place");
            stalker.Appear(atLoading+Vector3.back*3);
            stalker.Step(site.Player.transform,site.View,false,false,Vector3.zero,true);
            Require(stalker.Hunting,"creature hunts from behind");
            typeof(RescueMission).GetMethod("SignalFlare",BindingFlags.Instance|BindingFlags.NonPublic)?.Invoke(mission,null);
            Require(!stalker.Hunting && mission.Flares == 39,"close flare repels a creature behind the player");
            yield return Capture("sled-distance");
            yield return WalkTo(site,keyboard,RescueMission.PastWorkbench,.25f);
            Require(mission.Goal(out exit,out label) && exit == FieldSled.Gate, "exit arrow points past the workbench toward the descent");
            yield return WalkTo(site,keyboard,new Vector3(12,0,5.2f));
            yield return WalkTo(site,keyboard,FieldSled.Gate);
            InputSystem.RemoveDevice(keyboard);
            Time.timeScale = 1;
            yield return Await(() => SceneManager.GetActiveScene().name == "Descent","reaching the exit starts descent without E",10);
            game = FindAnyObjectByType<LastDescentGame>();
            var run = game.Descent;
            Require(Expedition.RescuingCrew && run.Field && Expedition.LaunchSpeed > 0,"passenger and launch speed transfer");
            yield return Capture("descent");
            game.enabled = false;
            float expires = Time.realtimeSinceStartup+42;
            bool capturedChase = false;
            while (!run.Finished && !run.Crashed && Time.realtimeSinceStartup < expires)
            {
                run.Drive(true,run.Distance < 10 ? 1 : 0,false,true);
                if (run.AvalancheActive && !capturedChase)
                {
                    capturedChase = true;
                    yield return Capture("avalanche");
                }
                yield return null;
            }
            Require(run.Finished && !run.Crashed && run.AvalancheActive && run.LitMarks > 7,"survived avalanche and passed glowing signs");
            yield return Capture("arrival");
            yield return Ending();
        }

        IEnumerator VisionReveal()
        {
            Expedition.Mode=ExpeditionMode.Solo;
            Expedition.Seed=321;
            SceneManager.LoadScene("Crash");
            yield return Await(() => SceneManager.GetActiveScene().name=="Crash","night scene loaded for vision verification",8);
            var site=FindAnyObjectByType<CrashSite>();
            var mission=site.Survival;
            MoveWalker(site,CrashSite.Spawn,RescueMission.Flashlight);
            Use(site);
            Require(mission.HasFlashlight,"picked up light before inspecting vision");
            MoveWalker(site,new Vector3(-2,0,-5),new Vector3(-5,1,1));
            yield return new WaitForSeconds(1.6f);
            typeof(RescueMission).GetMethod("BeginVision",BindingFlags.Instance|BindingFlags.NonPublic)?.Invoke(mission,null);
            yield return new WaitForSeconds(1.9f);
            float earlyPhase=mission.VisionReveal,earlyBrightness=mission.Vision;
            Require(earlyPhase>.04f && earlyPhase<.5f && earlyBrightness<.42f,"faint outer seals appear first");
            yield return Capture("vision-early");
            yield return new WaitForSeconds(3.1f);
            Require(mission.VisionReveal>.9f && mission.Vision>earlyBrightness+.45f,"runes and bright inner seal emerge gradually");
            yield return Capture("vision-peak");
            yield return Await(() => mission.Vision<.02f,"the vision dissipates",5);
        }

        IEnumerator Ending()
        {
            var game=FindAnyObjectByType<LastDescentGame>();
            game.EnterLaboratory();
            yield return Await(() => SceneManager.GetActiveScene().name=="Laboratory","entered laboratory under station",10);
            var lab=FindAnyObjectByType<BlackSite>();
            lab.Player.ReturnTo(BlackSite.Supply+new Vector3(0,.08f,-1.92f));
            lab.Player.AimAt(BlackSite.Supply+Vector3.up);
            Require(lab.Use()&&lab.Armed,"picked up weapon");
            Require(lab.Fire()&&lab.Rounds==31,"automatic weapon consumes a round");
            yield return Capture("laboratory");
            lab.Player.ReturnTo(BlackSite.Archive+new Vector3(0,.08f,-1.55f));
            Require(lab.Use()&&lab.FoundEvidence&&lab.Use()&&lab.ReadEvidence,"collected and read the N-01 records");
            yield return Capture("archive");
            lab.Player.ReturnTo(BlackSite.Power+new Vector3(0,.08f,-1.49f));
            int beforeApproach=FindObjectsByType<LabSubject>(FindObjectsSortMode.None).Length;
            Require(lab.Use(),"started repair at the power console");
            yield return Await(() => lab.Repaired,"repaired helicopter power",7);
            Require(BlackSite.Helicopter.z == 47 && FindObjectsByType<LabSubject>(FindObjectsSortMode.None).Length >= beforeApproach+2,
                "extended final ground approach activates two last crawlers");
            lab.Player.ReturnTo(BlackSite.Helicopter+new Vector3(0,.08f,-3.05f));
            Require(lab.Use(),"boarded helicopter with the evidence");
            yield return Await(() => SceneManager.GetActiveScene().name=="Evacuation","evacuation starts",10);
            game=FindAnyObjectByType<LastDescentGame>();
            var evac=game.Evacuation;
            Require(FindAnyObjectByType<CampaignFire>()==null && FindAnyObjectByType<NeedleCreature>()==null,
                "helicopter has no weapon or enemies on board");
            game.enabled=false;
            bool helicopterImage=false;
            float until=Time.realtimeSinceStartup+28;
            while (SceneManager.GetActiveScene().name=="Evacuation" && Time.realtimeSinceStartup<until)
            {
                evac.Fly(Vector2.up,Vector2.zero,true,false,evac.Escort);
                if (evac.Distance>60 && !helicopterImage)
                {
                    helicopterImage=true;
                    yield return Capture("evacuation");
                }
                yield return null;
            }
            Require(SceneManager.GetActiveScene().name=="Epilogue" && Expedition.Evidence,"escort contacted and evidence reaches Congress");
            var final=FindAnyObjectByType<CongressEpilogue>();
            final.Player.ReturnTo(new Vector3(0,.08f,1.11f));
            final.Player.AimAt(new Vector3(0,1.45f,5.8f));
            Require(final.Confirm(),"delivered documents to government representative");
            yield return new WaitForSeconds(1.25f);
            yield return Capture("congress");
            Require(final.Confirm(),"received award and entered the corridor");
            yield return new WaitForSeconds(1.2f);
            final.Player.ReturnTo(new Vector3(0,.08f,11.84f));
            yield return Capture("corridor");
            yield return Await(() => final.Ended,"corridor encounter cuts to black",5);

            Expedition.Begin(ExpeditionMode.VR,"",true);
            yield return new WaitForSeconds(.7f);
            var site = FindAnyObjectByType<CrashSite>();
            Require(site.IsVR && !site.HeadsetActive && site.VrStatus.StartsWith("Тренировка"),"desktop mode is explicitly identified");
            yield return Capture("workshop");
        }

        static IEnumerator Await(Func<bool> predicate,string caption,float seconds)
        {
            float deadline = Time.realtimeSinceStartup+seconds;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Require(predicate(),caption);
        }

        static IEnumerator WalkTo(CrashSite site,Keyboard keyboard,Vector3 target,float radius=.5f)
        {
            site.Player.AimAt(target+Vector3.up*1.66f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
            float deadline = Time.realtimeSinceStartup+10;
            string scene = SceneManager.GetActiveScene().name;
            while (SceneManager.GetActiveScene().name == scene && Time.realtimeSinceStartup < deadline)
            {
                Vector3 delta = target-site.Player.transform.position;
                delta.y = 0;
                if (delta.sqrMagnitude < radius*radius) break;
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            Require(Time.realtimeSinceStartup < deadline,"walked to "+target);
            yield return null;
        }

        static void MoveWalker(CrashSite site,Vector3 position,Vector3 target)
        {
            var controller = site.Player.GetComponent<CharacterController>();
            controller.enabled = false;
            site.Player.transform.position = new Vector3(position.x,.08f,position.z);
            controller.enabled = true;
            site.Player.AimAt(target);
            Physics.SyncTransforms();
            site.Step(false);
        }

        static void Use(CrashSite site)
            => typeof(CrashSite).GetMethod("Use",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(site,new object[]{site.View.transform});

        IEnumerator Cooperative(bool host)
        {
            yield return new WaitForSeconds(.4f);
            Expedition.Begin(host ? ExpeditionMode.Host : ExpeditionMode.Guest,"127.0.0.1");
            yield return new WaitForSeconds(.65f);
            var site = FindAnyObjectByType<CrashSite>();
            float expires = Time.realtimeSinceStartup+12;
            while (site.NetworkStatus != (host ? "Напарник подключён" : "Подключено · общая сборка"))
            {
                if (Time.realtimeSinceStartup >= expires)
                    throw new TimeoutException("KCP localhost: "+site.NetworkStatus);
                yield return null;
            }
            Debug.Log("PLAYTHROUGH OK KCP localhost connected");
            // One client sends a pickup and an installation. The host observes the shared state.
            if (!host)
            {
                var part = Array.Find(FindObjectsByType<SledPart>(FindObjectsSortMode.None),p => p.Kind == SledPartKind.Strap);
                MoveWalker(site,part.transform.position + new Vector3(.75f,0,-1),part.transform.position);
                Require(site.Focus == part,"guest found network part");
                Use(site);
                while (site.Held != part)
                {
                    if (Time.realtimeSinceStartup >= expires)
                        throw new TimeoutException("Host did not acknowledge guest pickup");
                    yield return null;
                }
                MoveWalker(site,CrashSite.Bench+new Vector3(0,0,-2.1f),CrashSite.Bench);
                Use(site);
            }
            while ((site.Installed & 8) == 0)
            {
                if (Time.realtimeSinceStartup >= expires)
                    throw new TimeoutException("Both players did not receive the installation");
                yield return null;
            }
            Debug.Log("PLAYTHROUGH OK shared installed state reached both players");
            yield return new WaitForSeconds(.4f);
        }

        static IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(Folder,name+".png"));
            yield return new WaitForSeconds(.24f);
        }

        static void Require(bool condition,string message)
        {
            if (!condition) throw new InvalidOperationException("PLAYTHROUGH FAILED "+message);
            Debug.Log("PLAYTHROUGH OK "+message);
        }
    }
}
#endif

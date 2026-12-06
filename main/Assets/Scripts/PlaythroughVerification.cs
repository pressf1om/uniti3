#if LAST_DESCENT_SMOKE
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace LastDescent
{
    sealed class PlaythroughVerification : MonoBehaviour
    {
        const string Folder = "/tmp/lastdescent-verification";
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
            yield return new WaitForSeconds(.8f);
            var game = FindAnyObjectByType<LastDescentGame>();
            var site = game.Crash;
            yield return Capture("plateau");
            var drone = FindAnyObjectByType<SurveyDrone>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            Vector3 playerPosition = site.Player.transform.position;
            yield return Tap(keyboard,Key.G);
            Require(site.DronePiloted && game.View.transform.parent != site.Player.transform,"G takes control of the survey drone");
            float altitude = site.DroneAltitude;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));
            yield return new WaitForSeconds(.4f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            Require(site.DroneAltitude > altitude+.5f,"drone ascends with Space");
            var pilot = site.Player.transform.Find("Пилот экспедиции");
            Require(pilot != null && pilot.gameObject.activeInHierarchy && pilot.GetComponentInChildren<Renderer>() != null,
                "the player has a visible model in drone view");
            var airframe = game.View.transform.parent;
            airframe.SetPositionAndRotation(playerPosition+new Vector3(0,3.8f,-7.8f),Quaternion.identity);
            yield return Capture("drone-pilot");
            Time.timeScale = 3;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));
            yield return WaitFor(() => site.DroneAltitude > 11,"drone climbs above the rocks at the plateau edge");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.LeftShift));
            yield return WaitFor(() => game.View.transform.position.z >= DescentRun.ScoutEntrance+32,
                "drone crosses the plateau edge into the real descent track");
            var course = GameObject.Find("Горный спуск").GetComponent<MeshCollider>();
            Require(course != null && course.bounds.max.z > DescentRun.ScoutEntrance+DescentRun.FinishDistance,
                "the full descent is present in the drone scene");
            yield return Capture("drone-slope");
            yield return WaitFor(() => game.View.transform.position.z >= DescentRun.ScoutEntrance+DescentRun.FinishDistance,
                "drone can reach the weather station");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            Time.timeScale = 1;
            yield return null;
            yield return Tap(keyboard,Key.G);
            Require(!site.DronePiloted && !pilot.gameObject.activeSelf && game.View.transform.parent == site.Player.transform
                && Vector3.Distance(site.Player.transform.position,playerPosition)<.1f,"G restores the player camera and position");
            Vector3 startingPosition = drone.transform.position;
            var parts = FindObjectsByType<SledPart>(FindObjectsSortMode.None);
            Require(parts.Length == 4,"four spawned parts");
            foreach (var part in parts)
            {
                MoveWalker(site,part.transform.position + new Vector3(.9f,0,-1.05f),part.transform.position);
                if (site.Focus != part)
                {
                    foreach (var ray in Physics.RaycastAll(site.View.transform.position,site.View.transform.forward,5))
                        Debug.Log("RAY "+ray.collider.name+" "+ray.distance);
                    Debug.Log("RAY FROM "+site.View.transform.position+" TO "+part.transform.position
                        +" FORWARD "+site.View.transform.forward+" BOUNDS "+part.GetComponent<Collider>().bounds);
                }
                Require(site.Focus == part,"desktop ray found "+part.Label);
                Use(site);
                Require(site.Held == part,"pickup "+part.Label);
                MoveWalker(site,CrashSite.Bench+new Vector3(0,0,-2.1f),CrashSite.Bench);
                Use(site);
                Require(site.Held == null,"installed "+part.Label);
            }
            Require(site.Complete,"all four parts installed");
            yield return new WaitForSeconds(1.35f);
            Require(Vector3.Distance(startingPosition,drone.transform.position) > .15f,"NavMesh drone moved");
            yield return Capture("assembled");
            Use(site);
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "Descent");
            game = FindAnyObjectByType<LastDescentGame>();
            Require(Expedition.Installed == Expedition.Complete,"assembly state transferred");
            var run = game.Descent;
            Require(DescentRun.FinishDistance == 420,"extended course is 420 metres");
            Require(!run.FirstPerson,"chase camera is selected at the start");
            yield return Capture("descent");
            yield return Tap(keyboard,Key.V);
            Require(run.FirstPerson && Mathf.Abs(game.View.transform.position.z-run.Distance)<.9f,
                "V switches to the rider camera during the run");
            yield return Capture("descent-first-person");
            yield return Tap(keyboard,Key.V);
            Require(!run.FirstPerson && run.Distance-game.View.transform.position.z>3,
                "V switches back to the chase camera during the run");
            InputSystem.RemoveDevice(keyboard);
            game.enabled = false;
            Time.timeScale = 2;
            float expires = Time.realtimeSinceStartup+45;
            bool reachedGorge = false;
            while (!run.Finished && !run.Crashed && Time.realtimeSinceStartup < expires)
            {
                run.Drive(true,run.Distance < 10 ? 1 : 0,false,true);
                if (!reachedGorge && run.Distance >= 323)
                {
                    reachedGorge = true;
                    run.ToggleCamera();
                    yield return Capture("descent-gorge");
                }
                yield return null;
            }
            Time.timeScale = 1;
            Require(reachedGorge && run.Finished && !run.Crashed,"completed the extended course through the gorge to the weather station");
            yield return Capture("arrival");
            Expedition.Begin(ExpeditionMode.VR,"");
            yield return new WaitForSeconds(.7f);
            site = FindAnyObjectByType<CrashSite>();
            Require(site.IsVR && !string.IsNullOrEmpty(site.VrStatus),"VR workshop desktop fallback");
            yield return Capture("workshop");
        }

        static IEnumerator Tap(Keyboard keyboard,Key key)
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
        }

        static void MoveWalker(CrashSite site,Vector3 position,Vector3 target)
        {
            var controller = site.Player.GetComponent<CharacterController>();
            controller.enabled = false;
            site.Player.transform.position = new Vector3(position.x,.08f,position.z);
            controller.enabled = true;
            site.View.transform.rotation = Quaternion.LookRotation(target-site.View.transform.position);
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
            if (host)
            {
                foreach (var kind in new[] { SledPartKind.Frame,SledPartKind.LeftRunner,SledPartKind.RightRunner })
                    yield return InstallNetworkPart(site,kind);
            }
            else
            {
                yield return WaitFor(() => (site.Installed & 7) == 7,"guest received the three parts installed by host");
                yield return InstallNetworkPart(site,SledPartKind.Strap);
            }
            yield return WaitFor(() => site.Complete,"full assembly state reaches both players");
            if (!host)
                yield return WaitFor(() => site.NetworkStatus.StartsWith("Связь завершена"),"guest keeps assembled sled after host leaves");
            MoveWalker(site,CrashSite.Bench+new Vector3(0,0,-2.1f),CrashSite.Bench);
            Use(site);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "Descent",
                host ? "host starts a descent first" : "guest starts descent after host leaves");
        }

        static IEnumerator InstallNetworkPart(CrashSite site,SledPartKind kind)
        {
            var part = Array.Find(FindObjectsByType<SledPart>(FindObjectsSortMode.None),p => p.Kind == kind);
            MoveWalker(site,part.transform.position+new Vector3(.75f,0,-1),part.transform.position);
            Require(site.Focus == part,"player found network part "+kind);
            Use(site);
            yield return WaitFor(() => site.Held == part,"pickup acknowledged by host "+kind);
            MoveWalker(site,CrashSite.Bench+new Vector3(0,0,-2.1f),CrashSite.Bench);
            Use(site);
            yield return WaitFor(() => (site.Installed & 1 << (int)kind) != 0,"installation acknowledged by host "+kind);
        }

        static IEnumerator WaitFor(Func<bool> condition,string message)
        {
            float expires = Time.realtimeSinceStartup+12;
            while (!condition() && Time.realtimeSinceStartup < expires) yield return null;
            Require(condition(),message);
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

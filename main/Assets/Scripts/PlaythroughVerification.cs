#if LAST_DESCENT_SMOKE
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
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
            yield return Capture("descent");
            game.enabled = false;
            float expires = Time.realtimeSinceStartup+40;
            while (!run.Finished && !run.Crashed && Time.realtimeSinceStartup < expires)
            {
                run.Drive(true,run.Distance < 10 ? 1 : 0,false,false);
                yield return null;
            }
            Require(run.Finished && !run.Crashed,"reached weather station");
            yield return Capture("arrival");
            Expedition.Begin(ExpeditionMode.VR,"");
            yield return new WaitForSeconds(.7f);
            site = FindAnyObjectByType<CrashSite>();
            Require(site.IsVR && !string.IsNullOrEmpty(site.VrStatus),"VR workshop desktop fallback");
            yield return Capture("workshop");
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

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LastDescent
{
    public sealed class LastDescentGame : MonoBehaviour
    {
        public bool Paused { get; private set; }
        public EmergencyFlight Flight { get; private set; }
        public CrashSite Crash { get; private set; }
        public DescentRun Descent { get; private set; }
        public BlackSite Laboratory { get; private set; }
        public EvacuationFlight Evacuation { get; private set; }
        public CongressEpilogue Epilogue { get; private set; }
        public Camera View { get; private set; }
        public bool Menu => Flight == null && Crash == null && Descent == null && Laboratory == null && Evacuation == null && Epilogue == null;
        public int MenuPage;
        public string Address = "127.0.0.1";
        Transform menuMotion;
        Quaternion menuFacing;
        AudioSource ambience;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Time.timeScale = 1;
            var viewObject = new GameObject("Камера экспедиции") { tag = "MainCamera" };
            View = viewObject.AddComponent<Camera>();
            viewObject.AddComponent<AudioListener>();
            View.fieldOfView = 68;
            View.nearClipPlane = .035f;
            var art = new SetDesign();
            switch (gameObject.scene.name)
            {
                case "Flight":
                    Flight = gameObject.AddComponent<EmergencyFlight>();
                    Flight.Build(View,art);
                    break;
                case "Crash":
                    Crash = gameObject.AddComponent<CrashSite>();
                    Crash.Build(View,art,false);
                    break;
                case "WorkshopVR":
                    Crash = gameObject.AddComponent<CrashSite>();
                    Crash.Build(View,art,true);
                    break;
                case "Descent":
                    if (Expedition.Installed != Expedition.Complete)
                    {
                        SceneManager.LoadScene("Menu");
                        return;
                    }
                    Descent = gameObject.AddComponent<DescentRun>();
                    Descent.Build(View,art);
                    break;
                case "Laboratory":
                    Laboratory=gameObject.AddComponent<BlackSite>();
                    Laboratory.Build(View,art);
                    break;
                case "Evacuation":
                    Evacuation=gameObject.AddComponent<EvacuationFlight>();
                    Evacuation.Build(View,art);
                    break;
                case "Epilogue":
                    Epilogue=gameObject.AddComponent<CongressEpilogue>();
                    Epilogue.Build(View,art);
                    break;
                default:
                    CreateTitleVista(art);
                    break;
            }
            gameObject.AddComponent<ExpeditionHud>().Game = this;
            SetCursor();
        }

        void CreateTitleVista(SetDesign art)
        {
            art.Light(View,night:true);
            art.Stars();
            SetDesign.Lamp("Огонь у обломков",new Vector3(6,2,0),"FFA46B",5,16);
            art.Ridge();
            art.Box("Снежное плато",new Vector3(0,-.5f,1),new Vector3(54,1,55),art.Snow);
            art.Wreck(new Vector3(6,0,4.4f));
            art.Crate(new Vector3(4.7f,0,-1.7f),-4);
            art.Crate(new Vector3(8.15f,0,1.5f),23);
            art.Flag(new Vector3(2.8f,0,1.2f),-5,true);
            art.Flag(new Vector3(10.4f,0,4.6f),23);
            for(int i=0;i<18;i++)
                art.Rock("Горный откос",new Vector3(-21+i*2.2f,-.15f,23+(i%4)*2),
                    new Vector3(3.1f,2.9f,i%2==0 ? 4 : 2),art.Shade,i*58);
            ExpeditionVisuals.Snow(art,View.transform,false);
            ambience = ExpeditionVisuals.Wind(gameObject);
            menuMotion = View.transform;
            menuMotion.SetPositionAndRotation(new Vector3(.9f,3.25f,-10.6f),Quaternion.Euler(2,-2,0));
            menuFacing = menuMotion.rotation;
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys?.escapeKey.wasPressedThisFrame == true)
            {
                if (Menu) MenuPage = 0;
                else if (Descent != null && (Descent.Finished || Descent.Crashed) || Epilogue?.Ended == true) Home();
                else Pause(!Paused);
            }
            if (Menu)
            {
                if (ambience != null) ambience.volume = Expedition.Volume*.42f;
                if (menuMotion != null)
                    menuMotion.rotation = menuFacing*Quaternion.Euler(Mathf.Sin(Time.time*.29f)*.48f,Mathf.Sin(Time.time*.22f)*1.25f,0);
                return;
            }
            if (Flight != null && !Paused) Flight.Fly(Controls.Move,keys?.eKey.wasPressedThisFrame == true);
            if (Crash != null) Crash.Step(!Paused);
            Laboratory?.Step(!Paused);
            Evacuation?.Step(!Paused);
            Epilogue?.Step(!Paused);
            if (Evacuation?.Failed==true)
            {
                SetCursor();
                if(keys?.rKey.wasPressedThisFrame==true) RetryEvacuation();
            }
            if (Descent == null) return;
            Descent.Drive(!Paused,Controls.Move.x,
                keys != null && (keys.spaceKey.isPressed || keys.sKey.isPressed || keys.downArrowKey.isPressed),
                Controls.Move.y > .1f,keys?.leftShiftKey.isPressed==true,keys?.cKey.isPressed==true);
            if (Descent.Finished || Descent.Crashed)
            {
                SetCursor();
                if (Descent.Finished && Descent.Field && keys?.eKey.wasPressedThisFrame==true) EnterLaboratory();
                if (keys?.rKey.wasPressedThisFrame == true) Retry();
            }
        }

        public void Pause(bool value)
        {
            Paused = value;
            // Network and headset tracking continue while the local pause menu is open.
            if (Flight != null || Descent != null || Crash?.Survival != null || Laboratory != null || Evacuation != null || Epilogue != null)
                Time.timeScale = value ? 0 : 1;
            SetCursor();
        }

        public void Retry()
        {
            Descent?.ResetRun();
            Pause(false);
        }

        public void EnterLaboratory()
        {
            Time.timeScale = 1;
            SceneManager.LoadScene("Laboratory");
        }

        public void RetryEvacuation()
        {
            Time.timeScale = 1;
            SceneManager.LoadScene("Evacuation");
        }

        void SetCursor()
        {
            bool pointer = Menu || Paused || Descent != null && (Descent.Finished || Descent.Crashed)
                || Evacuation?.Failed == true;
            Cursor.lockState = pointer ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = pointer;
        }

        public void Home()
        {
            Time.timeScale = 1;
            SceneManager.LoadScene("Menu");
        }
    }
}

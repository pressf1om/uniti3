using UnityEngine;

namespace LastDescent
{
    public sealed class ExpeditionHud : MonoBehaviour
    {
        public LastDescentGame Game;
        static readonly Color Ink = SetDesign.Hex("132833");
        static readonly Color Ice = SetDesign.Hex("EAF2F1");
        static readonly Color Muted = SetDesign.Hex("ACBFCA");
        static readonly Color Accent = SetDesign.Hex("FFB573");
        static readonly Color Panel = new(.046f,.10f,.13f,.91f);
        GUIStyle textStyle;
        GUIStyle textField;
        Font font;
        Texture2D fade;
        float width;
        float height;

        void OnGUI()
        {
            if (Game == null) return;
            font ??= Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            textStyle ??= new GUIStyle(GUI.skin.label) { font = font, richText = false, clipping = TextClipping.Clip };
            textField ??= new GUIStyle(GUI.skin.textField) { font = font, fontSize = 22, padding = new RectOffset(12,12,8,8) };
            float scale = Mathf.Min(Screen.width/1280f,Screen.height/720f);
            width = Screen.width/scale;
            height = Screen.height/scale;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            if (Game.Menu) Title();
            else if (Game.Crash != null) CrashHud(Game.Crash);
            else if (Game.Descent != null) Downhill(Game.Descent);
            if (Game.Paused) PauseMenu();
            GUI.matrix = old;
            GUI.color = Color.white;
        }

        void Title()
        {
            Fill(new Rect(0,0,503,height),Panel);
            if (fade == null)
            {
                fade = new Texture2D(256,1,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
                for (int i = 0; i < 256; i++)
                    fade.SetPixel(i,0,new Color(1,1,1,1-i/255f));
                fade.Apply(false,true);
            }
            GUI.color = Panel;
            GUI.DrawTexture(new Rect(503,0,218,height),fade);
            GUI.color = Color.white;
            Fill(new Rect(64,70,46,4),Accent);
            Write(new Rect(64,83,428,26),"ГОРНАЯ ЭКСПЕДИЦИЯ",15,Accent,true);
            Write(new Rect(61,111,540,83),"Последний",70,Ice,true);
            Write(new Rect(61,180,540,83),"спуск",70,Ice,true);
            switch(Game.MenuPage)
            {
                case 1:
                    Write(new Rect(65,293,420,33),"Совместная сборка",25,Ice,true);
                    Write(new Rect(65,335,420,27),"IP-адрес компьютера ведущего",16,Muted);
                    AddressField();
                    if (Button(new Rect(65,426,172,47),"Подключиться",true) && !string.IsNullOrWhiteSpace(Game.Address))
                        Expedition.Begin(ExpeditionMode.Guest,Game.Address.Trim());
                    if (Button(new Rect(248,426,167,47),"Создать сессию"))
                        Expedition.Begin(ExpeditionMode.Host,"127.0.0.1");
                    Write(new Rect(65,489,458,29),"На одном компьютере · 127.0.0.1",15,Muted);
                    if (Button(new Rect(65,538,350,43),"Назад")) Game.MenuPage = 0;
                    break;
                case 2:
                    Settings(65,304);
                    if (Button(new Rect(65,525,350,45),"Назад")) Game.MenuPage = 0;
                    break;
                default:
                    Write(new Rect(65,276,492,27),"Самолёт разбился. Станция ещё на связи.",19,Ice);
                    Write(new Rect(65,304,504,27),"Соберите сани и доберитесь до неё.",19,Muted);
                    if (Button(new Rect(65,365,350,55),"Начать экспедицию",true)) Expedition.Begin(ExpeditionMode.Solo,"");
                    if (Button(new Rect(65,430,350,47),"Совместная сборка")) Game.MenuPage = 1;
                    if (Button(new Rect(65,484,350,47),"Мастерская VR")) Expedition.Begin(ExpeditionMode.VR,"");
                    if (Button(new Rect(65,538,170,46),"Настройки")) Game.MenuPage = 2;
                    if (Button(new Rect(245,538,170,46),"Выход")) Application.Quit();
                    break;
            }
        }

        void AddressField()
        {
            Game.Address = GUI.TextField(new Rect(65,366,350,45),Game.Address,253,textField);
        }

        void CrashHud(CrashSite site)
        {
            if (site.HeadsetActive && !Game.Paused) return;
            if (site.DronePiloted && !Game.Paused)
            {
                Fill(new Rect(28,25,265,69),Panel);
                Write(new Rect(44,35,235,22),"ДРОН МЕТЕОСТАНЦИИ",14,Accent,true);
                Write(new Rect(44,59,230,22),"Высота   "+site.DroneAltitude.ToString("0.0")+" м",16,Ice);
                bool overCourse = site.View.transform.position.z >= DescentRun.ScoutEntrance-1f;
                TrackPoint(site.View,DescentRun.ScoutTarget(overCourse),overCourse ? "МЕТЕОСТАНЦИЯ" : "СТАРТ ТРАССЫ");
                Vector3 pilot = site.Player.transform.position+Vector3.up*2.12f;
                if ((pilot-site.View.transform.position).sqrMagnitude < 32*32)
                    TrackPoint(site.View,pilot,"ВЫ",pinToEdge:false);
                CenterTag("WASD полёт    Мышь обзор    Shift ускорение    Пробел вверх    C вниз    G вернуться",
                    height-54,810,14);
                return;
            }
            Fill(new Rect(28,25,320,112),Panel);
            Write(new Rect(44,35,295,24),site.IsVR ? "МАСТЕРСКАЯ" : "МЕСТО КРУШЕНИЯ",14,Accent,true);
            int installed = 0;
            for (int n=0;n<4;n++) if ((site.Installed & 1 << n) != 0) installed++;
            Write(new Rect(44,61,296,29),site.Complete ? "Сани готовы" : "Соберите сани   "+installed+" / 4",22,Ice,true);
            for (int n = 0; n < 4; n++)
                Fill(new Rect(45+n*72,103,65,6),(site.Installed & 1 << n) != 0 ? Accent : new Color(.32f,.43f,.47f));
            Fill(new Rect(width-213,28,185,46),Panel);
            Write(new Rect(width-200,34,164,14),"ВЫНОСЛИВОСТЬ",11,Muted,true);
            Fill(new Rect(width-200,55,159,4),Muted*.5f);
            Fill(new Rect(width-200,55,159*site.Player.Stamina,4),Ice);
            var status = site.NetworkStatus ?? site.VrStatus;
            if (!string.IsNullOrEmpty(status))
            {
                Fill(new Rect(28,146,393,31),Panel);
                Write(new Rect(44,148,369,26),status,13,Ice);
            }
            if (Game.Paused) return;
            Fill(new Rect(width*.5f-5,height*.5f-.75f,10,1.5f),Ink);
            Fill(new Rect(width*.5f-.75f,height*.5f-5,1.5f,10),Ink);
            if (string.IsNullOrEmpty(site.Hint)) TrackObjective(site);
            else CenterTag(site.Hint,height*.5f+31,276,16);
            if (site.Held != null)
                CenterTag(site.Held.Label.ToUpperInvariant()+(site.NetworkStatus == null ? "   ·   Q отпустить" : ""),height-161,300,14);
            if (site.Toast != "") CenterTag(site.Toast,height-206,365,16);
            string controls = "WASD ходьба    Shift бег    E действие";
            controls += site.CanFlyDrone ? "    G дрон    Esc пауза" : "    Esc пауза";
            CenterTag(controls,height-54,550,14);
        }

        void TrackObjective(CrashSite site) => TrackPoint(site.View,site.Objective,site.ObjectiveLabel);

        void TrackPoint(Camera camera,Vector3 target,string label,bool pinToEdge=true)
        {
            Vector3 pos = camera.WorldToViewportPoint(target);
            if (!pinToEdge && (pos.z <= 0 || pos.x < 0 || pos.x > 1 || pos.y < 0 || pos.y > 1)) return;
            float x = pos.x, y = pos.y;
            bool rear = pos.z <= 0;
            if (rear)
            {
                x = x < .5f ? 1 : 0;
                y = .49f;
            }
            float cx = Mathf.Clamp(x*width,116,width-116);
            float cy = Mathf.Clamp((1-y)*height,155,height-107);
            string arrow = rear ? (x > .5f ? "› " : "‹ ") : "";
            int distance = Mathf.RoundToInt(Vector3.Distance(camera.transform.position,target));
            float tagWidth = pinToEdge ? 194 : 88;
            Fill(new Rect(cx-2,cy-8,4,6),Accent);
            Fill(new Rect(cx-tagWidth*.5f,cy,tagWidth,22),Panel);
            Write(new Rect(cx-tagWidth*.5f+2,cy,tagWidth-4,22),arrow+label+"   "+distance+" м",12,Ice,true,TextAnchor.MiddleCenter);
        }

        void Downhill(DescentRun run)
        {
            Fill(new Rect(28,25,326,98),Panel);
            Write(new Rect(44,34,292,24),"СПУСК К МЕТЕОСТАНЦИИ",14,Accent,true);
            Write(new Rect(44,59,280,27),Mathf.CeilToInt(DescentRun.FinishDistance-run.Distance)+" м до станции",22,Ice,true);
            Fill(new Rect(44,99,290,5),Muted*.57f);
            Fill(new Rect(44,99,290*run.Distance/DescentRun.FinishDistance,5),Accent);
            Fill(new Rect(width-214,25,186,98),Panel);
            Write(new Rect(width-197,38,161,39),Mathf.RoundToInt(run.Speed*3.6f)+" км/ч",29,Ice,true);
            for (int i = 0; i < 3; i++)
                Fill(new Rect(width-197+54*i,98,48,6),i<run.Integrity ? Accent : Muted*.5f);
            if (!run.Finished && !run.Crashed)
            {
                CenterTag(run.Impact > .22f ? "Удар! Сбросьте скорость" : run.RouteHint,run.FirstPerson ? 34 : height-94,548,15);
                string camera = run.FirstPerson ? "V · вид сзади" : "V · вид от первого лица";
                CenterTag("A / D поворот    W разгон    Пробел тормоз    "+camera,height-54,654,14);
                return;
            }
            Fill(new Rect(0,0,width,height),new Color(.04f,.08f,.10f,.63f));
            float x = width*.5f-240, y = height*.5f-142;
            Fill(new Rect(x,y,480,286),Panel);
            Fill(new Rect(x+27,y+29,47,4),Accent);
            Write(new Rect(x+27,y+50,430,49),run.Finished ? "Станция достигнута" : "Сани разбиты",36,Ice,true);
            Write(new Rect(x+27,y+115,430,36),run.Finished
                ? "Время спуска   "+run.Elapsed.ToString("0.0")+" с"
                : "Тормозите перед камнями и держитесь в створе флажков.",15,Muted);
            if (Button(new Rect(x+27,y+186,204,52),"Повторить спуск",true)) Game.Retry();
            if (Button(new Rect(x+245,y+186,204,52),"Главное меню")) Game.Home();
        }

        void PauseMenu()
        {
            Fill(new Rect(0,0,width,height),new Color(.04f,.08f,.10f,.71f));
            float x = width*.5f-220, y = height*.5f-185;
            Fill(new Rect(x,y,440,371),Panel);
            Write(new Rect(x+28,y+19,386,59),"Пауза",38,Ice,true);
            Settings(x+28,y+88);
            if (Button(new Rect(x+28,y+233,384,48),"Продолжить",true)) Game.Pause(false);
            if (Button(new Rect(x+28,y+292,384,48),"Главное меню")) Game.Home();
        }

        void Settings(float x,float y)
        {
            Write(new Rect(x,y,330,25),"Громкость · "+Mathf.RoundToInt(Expedition.Volume*100)+"%",17,Ice,true);
            Expedition.Volume = GUI.HorizontalSlider(new Rect(x,y+33,350,21),Expedition.Volume,0,1);
            Write(new Rect(x,y+61,330,25),"Чувствительность мыши",17,Ice);
            Expedition.Sensitivity = GUI.HorizontalSlider(new Rect(x,y+94,350,21),Expedition.Sensitivity,.35f,2);
            Expedition.InvertLook = GUI.Toggle(new Rect(x,y+117,350,21),Expedition.InvertLook," Инвертировать вертикаль");
        }

        void CenterTag(string caption,float y,float w,int size)
        {
            var r = new Rect((width-w)*.5f,y,w,33);
            Fill(r,Panel);
            Write(r,caption,size,Ice,false,TextAnchor.MiddleCenter);
        }

        bool Button(Rect r,string caption,bool main = false)
        {
            bool hovered = r.Contains(Event.current.mousePosition);
            Fill(r,main ? (hovered ? Ice : Accent) : hovered ? new Color(.22f,.33f,.38f) : new Color(.15f,.24f,.29f));
            if (!main) Fill(new Rect(r.x,r.y,2,r.height),hovered ? Accent : new Color(.26f,.39f,.43f));
            bool pressed = GUI.Button(r,GUIContent.none,GUIStyle.none);
            Write(new Rect(r.x+15,r.y,r.width-24,r.height),caption,18,main ? Ink : Ice,true);
            return pressed;
        }

        void Write(Rect r,string label,int size,Color color,bool bold = false,TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            textStyle.fontSize = size;
            textStyle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            textStyle.normal.textColor = color;
            textStyle.alignment = anchor;
            GUI.Label(r,label,textStyle);
        }

        static void Fill(Rect r,Color tint)
        {
            Color old = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}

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
        Material visionOverlay;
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
            else if (Game.Flight != null) FlightHud(Game.Flight);
            else if (Game.Crash?.Survival != null) NightHud(Game.Crash,Game.Crash.Survival);
            else if (Game.Crash != null) CrashHud(Game.Crash);
            else if (Game.Descent != null) Downhill(Game.Descent);
            else if (Game.Laboratory != null) LabHud(Game.Laboratory);
            else if (Game.Evacuation != null) EvacuationHud(Game.Evacuation);
            else if (Game.Epilogue != null) FinaleHud(Game.Epilogue);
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
                case 3:
                    Write(new Rect(65,290,465,38),"Мастерская",26,Ice,true);
                    Write(new Rect(65,331,500,28),"OpenXR использует шлем и отслеживаемые контроллеры.",15,Muted);
                    if (VrHands.SupportsOpenXR)
                    {
                        if (Button(new Rect(65,374,350,47),"Запустить OpenXR",true)) Expedition.Begin(ExpeditionMode.VR,"");
                    }
                    else Write(new Rect(65,382,475,25),"Режим со шлемом доступен в Windows-сборке.",15,Accent);
                    if (Button(new Rect(65,433,350,47),"Тренировка с клавиатурой",!VrHands.SupportsOpenXR))
                        Expedition.Begin(ExpeditionMode.VR,"",true);
                    if (Button(new Rect(65,489,350,46),"Назад")) Game.MenuPage = 0;
                    break;
                default:
                    Write(new Rect(65,276,492,27),"Последний рейс через заснеженный перевал.",18,Ice);
                    Write(new Rect(65,304,504,27),"Когда наступит ночь, держитесь света.",18,Muted);
                    if (Button(new Rect(65,365,350,55),"Начать экспедицию",true)) Expedition.Begin(ExpeditionMode.Solo,"");
                    if (Button(new Rect(65,430,350,47),"Совместная сборка")) Game.MenuPage = 1;
                    if (Button(new Rect(65,484,350,47),"Мастерская / OpenXR")) Game.MenuPage = 3;
                    if (Button(new Rect(65,538,170,46),"Настройки")) Game.MenuPage = 2;
                    if (Button(new Rect(245,538,170,46),"Выход")) Application.Quit();
                    break;
            }
        }

        void AddressField()
        {
            Game.Address = GUI.TextField(new Rect(65,366,350,45),Game.Address,253,textField);
        }

        void FlightHud(EmergencyFlight flight)
        {
            if (flight.Landed)
                Fill(new Rect(0,0,width,height),new Color(0,0,0,.97f));
            else
            {
                Fill(new Rect(28,25,335,107),Panel);
                Write(new Rect(44,37,300,22),"ПОСЛЕДНИЙ РЕЙС  /  АН-2",13,Accent,true);
                Write(new Rect(44,62,302,25),"Высота над площадкой   "+Mathf.RoundToInt(flight.Height)+" м",17,Ice,true);
                Fill(new Rect(44,103,294,4),Muted*.35f);
                Fill(new Rect(44,103,294*flight.Control,4),Accent);
                string flightHint = flight.AtLanding
                    ? flight.InCorridor ? "E · попытаться посадить самолёт" : "Выведите самолёт над светлой полосой"
                    : "A / D крен    W / S высота";
                CenterTag(flightHint,height-64,514,17);
            }
            Subtitles(flight.Landed ? "Связь потеряна." : flight.Transmission,height-153);
        }

        void NightHud(CrashSite site,RescueMission mission)
        {
            var whole = new Rect(0,0,width,height);
            if (mission.Darkness > 0) Fill(whole,new Color(0,0,0,mission.Darkness));
            if (mission.Darkness < .8f && Event.current.type == EventType.Repaint) ForegroundSnow(mission.LampOn);
            if (mission.Vision > .015f) DrawVision(mission.VisionReveal,mission.Vision);
            Fill(new Rect(28,25,460,86),Panel);
            Write(new Rect(46,34,433,20),"СНЕЖНЫЙ ПЕРЕВАЛ",12,Accent,true);
            Write(new Rect(46,62,424,26),mission.Status,19,Ice,true);
            Fill(new Rect(width-260,25,232,86),Panel);
            Write(new Rect(width-244,36,207,19),"ТЕПЛО",12,Accent,true);
            Fill(new Rect(width-244,60,199,4),Muted*.38f);
            Fill(new Rect(width-244,60,199*mission.Warmth,4),Ice);
            Write(new Rect(width-244,78,207,17),"Дрова "+mission.Fuel+"    Паёк "+mission.Snacks+"    Аптечка "+mission.Injections,12,Muted);
            if (mission.FlaresAvailable)
                Fill(new Rect(width-260,121,232,31),Panel);
            if (mission.FlaresAvailable)
                Write(new Rect(width-244,125,200,22),"РАКЕТНИЦА   "+mission.Flares+" / "+RescueMission.FlareCapacity,13,Accent,true);
            if (mission.Exposure > .42f)
                CenterTag("Датчик груза трещит · отойдите",139,369,14);
            if (mission.AssemblyAllowed && mission.Sled == null)
            {
                Fill(new Rect(28,121,264,36),Panel);
                for (int i=0;i<4;i++) Fill(new Rect(46+i*59,137,51,5),
                    (site.Installed & 1 << i) != 0 ? Accent : Muted*.49f);
            }
            if (Game.Paused) return;
            Fill(new Rect(width*.5f-3,height*.5f-1,6,2),new Color(.87f,.91f,1,.59f));
            if (mission.HasFlashlight && (site.Hint == "" || mission.Sled != null))
                TrackObjective(site,mission.Sled != null);
            if (site.Hint != "") CenterTag(site.Hint,height*.5f+38,484,16);
            if (mission.Sled != null && mission.Sled.Passenger)
            {
                string routeHint = mission.Sled.Dragging || mission.Sled.AtGate
                    ? "Спуск начнётся автоматически у метки"
                    : "У саней нажмите E · взять верёвку";
                Fill(new Rect(28,121,460,34),Panel);
                Write(new Rect(46,125,424,25),routeHint,14,Ice);
            }
            float progress = Mathf.Max(mission.CraftProgress,mission.DigProgress);
            if (progress > 0)
            {
                Fill(new Rect(width*.5f-154,height*.5f+80,308,7),Panel);
                Fill(new Rect(width*.5f-154,height*.5f+80,308*Mathf.Clamp01(progress),7),Accent);
            }
            if (mission.RadioOpen)
                CenterTag("1 Антенна     2 Резерв     3 Передача   /   "+mission.SignalSteps+" из 3",height-216,540,16);
            if (site.Held != null)
                CenterTag("В руках: "+site.Held.Label+"   ·   Z/X повернуть    Q отпустить",height-171,527,14);
            if (mission.Subtitle != "") Subtitles(mission.Subtitle,height-132);
            string controls = !mission.HasFlashlight ? "Мышь · оглядеться    E · действие"
                : mission.FlaresAvailable ? "WASD ходьба    F фонарь    ЛКМ ракета    H паёк    V аптечка"
                : "WASD ходьба    Shift бег    F фонарь    E действие";
            CenterTag(controls,height-47,560,14);
        }

        void ForegroundSnow(bool lamp)
        {
            float time=Time.time;
            for(int i=0;i<22;i++)
            {
                float x=Mathf.Repeat(i*.61803f+time*(.006f+i%4*.004f),1);
                float y=Mathf.Repeat(i*.3177f+time*(.039f+i%6*.012f),1);
                float size=1.1f+i%4*.62f;
                float glow=(lamp ? .21f : .11f)*(1-Mathf.Abs(x-.5f)*.58f);
                Fill(new Rect(x*width,y*height,size,size),new Color(.78f,.88f,.96f,glow));
            }
        }

        void DrawVision(float reveal,float strength)
        {
            if (Event.current.type != EventType.Repaint) return;
            Fill(new Rect(0,0,width,height),new Color(.10f,.13f,.21f,strength*.19f));
            if (visionOverlay==null)
                visionOverlay=new Material(Resources.Load<Shader>("Shaders/RiteVision"));
            visionOverlay.SetFloat("_Phase",reveal);
            visionOverlay.SetFloat("_Strength",strength);
            visionOverlay.SetFloat("_Aspect",(float)Screen.width/Screen.height);
            Matrix4x4 old=GUI.matrix;
            GUI.matrix=Matrix4x4.identity;
            Graphics.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture,visionOverlay);
            GUI.matrix=old;
        }

        void OnDestroy()
        {
            if (visionOverlay!=null) Destroy(visionOverlay);
            if (fade!=null) Destroy(fade);
        }

        static void VisionLine(Vector2 a,Vector2 b,Color color)
        {
            Matrix4x4 original = GUI.matrix;
            var delta=b-a;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,a);
            Fill(new Rect(a.x,a.y-3,delta.magnitude,6),color);
            GUI.matrix = original;
        }

        void Subtitles(string text,float y)
        {
            var panel = new Rect((width-844)*.5f,y,844,60);
            Fill(panel,Panel);
            textStyle.wordWrap = true;
            Write(new Rect(panel.x+23,panel.y+3,798,54),text,17,Ice,false,TextAnchor.MiddleCenter);
            textStyle.wordWrap = false;
        }

        void CrashHud(CrashSite site)
        {
            if (site.HeadsetActive && !Game.Paused) return;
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
            CenterTag("WASD ходьба    Shift бег    E действие    Esc пауза",height-54,480,14);
        }

        void TrackObjective(CrashSite site,bool sledRoute=false)
        {
            Vector3 pos = site.View.WorldToViewportPoint(site.Objective);
            float x = pos.x, y = pos.y;
            bool rear = pos.z <= 0;
            if (rear)
            {
                x = x < .5f ? 1 : 0;
                y = .49f;
            }
            float cx = Mathf.Clamp(x*width,116,width-116);
            float cy = Mathf.Clamp((1-y)*height,170,sledRoute ? height*.5f-26 : height-107);
            string arrow = rear || x < .08f || x > .92f ? (x > .5f ? "→ " : "← ") : sledRoute ? "◆ " : "";
            bool towardDescent = site.Survival?.Sled?.Passenger == true;
            Vector3 target = towardDescent ? FieldSled.Gate : site.Objective;
            Vector3 offset = target-site.Player.transform.position;
            if (sledRoute) offset.y = 0;
            int distance = Mathf.RoundToInt(offset.magnitude);
            Fill(new Rect(cx-2,cy-8,4,6),sledRoute ? Ice : Accent);
            Fill(new Rect(cx-97,cy,194,22),Panel);
            Write(new Rect(cx-95,cy,190,22),arrow+site.ObjectiveLabel+"   "+distance+" м",12,Ice,true,TextAnchor.MiddleCenter);
        }

        void Downhill(DescentRun run)
        {
            if (run.Field && !run.Finished && !run.Crashed)
            {
                Fill(new Rect(0,0,width,height),new Color(.79f,.85f,.91f,run.Whiteout*.33f));
                if (run.Boosting) SpeedRays();
            }
            Fill(new Rect(28,25,326,98),Panel);
            Write(new Rect(44,34,292,24),"СПУСК К МЕТЕОСТАНЦИИ",14,Accent,true);
            Write(new Rect(44,59,280,27),run.Field ? "Вниз по ущелью" : Mathf.CeilToInt(DescentRun.FinishDistance-run.Distance)+" м до станции",22,Ice,true);
            Fill(new Rect(44,99,290,5),Muted*.57f);
            Fill(new Rect(44,99,290*run.Distance/DescentRun.FinishDistance,5),Accent);
            Fill(new Rect(width-214,25,186,98),Panel);
            Write(new Rect(width-197,38,161,39),Mathf.RoundToInt(run.Speed*3.6f)+" км/ч",29,Ice,true);
            for (int i = 0; i < 3; i++)
                Fill(new Rect(width-197+54*i,98,48,6),i<run.Integrity ? Accent : Muted*.5f);
            if (!run.Finished && !run.Crashed)
            {
                string hint = run.Impact > .22f ? "Удар! Сбросьте скорость" : run.RouteHint;
                if (run.AvalancheActive)
                    hint = run.AvalancheGap < 19 ? "СНЕГ ДОГОНЯЕТ  ·  W разгон" : "Лавина за спиной. Не останавливайтесь.";
                CenterTag(hint,height-94,552,15);
                string keys = run.Field ? "A / D поворот    W разгон    Пробел тормоз    C оглянуться"
                    : "A / D поворот    W разгон    Пробел тормоз";
                if (run.BoostLeft > 0) keys += "    Shift ускоритель";
                CenterTag(keys,height-54,740,14);
                return;
            }
            Fill(new Rect(0,0,width,height),new Color(.04f,.08f,.10f,.63f));
            float x = width*.5f-240, y = height*.5f-142;
            Fill(new Rect(x,y,480,286),Panel);
            Fill(new Rect(x+27,y+29,47,4),Accent);
            Write(new Rect(x+27,y+50,430,49),run.Finished ? "Станция достигнута" : run.CaughtByAvalanche ? "Лавина догнала сани" : "Сани разбиты",36,Ice,true);
            Write(new Rect(x+27,y+115,430,36),run.Finished
                ? (run.Field ? "Мираетов: «На двери знак с груза. Посмотрим, что внутри».": "Время спуска   "+run.Elapsed.ToString("0.0")+" с")
                : run.Field ? "Тормозите перед камнями и разгоняйтесь на прямых."
                    : "Тормозите перед камнями и держитесь в створе флажков.",15,Muted);
            if (run.Field && run.Finished)
            {
                if (Button(new Rect(x+27,y+186,204,52),"Войти на станцию",true)) Game.EnterLaboratory();
            }
            else if (Button(new Rect(x+27,y+186,204,52),"Повторить спуск",true)) Game.Retry();
            if (Button(new Rect(x+245,y+186,204,52),"Главное меню")) Game.Home();
        }

        void SpeedRays()
        {
            Vector2 center=new(width*.5f,height*.5f);
            for(int i=0;i<23;i++)
            {
                float angle=i*2.39996f;
                var dir=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                float offset=.65f+Mathf.Repeat(Time.unscaledTime*.83f+i*.173f,.4f);
                Vector2 point=center+new Vector2(dir.x*width*.56f,dir.y*height*.61f)*offset;
                VisionLine(point,point+dir*(22+i%6*7),new Color(.88f,.94f,1,.26f));
            }
        }

        void LabHud(BlackSite lab)
        {
            if(lab.DamageFlash>0) Fill(new Rect(0,0,width,height),new Color(.20f,.03f,.017f,lab.DamageFlash*.23f));
            ChapterObjective("СЕКТОР N-01",lab.Goal);
            StatusBars("СОСТОЯНИЕ",lab.Health,lab.Armed ? "ПАТРОНЫ   "+lab.Rounds+" / 32" : "");
            if (lab.Prompt!="") CenterTag(lab.Prompt,height*.5f+34,480,16);
            else
            {
                Vector3 relative=lab.View.WorldToViewportPoint(lab.Objective+Vector3.up*.63f);
                float x=Mathf.Clamp((relative.z<0 ? 1-relative.x : relative.x)*width,92,width-92);
                float y=Mathf.Clamp((1-relative.y)*height,160,height-176);
                Fill(new Rect(x-24,y,48,22),Panel);
                Write(new Rect(x-24,y,48,22),Mathf.RoundToInt(Vector3.Distance(lab.Player.transform.position,lab.Objective))+" м",
                    12,Accent,true,TextAnchor.MiddleCenter);
            }
            if(lab.RepairProgress>0 && !lab.Repaired)
            {
                Fill(new Rect(width*.5f-150,height*.5f+79,300,5),Panel);
                Fill(new Rect(width*.5f-150,height*.5f+79,300*Mathf.Clamp01(lab.RepairProgress),5),Accent);
            }
            Reticle(lab.Flash);
            if(lab.Subtitle!="") Subtitles(lab.Subtitle,height-142);
            CenterTag(lab.Armed ? "ЛКМ огонь    R перезарядка    E действие" : "WASD ходьба    E действие",height-53,493,14);
        }

        void EvacuationHud(EvacuationFlight flight)
        {
            ChapterObjective("ЭВАКУАЦИЯ",flight.Escort ? "ВЫЙДИТЕ НА СВЯЗЬ С ПАТРУЛЁМ" : "ПЕРЕЛЕТИТЕ ЧЕРЕЗ ПЕРЕВАЛ");
            Fill(new Rect(width-241,25,213,68),Panel);
            Write(new Rect(width-226,35,185,20),"ВЫСОТА",12,Accent,true);
            Write(new Rect(width-226,57,185,25),Mathf.RoundToInt(flight.Altitude)+" м",18,Ice,true);
            Subtitles(flight.Message,height-151);
            CenterTag(flight.Escort ? "E · «Don’t shoot. We have evidence.»" :
                "WASD курс    Пробел / Ctrl высота    Мышь обзор",height-55,570,14);
        }

        void FinaleHud(CongressEpilogue epilogue)
        {
            if(epilogue.Ended)
            {
                Fill(new Rect(0,0,width,height),Color.black);
                return;
            }
            if(epilogue.Objective!="")
            {
                ChapterObjective("ВАШИНГТОН",epilogue.Objective);
                if(epilogue.Subtitle!="") Subtitles(epilogue.Subtitle,height-132);
                if(epilogue.Prompt!="") CenterTag(epilogue.Prompt,height-55,550,16);
            }
            if(epilogue.Fade>0) Fill(new Rect(0,0,width,height),new Color(0,0,0,epilogue.Fade));
        }

        void ChapterObjective(string chapter,string objective)
        {
            Fill(new Rect(28,25,445,80),Panel);
            Write(new Rect(46,36,405,19),chapter,13,Accent,true);
            Write(new Rect(46,59,405,32),objective,18,Ice,true);
        }

        void StatusBars(string label,float health,string count)
        {
            Fill(new Rect(width-241,25,213,82),Panel);
            Write(new Rect(width-226,36,185,21),label,12,Accent,true);
            Fill(new Rect(width-225,61,181,5),Muted*.35f);
            Fill(new Rect(width-225,61,181*health,5),Ice);
            if(count!="") Write(new Rect(width-225,75,184,18),count,13,Muted,true);
        }

        void Reticle(float kick)
        {
            float x=width*.5f, y=height*.5f, gap=4+kick*5;
            Fill(new Rect(x-gap-5,y,5,1),Ice);
            Fill(new Rect(x+gap,y,5,1),Ice);
            Fill(new Rect(x,y-gap-5,1,5),Ice);
            Fill(new Rect(x,y+gap,1,5),Ice);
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

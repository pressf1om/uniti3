using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LastDescent
{
    public sealed class CongressEpilogue : MonoBehaviour
    {
        public Walker Player { get; private set; }
        public float Fade { get; private set; } = 1;
        public bool Ended => stage==4 && Fade>=.99f;
        public string Objective => stage switch
        {
            0 => "ПЕРЕДАЙТЕ ДОКУМЕНТЫ",
            1 => "СЛУШАНИЕ КОНГРЕССА",
            2 => "ПОКИНЬТЕ ЗДАНИЕ",
            _ => ""
        };
        public string Subtitle => stage switch
        {
            0 => "Представитель США: «Спасибо, капитан Хейл. Подлинники мы передадим независимой комиссии».",
            1 => "Председатель: «Конгресс благодарит вас. Благодаря вашим действиям материалы расследования будут опубликованы».",
            2 when saw => "…",
            2 => "Секретарь: «На сегодня всё, капитан. Можете идти домой».",
            _ => ""
        };
        public string Prompt => stage == 0 && Near(2.2f) ? "E · передать документы"
            : stage == 1 && Near(2.5f) ? "E · принять награду"
            : stage == 2 && !saw ? "Пройдите к выходу" : "";
        SetDesign art;
        Transform chamber;
        Transform corridor;
        NeedleCreature shadow;
        Light corridorEnd;
        float cutAt;
        float sawAt;
        int stage;
        bool saw;

        public void Build(Camera view,SetDesign design)
        {
            art=design;
            art.Light(view,night:true);
            RenderSettings.fog=false;
            view.backgroundColor=SetDesign.Hex("253342");
            chamber=new GameObject("Вашингтон · зал слушаний").transform;
            corridor=new GameObject("Служебный коридор").transform;
            BuildHearing();
            BuildCorridor();
            corridor.gameObject.SetActive(false);
            Player=new GameObject("Капитан Хейл").AddComponent<Walker>();
            Player.Setup(view,new Vector3(0,.09f,-4),0);
        }

        void BuildHearing()
        {
            var wood = new Material(art.Brown) { color = SetDesign.Hex("544037") };
            var stone=new Material(art.White) { color=SetDesign.Hex("C8C0AB") };
            art.Box("Каменный пол",new Vector3(0,-.48f,2),new Vector3(20,.95f,30),stone,chamber,true);
            art.Box("Ковровая дорожка",new Vector3(0,.012f,1),new Vector3(3.77f,.028f,15),art.Red,chamber);
            art.Box("Трибуна",new Vector3(0,.62f,4.6f),new Vector3(10.1f,1.19f,2.1f),wood,chamber,true);
            art.Box("Верхний карниз",new Vector3(0,4.35f,7.95f),new Vector3(19,.3f,.53f),stone,chamber);
            art.Box("Стена зала",new Vector3(0,2.3f,8.3f),new Vector3(20,4.65f,.42f),wood,chamber,true);
            art.Box("Тумба для материалов",new Vector3(0,.44f,2.77f),new Vector3(1.19f,.85f,.75f),wood,chamber,true);
            art.Box("Досье N-01",new Vector3(0,.902f,2.79f),new Vector3(.48f,.052f,.32f),art.Orange,chamber);
            for(int i=-4;i<=4;i++)
            {
                Vector3 p=new(i*2.17f,0,7.8f);
                art.Box("Пилястра",p+Vector3.up*2.36f,new Vector3(.31f,4.73f,.42f),stone,chamber);
                if(i%2==0)
                    SetDesign.Lamp("Тёплый свет",p+new Vector3(0,3.09f,-2.66f),"FFE6C8",1.40f,8,chamber);
                if(i>-3 && i<3)
                    ImportedModels.Place("Член комиссии","RescueAircraft/official",new Vector3(i*1.8f,0,5.62f),
                        Quaternion.Euler(0,180+i*4,0),new Vector3(.62f,1.88f,.42f),chamber,
                        ImportedModels.Textured("RescueAircraft/official-0-base",.13f));
            }
            for(int side=-1;side<=1;side+=2)
            {
                art.Box("Древко",new Vector3(side*5.9f,2.0f,6.93f),new Vector3(.075f,4,.075f),art.Yellow,chamber);
                for(int k=0;k<13;k++)
                    art.Box("Полоса флага",new Vector3(side*5.9f+.64f,3.48f-k*.093f,6.94f),
                        new Vector3(1.23f,.093f,.045f),k%2==0?art.Red:art.White,chamber);
                art.Box("Синее поле",new Vector3(side*5.9f+.34f,3.227f,6.91f),
                    new Vector3(.63f,.665f,.046f),art.Deep,chamber);
                for(int row=0;row<6;row++)
                    for(int col=0;col<5;col++)
                        art.Box("Звезда",new Vector3(side*5.9f+.09f+col*.116f,3.48f-row*.101f,6.879f),
                            new Vector3(.036f,.035f,.01f),art.White,chamber);
            }
        }

        void BuildCorridor()
        {
            var plaster=new Material(ImportedModels.Textured("Mountain/aerial_rocks_02_diff_1k",.21f))
                { color=SetDesign.Hex("AB9B8C"), mainTextureScale=new Vector2(5,7) };
            art.Box("Каменный коридор",new Vector3(0,-.53f,9.8f),new Vector3(6.2f,1,27.4f),plaster,corridor,true);
            art.Box("Потолок",new Vector3(0,3.32f,9.8f),new Vector3(6.2f,.20f,27.4f),art.Deep,corridor);
            for(int side=-1;side<=1;side+=2)
            {
                art.Box("Стена коридора",new Vector3(side*3.03f,1.63f,9.8f),new Vector3(.19f,3.32f,27.4f),plaster,corridor,true);
                for(int i=0;i<7;i++)
                {
                    float z=i*3.24f-1.05f;
                    art.Box("Нижняя отделка",new Vector3(side*2.89f,.45f,z),new Vector3(.22f,.92f,3.26f),art.Brown,corridor);
                    art.Box("Каменная колонна",new Vector3(side*2.76f,1.66f,z),new Vector3(.24f,3.32f,.38f),plaster,corridor);
                    if(i%2==0) SetDesign.Lamp("Свет коридора",new Vector3(side*2.59f,2.3f,z),"E8CCAC",1.35f,5.7f,corridor);
                }
            }
            art.Box("Входная дверь",new Vector3(0,1.38f,22.0f),new Vector3(3.1f,2.72f,.19f),art.Brown,corridor);
            art.Box("Окно над выходом",new Vector3(0,2.96f,21.8f),new Vector3(2.75f,.46f,.08f),art.Glass,corridor);
            corridorEnd=SetDesign.Lamp("Свет с улицы",new Vector3(.1f,1.82f,20.65f),"B1C6E4",1.68f,10,corridor);
            shadow=NeedleCreature.Create(art,corridor,new Vector3(0,0,20.2f),3.9f);
            shadow.transform.rotation=Quaternion.Euler(0,180,0);
            shadow.gameObject.SetActive(false);
        }

        public void Step(bool input)
        {
            if(!input)return;
            if(stage==3||stage==4)
            {
                Fade=Mathf.MoveTowards(Fade,1,Time.deltaTime*3.1f);
                if(stage==3 && Time.time>=cutAt) stage=4;
                return;
            }
            Fade=Mathf.MoveTowards(Fade,0,Time.deltaTime*.88f);
            Player.Walk();
            if(Keyboard.current?.eKey.wasPressedThisFrame==true) Confirm();
            TriggerEnding();
        }

        public bool Confirm()
        {
            if(stage==0 && Near(2.2f))
            {
                stage=1;
                Fade=1;
                return true;
            }
            if(stage==1 && Near(2.5f))
            {
                stage=2;
                Fade=1;
                chamber.gameObject.SetActive(false);
                corridor.gameObject.SetActive(true);
                Player.ReturnTo(new Vector3(0,.08f,-2.84f));
                Player.AimAt(new Vector3(0,1.63f,22));
                return true;
            }
            return false;
        }

        void TriggerEnding()
        {
            if(stage!=2)return;
            if(!saw && Player.transform.position.z>11.6f)
            {
                shadow.gameObject.SetActive(true);
                shadow.Pace=0;
                saw=true;
                sawAt=Time.time;
            }
            if(!saw)return;
            corridorEnd.intensity=Time.time-sawAt<.95f ? 2.1f : .58f;
            if(Time.time-sawAt<1.65f)return;
            stage=3;
            cutAt=Time.time+.35f;
            Fade=1;
        }

        bool Near(float length) => Vector3.Distance(Player.transform.position,new Vector3(0,0,2.8f))<=length;
    }
}

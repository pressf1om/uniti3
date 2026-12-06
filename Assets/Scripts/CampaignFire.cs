using UnityEngine;

namespace LastDescent
{
    public sealed class CampaignFire : MonoBehaviour
    {
        public float Flash { get; private set; }
        public int Rounds { get; private set; } = 32;
        Transform prop;
        Light burst;
        AudioSource audioSource;
        float nextShot;
        float reloadUntil;
        int sampleIndex;
        AudioClip[] samples;

        public void Build(SetDesign art,Transform camera)
        {
            prop = ImportedModels.Place("Автомат экспедиции","Equipment/rifle-hands",new Vector3(.36f,-.57f,.70f),
                Quaternion.Euler(0,182,0),new Vector3(.76f,0,0),camera).transform;
            burst = SetDesign.Lamp("Короткая вспышка",new Vector3(.28f,-.04f,.77f),"FFD29A",0,4.4f,camera);
            audioSource=gameObject.AddComponent<AudioSource>();
            samples = new AudioClip[3];
            for (int i=0;i<samples.Length;i++) samples[i] = MakeSound(i+41);
        }

        public void Show(bool enabled) => prop.gameObject.SetActive(enabled);

        public void Step(bool reload)
        {
            Flash = Mathf.MoveTowards(Flash,0,Time.deltaTime*10.2f);
            if (reload && Rounds < 32 && reloadUntil <= 0) reloadUntil=Time.time+.84f;
            if (reloadUntil > 0 && Time.time >= reloadUntil)
            {
                Rounds=32;
                reloadUntil=0;
            }
            prop.localRotation = Quaternion.Euler(-Flash*9 + (reloadUntil>0 ? 32 : 0),182,Flash*2);
            prop.localPosition = new Vector3(.36f,-.57f-Flash*.028f,.70f-Flash*.047f);
            burst.intensity=Flash*3.05f;
        }

        public bool Fire()
        {
            if (Time.time < nextShot || reloadUntil > 0 || Rounds == 0) return false;
            nextShot = Time.time+.108f;
            Rounds--;
            Flash=1;
            audioSource.pitch = .96f+sampleIndex*.035f;
            audioSource.PlayOneShot(samples[sampleIndex],Expedition.Volume*.84f);
            sampleIndex=(sampleIndex+1)%samples.Length;
            if (Rounds == 0) reloadUntil=Time.time+1.02f;
            return true;
        }

        static AudioClip MakeSound(int seed)
        {
            const int rate=22050;
            var data=new float[4840];
            var random=new System.Random(seed);
            float low=0;
            for (int i=0;i<data.Length;i++)
            {
                float t=(float)i/rate;
                float n=(float)random.NextDouble()*2-1;
                low=.91f*low+.09f*n;
                data[i]=Mathf.Clamp((n*.49f+low*1.8f)*Mathf.Exp(-t*49)
                    +Mathf.Sin(t*840)*.21f*Mathf.Exp(-t*33)+n*.14f*Mathf.Exp(-t*15),-.88f,.88f);
            }
            var clip=AudioClip.Create("Игровой звуковой импульс",data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }
    }
}

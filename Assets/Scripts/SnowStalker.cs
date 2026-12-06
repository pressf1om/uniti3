using UnityEngine;
using UnityEngine.AI;

namespace LastDescent
{
    public sealed class SnowStalker : MonoBehaviour
    {
        static readonly Vector3[] Patrol = { new(-26,0,14),new(-14,0,28),new(5,0,23),new(-4,0,9) };
        NavMeshAgent agent;
        NeedleCreature model;
        float retreat;
        float lastPath;
        int patrol;
        public bool Hunting { get; private set; }
        public bool Caught(Transform player) => Hunting && Vector3.Distance(transform.position,player.position) < 1.85f;

        public void Build(SetDesign art)
        {
            transform.position = Patrol[0];
            agent = gameObject.AddComponent<NavMeshAgent>();
            agent.radius = .48f;
            agent.height = 2.55f;
            agent.angularSpeed = 295;
            agent.acceleration = 8;
            model = NeedleCreature.Create(art,transform,Vector3.zero,3.8f);
        }

        public void Step(Transform player,Camera camera,bool flashlight,bool fire,Vector3 firePlace,bool active,bool sheltered = false)
        {
            if (!active || !agent.isOnNavMesh) return;
            float distance = Vector3.Distance(player.position,transform.position);
            bool exposed = Vector3.Dot(camera.transform.forward,(transform.position+Vector3.up*1.6f-camera.transform.position).normalized) > .955f;
            if (distance < 10 && flashlight && exposed) retreat = Mathf.Max(retreat,1.3f);
            if (fire && Vector3.Distance(transform.position,firePlace) < 7.3f) retreat = Mathf.Max(retreat,1.4f);
            retreat = Mathf.Max(0,retreat-Time.deltaTime);
            bool nearFire = fire && Vector3.Distance(player.position,firePlace) < 6.25f;
            Hunting = !sheltered && !nearFire && retreat == 0 && (distance < (flashlight ? 20f : 9.8f) || Hunting && distance < 25);
            agent.speed = retreat > 0 ? 4.9f : Hunting ? 4.05f : 2.5f;
            model.Pace = agent.velocity.magnitude * .86f;
            if (Time.time < lastPath) return;
            lastPath = Time.time+.24f;
            if (retreat > 0) agent.SetDestination(Patrol[patrol]);
            else if (Hunting) agent.SetDestination(player.position);
            else
            {
                if (Vector3.Distance(transform.position,Patrol[patrol]) < 2) patrol = (patrol+1)%Patrol.Length;
                agent.SetDestination(Patrol[patrol]);
            }
        }

        public void Appear(Vector3 position)
        {
            retreat = 0;
            lastPath = 0;
            if (agent.isOnNavMesh) agent.Warp(position);
        }

        public void RepelLight(Vector3 origin,Vector3 facing,bool boosted)
        {
            Vector3 offset = transform.position+Vector3.up*1.7f-origin;
            float distance = offset.magnitude;
            bool close = distance <= 11f;
            bool inBeam = distance <= (boosted ? 30f : 22f) &&
                Vector3.Dot(offset.normalized,facing) >= (boosted ? .15f : .46f);
            if (!close && !inBeam) return;
            Repel();
            retreat = 11;
        }

        public void Repel()
        {
            Hunting = false;
            patrol = 2;
            retreat = 4;
            if (agent.isOnNavMesh) agent.Warp(Patrol[0]);
        }
    }
}

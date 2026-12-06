using UnityEngine;
using UnityEngine.AI;

namespace LastDescent
{
    public sealed class SurveyDrone : MonoBehaviour
    {
        NavMeshAgent agent;
        Transform visual;
        Transform[] rotors;
        Vector3[] waypoints;
        int current;

        public void Begin(SetDesign art, Vector3[] route)
        {
            waypoints = route;
            agent = gameObject.AddComponent<NavMeshAgent>();
            agent.speed = 2.2f;
            agent.radius = .42f;
            agent.height = 1.7f;
            agent.stoppingDistance = .37f;
            visual = new GameObject("Разведывательный дрон").transform;
            visual.SetParent(transform,false);
            art.Box("Корпус",Vector3.zero,new Vector3(.62f,.22f,.48f),art.Deep,visual);
            art.Box("Бортовой огонь",new Vector3(0,0,.25f),new Vector3(.19f,.11f,.04f),art.Yellow,visual);
            rotors = new Transform[4];
            for (int i = 0; i < rotors.Length; i++)
            {
                float x = i % 2 == 0 ? -.48f : .48f;
                float z = i < 2 ? -.36f : .36f;
                art.Stretch("Стрела",Vector3.zero,new Vector3(x,.09f,z),.085f,art.Orange,visual);
                rotors[i] = art.Box("Пропеллер",new Vector3(x,.105f,z),new Vector3(.45f,.026f,.06f),art.Deep,visual).transform;
            }
            if (agent.isOnNavMesh) agent.SetDestination(waypoints[0]);
        }

        void Update()
        {
            if (visual == null) return;
            visual.localPosition = new Vector3(0,1.24f+Mathf.Sin(Time.time*3)*.12f,0);
            visual.localRotation = Quaternion.Euler(Mathf.Sin(Time.time*2)*7,0,Mathf.Cos(Time.time*2)*8);
            foreach (var rotor in rotors) rotor.Rotate(0,1000*Time.deltaTime,0);
            if (!agent.isOnNavMesh || agent.pathPending || agent.remainingDistance > .55f) return;
            current = (current+1)%waypoints.Length;
            agent.SetDestination(waypoints[current]);
        }
    }
}

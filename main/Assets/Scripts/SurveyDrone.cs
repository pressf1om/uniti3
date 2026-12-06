using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace LastDescent
{
    public sealed class SurveyDrone : MonoBehaviour
    {
        public bool Piloted => flightView != null;
        public float Altitude => visual.position.y;

        NavMeshAgent agent;
        Transform visual;
        Transform[] rotors;
        Vector3[] waypoints;
        int current;
        Camera flightView;
        Transform savedParent;
        Vector3 savedPosition;
        Quaternion savedRotation;
        float pitch;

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

        public void TakeControl(Camera view)
        {
            if (agent.isOnNavMesh) agent.isStopped = true;
            flightView = view;
            Transform cameraRoot = view.transform;
            savedParent = cameraRoot.parent;
            savedPosition = cameraRoot.localPosition;
            savedRotation = cameraRoot.localRotation;
            visual.rotation = Quaternion.Euler(0,transform.eulerAngles.y,0);
            Vector3 position = visual.position;
            position.y = Mathf.Max(2.1f,position.y);
            visual.position = position;
            pitch = 16;
            cameraRoot.SetParent(visual,false);
            cameraRoot.localPosition = new Vector3(0,.19f,.32f);
            cameraRoot.localRotation = Quaternion.Euler(pitch,0,0);
        }

        public void Fly()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            Vector2 look = (Mouse.current?.delta.ReadValue() ?? Vector2.zero)*(.105f*Expedition.Sensitivity);
            visual.Rotate(0,look.x,0,Space.World);
            pitch = Mathf.Clamp(pitch+look.y*(Expedition.InvertLook ? 1 : -1),-35,72);
            flightView.transform.localRotation = Quaternion.Euler(pitch,0,0);

            Vector2 move = Controls.Move;
            float lift = (keys.spaceKey.isPressed ? 1 : 0)-(keys.cKey.isPressed ? 1 : 0);
            Vector3 step = (visual.right*move.x+visual.forward*move.y)*7f+Vector3.up*lift*4f;
            Vector3 position = visual.position;
            Vector3 target = position+step*Time.deltaTime;
            target.x = Mathf.Clamp(target.x,-17,17);
            target.z = Mathf.Clamp(target.z,-16,16);
            target.y = Mathf.Clamp(target.y,1.65f,8.5f);
            Vector3 displacement = target-position;
            float distance = displacement.magnitude;
            if (distance > .001f && Physics.SphereCast(position,.48f,displacement/distance,out RaycastHit hit,distance,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                target = position+displacement/distance*Mathf.Max(0,hit.distance-.035f);
            visual.position = target;
        }

        public void ReturnToPatrol()
        {
            Transform cameraRoot = flightView.transform;
            cameraRoot.SetParent(savedParent,false);
            cameraRoot.localPosition = savedPosition;
            cameraRoot.localRotation = savedRotation;
            flightView = null;
            if (!agent.isOnNavMesh) return;
            Vector3 landing = new Vector3(visual.position.x,transform.position.y,visual.position.z);
            if (NavMesh.SamplePosition(landing,out NavMeshHit hit,2.5f,agent.areaMask)) agent.Warp(hit.position);
            agent.isStopped = false;
            agent.SetDestination(waypoints[current]);
        }

        void Update()
        {
            if (visual == null) return;
            foreach (var rotor in rotors) rotor.Rotate(0,1000*Time.deltaTime,0);
            if (Piloted) return;
            visual.localPosition = new Vector3(0,1.24f+Mathf.Sin(Time.time*3)*.12f,0);
            visual.localRotation = Quaternion.Euler(Mathf.Sin(Time.time*2)*7,0,Mathf.Cos(Time.time*2)*8);
            if (!agent.isOnNavMesh || agent.pathPending || agent.remainingDistance > .55f) return;
            current = (current+1)%waypoints.Length;
            agent.SetDestination(waypoints[current]);
        }
    }
}

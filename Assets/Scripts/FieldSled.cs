using UnityEngine;

namespace LastDescent
{
    public sealed class FieldSled : MonoBehaviour
    {
        public static readonly Vector3 Start = new(10.5f,.14f,1.0f);
        public static readonly Vector3 Gate = new(12,.12f,27);
        public bool Dragging { get; private set; }
        public bool Passenger { get; private set; }
        public bool Pushed { get; private set; }
        public float Speed => body.linearVelocity.magnitude;
        public bool AtGate => Vector3.Distance(body.position,Gate) < 3.75f;
        public Vector3 Position => body.position;
        Transform walker;
        Rigidbody body;
        LineRenderer rope;
        Vector3 pullPoint;

        public void Begin(SetDesign art,Transform player)
        {
            walker = player;
            transform.SetPositionAndRotation(Start,Quaternion.Euler(0,0,0));
            body = gameObject.AddComponent<Rigidbody>();
            body.mass = 17;
            body.linearDamping = 1.25f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints = RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0,.14f,0);
            box.size = new Vector3(1.04f,.4f,2.35f);
            ExpeditionVisuals.Sled(art,Vector3.zero,transform,true);
            rope = gameObject.AddComponent<LineRenderer>();
            rope.sharedMaterial = new Material(Resources.Load<Shader>("Shaders/Marker"));
            rope.startColor = rope.endColor = SetDesign.Hex("EC9F51");
            rope.widthMultiplier = .055f;
            rope.positionCount = 3;
            rope.enabled = false;
        }

        public void SetDragging(bool value)
        {
            Dragging = value;
            Pushed = false;
            rope.enabled = value;
        }

        public void AttachBoost(SetDesign art)
        {
            ImportedModels.Place("Аварийный ускоритель","Survival/bottle",new Vector3(.35f,.30f,-.66f),
                Quaternion.Euler(90,0,0),new Vector3(.73f,0,0),transform,art.Metal);
        }

        public void Turn(float direction)
        {
            if (Dragging || Pushed) return;
            body.MoveRotation(body.rotation*Quaternion.Euler(0,direction*96*Time.deltaTime,0));
        }

        public void Load()
        {
            Passenger = true;
            body.mass = 43;
        }

        public void Push()
        {
            if (!AtGate || Dragging || !Passenger) return;
            body.rotation = Quaternion.identity;
            body.linearVelocity = new Vector3(0,0,4.4f);
            Pushed = true;
        }

        void FixedUpdate()
        {
            if (!Dragging) return;
            Vector3 forward = Vector3.ProjectOnPlane(walker.forward,Vector3.up).normalized;
            pullPoint = walker.position-forward*2.8f;
            var offset = pullPoint-body.position;
            offset.y = 0;
            float tension = Mathf.Max(0,offset.magnitude-.34f);
            Vector3 desired = offset.normalized*Mathf.Min(tension*6,5.7f);
            body.linearVelocity = Vector3.MoveTowards(body.linearVelocity,new Vector3(desired.x,body.linearVelocity.y,desired.z),.73f);
            if (offset.sqrMagnitude > .25f)
                body.MoveRotation(Quaternion.RotateTowards(body.rotation,Quaternion.LookRotation(offset),290*Time.fixedDeltaTime));
        }

        void LateUpdate()
        {
            if (!Dragging) return;
            Vector3 hand = walker.position + Vector3.up*.94f + walker.right*.28f;
            Vector3 tail = transform.position + transform.forward*1.14f + Vector3.up*.19f;
            rope.SetPosition(0,tail);
            rope.SetPosition(1,Vector3.Lerp(tail,hand,.44f)+Vector3.down*.23f);
            rope.SetPosition(2,hand);
        }

        public void Recover()
        {
            SetDragging(false);
            body.position = Passenger ? new Vector3(11,.14f,3.2f) : Start;
            body.rotation = Quaternion.identity;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }
}

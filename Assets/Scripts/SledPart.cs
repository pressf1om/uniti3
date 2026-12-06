using UnityEngine;

namespace LastDescent
{
    public sealed class SledPart : Salvage
    {
        public SledPartKind Kind { get; private set; }
        public Vector3 Origin { get; private set; }
        public override string Label => fieldLabel ?? Expedition.PartName(Kind);
        string fieldLabel;
        public bool Buried { get; private set; }
        Rigidbody body;
        Collider hitbox;

        public void Configure(SledPartKind kind, Vector3 position, string displayName = null, bool buried = false)
        {
            Kind = kind;
            Origin = position;
            fieldLabel = displayName;
            Buried = buried;
            body = gameObject.AddComponent<Rigidbody>();
            body.mass = kind == SledPartKind.Frame ? 3 : 1;
            body.isKinematic = true;
            hitbox = gameObject.AddComponent<BoxCollider>();
            var box = (BoxCollider)hitbox;
            box.size = kind switch
            {
                SledPartKind.Frame => new Vector3(1.4f,.43f,1.9f),
                SledPartKind.Strap => new Vector3(1.2f,.29f,.43f),
                _ => new Vector3(.4f,.37f,2.35f)
            };
        }

        public void Unearth()
        {
            if (!Buried) return;
            Buried = false;
            transform.position += Vector3.up*.24f;
        }

        public override bool Fit(CrashSite site) => site.Install(this);

        public void Hold(Transform hand, bool faceForward = false)
        {
            body.isKinematic = true;
            hitbox.enabled = false;
            transform.SetParent(hand,false);
            transform.localPosition = faceForward ? Vector3.zero : new Vector3(.41f,-.43f,1.08f);
            transform.localRotation = Quaternion.Euler(15,Kind == SledPartKind.Frame ? 65 : 10,14);
        }

        public void Release(Vector3 position, Vector3 impulse)
        {
            transform.SetParent(null);
            transform.position = position;
            hitbox.enabled = true;
            body.isKinematic = false;
            body.linearVelocity = impulse;
        }

        public void ResetToOrigin()
        {
            transform.SetParent(null);
            transform.SetPositionAndRotation(Origin,Quaternion.Euler(0,35 + 47*(int)Kind,0));
            body.isKinematic = true;
            hitbox.enabled = true;
        }
    }
}

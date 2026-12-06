using System.Collections.Generic;
using UnityEngine;

namespace LastDescent
{
    public static class ImportedModels
    {
        readonly struct Model
        {
            public readonly GameObject Prefab;
            public readonly Bounds Bounds;
            public Model(GameObject prefab, Bounds bounds)
            {
                Prefab = prefab;
                Bounds = bounds;
            }
        }

        static readonly Dictionary<string,Model> Cache = new();
        static readonly Dictionary<string,Material> Materials = new();
        const string Root = "Models/";

        static Model Load(string id)
        {
            if (Cache.TryGetValue(id,out Model model)) return model;
            var prefab = Resources.Load<GameObject>(Root+id);
            if (prefab == null) throw new System.InvalidOperationException("Нет модели "+id);
            var instance = Object.Instantiate(prefab);
            var renderers = instance.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            instance.SetActive(false);
            Object.Destroy(instance);
            model = new Model(prefab,bounds);
            Cache.Add(id,model);
            return model;
        }

        public static GameObject Place(string label,string id,Vector3 point,Quaternion facing,Vector3 size,
            Transform parent = null,Material material = null)
        {
            var model = Load(id);
            var root = new GameObject(label);
            root.transform.SetParent(parent,false);
            root.transform.SetLocalPositionAndRotation(point,facing);
            Vector3 bounds = model.Bounds.size;
            Vector3 scale = size.y > 0 && size.z > 0
                ? new Vector3(size.x/bounds.x,size.y/bounds.y,size.z/bounds.z)
                : Vector3.one*(size.x/Mathf.Max(bounds.x,bounds.y,bounds.z));
            var instance = Object.Instantiate(model.Prefab,root.transform,false);
            instance.transform.localScale = Vector3.Scale(instance.transform.localScale,scale);
            Vector3 bottom = new(model.Bounds.center.x,model.Bounds.min.y,model.Bounds.center.z);
            instance.transform.localPosition -= Vector3.Scale(bottom,scale);
            if (material != null) Paint(instance,material);
            return root;
        }

        public static void SledPiece(Transform root,SledPartKind part)
        {
            string asset = part switch
            {
                SledPartKind.Frame => "frame",
                SledPartKind.LeftRunner => "left-runner",
                SledPartKind.RightRunner => "right-runner",
                _ => "strap"
            };
            var prefab = Resources.Load<GameObject>(Root+"Sled/"+asset);
            Paint(Object.Instantiate(prefab,root,false),Textured("Sled/sled_body_basecolor",.22f));
        }

        static void Paint(GameObject model,Material material)
        {
            foreach(var renderer in model.GetComponentsInChildren<Renderer>())
            {
                Material[] slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++) slots[i] = material;
                renderer.sharedMaterials = slots;
            }
        }

        public static Material Textured(string id,float gloss)
        {
            if (Materials.TryGetValue(id,out Material material)) return material;
            material = new Material(Shader.Find("Standard"))
            {
                mainTexture = Resources.Load<Texture2D>(Root+id),
                name = id
            };
            material.SetFloat("_Glossiness",gloss);
            Materials.Add(id,material);
            return material;
        }
    }
}

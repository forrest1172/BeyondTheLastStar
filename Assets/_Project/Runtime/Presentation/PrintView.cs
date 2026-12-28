using BeyondTheLastStar.Core.Survey;
using UnityEngine;

namespace BeyondTheLastStar.Presentation
{
    public sealed class PrintView
    {
        private readonly MeshFilter filter;
        private readonly MeshRenderer renderer;
        private Design current;
        private GameObject model, source;
        private Vector3 originalScale;
        private Transform lamp;
        private Renderer lens;
        private readonly MaterialPropertyBlock colors = new();

        private void BuildLamp()
        {
            lamp = new GameObject("Hand torch").transform;
            lamp.SetParent(filter.transform.parent, false);
            Renderer Ring(string name, float z, float diameter, float length, Color color)
            {
                var obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                obj.name = name;
                obj.GetComponent<Collider>().enabled = false;
                Object.Destroy(obj.GetComponent<Collider>());
                obj.transform.SetParent(lamp, false);
                obj.transform.localPosition = Vector3.forward * z;
                obj.transform.localRotation = Quaternion.Euler(90, 0, 0);
                obj.transform.localScale = new Vector3(diameter, length * .5f, diameter);
                var surface = obj.GetComponent<Renderer>();
                surface.sharedMaterial = renderer.sharedMaterial;
                surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                colors.SetColor("_BaseColor", color);
                surface.SetPropertyBlock(colors);
                return surface;
            }
            var graphite = new Color(.14f,.18f,.23f);
            var amber = new Color(1,.55f,.09f);
            Ring("Grip", -.03f, .068f, .21f, graphite);
            Ring("Tail", -.122f, .074f, .019f, amber);
            Ring("Collar", .057f, .091f, .036f, amber);
            Ring("Bezel", .095f, .11f, .063f, graphite);
            lens = Ring("Lens", .128f, .092f, .006f, Color.white);
        }

        public PrintView(Transform parent, Material material)
        {
            var item = new GameObject("Printed part");
            item.transform.SetParent(parent, false);
            filter = item.AddComponent<MeshFilter>();
            renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
        }

        public void Show(Design id, Vector3 point, bool dropped, Camera view = null, bool lit = false, GameObject prefab = null)
        {
            if (model && source != prefab) model.SetActive(false);
            if (prefab)
            {
                if (source != prefab)
                {
                    if (model) Object.Destroy(model);
                    source = prefab;
                    model = Object.Instantiate(prefab, filter.transform.parent);
                    originalScale = model.transform.localScale;
                    foreach (var light in model.GetComponentsInChildren<Light>(true)) light.enabled = false;
                    foreach (var col in model.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                }
                if (!model.activeSelf) model.SetActive(true);
                renderer.enabled = false;
                var pose = model.transform;
                bool rifle = id == Design.Vesper && view && !dropped;
                pose.localScale = originalScale * (rifle ? .72f : 1f);
                if (dropped) pose.SetPositionAndRotation(point, Quaternion.Euler(0,55,90));
                else if (view) pose.SetPositionAndRotation(view.transform.TransformPoint(.2f,rifle ? -.23f : -.18f,.36f),
                    view.transform.rotation * Quaternion.Euler(-4,-7,0));
                else
                {
                    pose.localPosition = new Vector3(.28f,.17f,.35f);
                    pose.localRotation = Quaternion.identity;
                }
                return;
            }
            bool torch = id == Design.Flashlight;
            renderer.enabled = !torch && id != Design.None;
            if (torch && !lamp) BuildLamp();
            if (lamp && lamp.gameObject.activeSelf != torch) lamp.gameObject.SetActive(torch);
            if (id == Design.None) return;
            if (torch)
            {
                if (dropped) lamp.SetPositionAndRotation(point - Vector3.up * .075f, Quaternion.Euler(0,55,0));
                else if (view) lamp.SetPositionAndRotation(view.transform.TransformPoint(.27f,-.19f,.42f),
                    view.transform.rotation * Quaternion.Euler(-8,-12,0));
                else
                {
                    lamp.localPosition = new Vector3(.29f,.18f,.32f);
                    lamp.localRotation = Quaternion.identity;
                }
                colors.SetColor("_BaseColor", lit && !dropped ? Color.white : new Color(.4f,.62f,.78f));
                lens.SetPropertyBlock(colors);
                return;
            }
            if (current != id)
            {
                current = id;
                var name = Blueprint.Get(id).File;
                filter.sharedMesh = Resources.Load<Mesh>("Prints/" + System.IO.Path.GetFileNameWithoutExtension(name));
                var tint = new MaterialPropertyBlock();
                tint.SetColor("_BaseColor", id == Design.Seal ? new Color(1,.48f,.04f) :
                    id == Design.Capsule ? new Color(.12f,.95f,.85f) : new Color(.35f,.55f,1));
                renderer.SetPropertyBlock(tint);
                filter.name = name;
            }
            if (dropped) filter.transform.SetPositionAndRotation(point, Quaternion.identity);
            else
            {
                filter.transform.localPosition = new Vector3(0,.1f,-.51f);
                filter.transform.localRotation = Quaternion.Euler(90,0,0);
            }
        }
    }
}

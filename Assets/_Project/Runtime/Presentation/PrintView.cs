using BeyondTheLastStar.Core.Survey;
using UnityEngine;

namespace BeyondTheLastStar.Presentation
{
    public sealed class PrintView
    {
        private readonly MeshFilter filter;
        private readonly MeshRenderer renderer;
        private Design current;

        public PrintView(Transform parent, Material material)
        {
            var item = new GameObject("Printed part");
            item.transform.SetParent(parent, false);
            filter = item.AddComponent<MeshFilter>();
            renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
        }

        public void Show(Design id, Vector3 point, bool dropped)
        {
            renderer.enabled = id != Design.None;
            if (id == Design.None) return;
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

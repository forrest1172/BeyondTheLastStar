using UnityEditor;
using UnityEngine;

namespace BeyondTheLastStar.Editor
{
    // Temporary corrections to the merged furniture until the source model is revised.
    // MeshFilters and MeshColliders reference the same imported mesh.
    internal sealed class KestrelFurniture : AssetPostprocessor
    {
        private void OnPostprocessModel(GameObject model)
        {
            if (!assetPath.Equals("Assets/_Project/Art/Ships/Kestrel/Models/Kestrel.fbx",
                System.StringComparison.OrdinalIgnoreCase)) return;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.name == "Command_Aft")
                {
                    Shift(filter.sharedMesh, new(-12,-.02f,-24), new(-10,1.4f,-19), 48,
                        new[] { 5, 8 }, p => p + Vector3.left * 1.45f);
                    Shift(filter.sharedMesh, new(-7.8f,-.02f,-23), new(-5,1,-20), 192,
                        new[] { 5 }, p => new Vector3(-6.12f + (p.x + 6.5f) * .68f, p.y, p.z));
                }
                if (filter.name == "Command_Mid")
                    Shift(filter.sharedMesh, new(-.1f,-.02f,-16.3f), new(2.5f,1.7f,-13.4f), 432,
                        new[] { 16, 6, 13, 0 }, p => p + Vector3.right * 1.85f);
                if (filter.name == "Command_Bow")
                    Shift(filter.sharedMesh, new(-18.8f,-.02f,36.8f), new(-17.1f,3.01f,40), 48,
                        new[] { 7, 9 }, p => new Vector3(-18.6f + (p.x + 18) * .3f, p.y,
                            34.35f + (p.z - 38.35f) * 1.55f));
            }
        }

        private static void Shift(Mesh mesh, Vector3 min, Vector3 max, int expected,
            int[] palette, System.Func<Vector3, Vector3> adjust)
        {
            var bounds = new Bounds();
            bounds.SetMinMax(min,max);
            var vertices = mesh.vertices;
            var uv = mesh.uv;
            var moved = new bool[vertices.Length];
            int count = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                // The Kestrel prefab turns the FBX axes into ship coordinates.
                var v = vertices[i];
                var p = new Vector3(-v.x,v.z,v.y);
                if (!bounds.Contains(p) || System.Array.IndexOf(palette, (int)(128 * uv[i].x)) < 0) continue;
                p = adjust(p);
                vertices[i] = new Vector3(-p.x,p.z,p.y);
                moved[i] = true;
                count++;
            }
            var triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                bool a = moved[triangles[i]];
                if (a != moved[triangles[i+1]] || a != moved[triangles[i+2]]) { count = -1; break; }
            }
            if (count != expected)
            {
                Debug.LogWarning($"Kestrel furniture changed in {mesh.name}. Skipped correction ({count}/{expected}).");
                return;
            }
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
        }
    }
}

using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace BeyondTheLastStar.Editor
{
    // Authored binary STL assets, millimetres, Y up. No runtime filesystem or network imports.
    [ScriptedImporter(1, "stl")]
    public sealed class PrintMeshImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            using var reader = new BinaryReader(File.OpenRead(context.assetPath));
            reader.BaseStream.Position = 80;
            uint count = reader.ReadUInt32();
            if (count == 0 || count > 20000 || reader.BaseStream.Length != 84 + 50L * count)
                throw new InvalidDataException("Expected a binary STL with 1 to 20000 triangles.");
            var points = new Vector3[count * 3];
            var indices = new int[points.Length];
            for (int i = 0; i < points.Length; i += 3)
            {
                reader.BaseStream.Position += 12;
                for (int v = i; v < i + 3; v++)
                {
                    points[v] = .001f * new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    indices[v] = v;
                }
                reader.ReadUInt16();
            }
            var mesh = new Mesh { name = Path.GetFileNameWithoutExtension(context.assetPath),
                vertices = points, triangles = indices };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            context.AddObjectToAsset("mesh", mesh);
            context.SetMainObject(mesh);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Qingming
{
    internal sealed class MeshBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<int> triangles = new List<int>();
        private readonly List<Color> colors = new List<Color>();

        internal void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            colors.Add(color);
            colors.Add(color);
            colors.Add(color);
        }

        internal void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
            colors.Add(color);
            colors.Add(color);
            colors.Add(color);
            colors.Add(color);
        }

        internal void AddBeveledPrism(Vector3 center, Vector3 size, float chamfer, Color color)
        {
            float hx = size.x * 0.5f;
            float hy = size.y * 0.5f;
            float hz = size.z * 0.5f;
            float c = Mathf.Min(chamfer, Mathf.Min(hx, hz) * 0.45f);
            Vector2[] ring =
            {
                new Vector2(-hx + c, -hz), new Vector2(hx - c, -hz),
                new Vector2(hx, -hz + c), new Vector2(hx, hz - c),
                new Vector2(hx - c, hz), new Vector2(-hx + c, hz),
                new Vector2(-hx, hz - c), new Vector2(-hx, -hz + c)
            };

            for (int i = 0; i < ring.Length; i++)
            {
                int next = (i + 1) % ring.Length;
                Vector3 bottom = center + new Vector3(ring[i].x, -hy, ring[i].y);
                Vector3 bottomNext = center + new Vector3(ring[next].x, -hy, ring[next].y);
                Vector3 top = center + new Vector3(ring[i].x, hy, ring[i].y);
                Vector3 topNext = center + new Vector3(ring[next].x, hy, ring[next].y);

                AddTriangle(center + Vector3.up * hy, topNext, top, Palette.Shade(color, 1.04f));
                AddTriangle(center - Vector3.up * hy, bottom, bottomNext, Palette.Shade(color, 0.72f));
                AddQuad(bottomNext, bottom, top, topNext, Palette.Shade(color, i < 4 ? 0.88f : 0.78f));
            }
        }

        internal Mesh Build(string name)
        {
            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetColors(colors);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        internal static Mesh VerticalQuad(string name, float width, float height)
        {
            Mesh mesh = new Mesh { name = name };
            mesh.vertices = new[]
            {
                new Vector3(-width * 0.5f, 0f, 0f),
                new Vector3(-width * 0.5f, height, 0f),
                new Vector3(width * 0.5f, height, 0f),
                new Vector3(width * 0.5f, 0f, 0f)
            };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        internal static Mesh HorizontalQuad(string name, float size)
        {
            float h = size * 0.5f;
            Mesh mesh = new Mesh { name = name };
            mesh.vertices = new[]
            {
                new Vector3(-h, 0f, -h), new Vector3(-h, 0f, h),
                new Vector3(h, 0f, h), new Vector3(h, 0f, -h)
            };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

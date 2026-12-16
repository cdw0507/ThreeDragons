using System.Collections.Generic;
using UnityEngine;

namespace ThreeDragons.UI
{
    // 로컬 XY 평면에서 -Z가 관객 쪽이다. 같은 부품의 표면은 메시 하나로 묶는다.
    internal sealed class TavernMesh
    {
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<Vector2> _uv = new List<Vector2>();
        private readonly List<int> _indices = new List<int>();

        private void Vertex(Vector3 p, Vector3 n, Color color, float u, float v)
        {
            _points.Add(p);
            _normals.Add(n);
            _colors.Add(color);
            _uv.Add(new Vector2(u, v));
        }

        private void Join()
        {
            int i = _points.Count - 4;
            _indices.Add(i); _indices.Add(i + 1); _indices.Add(i + 2);
            _indices.Add(i + 2); _indices.Add(i + 1); _indices.Add(i + 3);
        }

        public void Face(Vector3 center, Vector3 right, Vector3 up, Color c)
        {
            Vector3 n = Vector3.Cross(up, right).normalized;
            Vertex(center - right - up, n, c, 0, 0);
            Vertex(center + right - up, n, c, 1, 0);
            Vertex(center - right + up, n, c, 0, 1);
            Vertex(center + right + up, n, c, 1, 1);
            Join();
        }

        public void Box(float x, float y, float z, float width, float height, float depth, Color c)
        {
            var center = new Vector3(x, y, z);
            Vector3 a = Vector3.right * (width / 2);
            Vector3 b = Vector3.up * (height / 2);
            Vector3 d = Vector3.forward * (depth / 2);
            Face(center - d, a, b, c);
            Face(center + d, -a, b, c);
            Face(center + b, a, d, c);
            Face(center - b, a, -d, c);
            Face(center + a, d, b, c);
            Face(center - a, -d, b, c);
        }

        public static Vector3 Polar(float angle)
        {
            float rad = angle * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0);
        }

        public void Band(Vector3 center, float r0, float z0, float r1, float z1,
            Color c, float start = 0, float arc = 360, int count = 96)
        {
            for (int i = 0; i <= count; i++)
            {
                Vector3 radial = Polar(start + arc * i / count);
                Vector3 normal = (radial * (z1 - z0) + Vector3.back * (r1 - r0)).normalized;
                Vertex(center + radial * r0 + Vector3.forward * z0, normal, c, 0, 0);
                Vertex(center + radial * r1 + Vector3.forward * z1, normal, c, 1, 1);
                if (i > 0) Join();
            }
        }

        public void Orb(Vector3 center, float radius, Color color, int steps = 16)
        {
            for (int j = 0; j < steps; j++)
            {
                float a = j * Mathf.PI / steps;
                float b = (j + 1) * Mathf.PI / steps;
                Band(center, radius * Mathf.Sin(a), -radius * Mathf.Cos(a),
                    radius * Mathf.Sin(b), -radius * Mathf.Cos(b), color, 0, 360, steps * 2);
            }
        }

        public void Drum(float angle, float halfAngle, float radius, float halfWidth, Color c)
        {
            for (int i = 0; i <= 12; i++)
            {
                float v = i / 12f;
                Vector3 n = Quaternion.Euler(angle + (2 * v - 1) * halfAngle, 0, 0) * Vector3.back;
                Vector3 side = Vector3.right * halfWidth;
                Vertex(n * radius - side, n, c, 0, v);
                Vertex(n * radius + side, n, c, 1, v);
                if (i > 0) Join();
            }
        }

        public Mesh Build()
        {
            var mesh = new Mesh { name = "Tavern surface" };
            mesh.SetVertices(_points);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            mesh.SetUVs(0, _uv);
            mesh.SetTriangles(_indices, 0);
            return mesh;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>程序化生成 3D 赛道：中心线、路面、路肩、草地、起跑线和路边装饰。</summary>
    public class TrackBuilder : MonoBehaviour
    {
        public Vector3[] points;
        public Vector3[] tangents;
        public Vector3[] rights;
        public float[] curves;
        public float spacing = GameData.StepLength;
        public float Length { get; private set; }
        public int Count => points != null ? points.Length : 0;

        private static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();

        public static Material FlatMaterial()
        {
            const string key = "__flat";
            if (MatCache.TryGetValue(key, out var m) && m != null) return m;
            var sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            MatCache[key] = m;
            return m;
        }

        public void Build(GameData.TrackDef def, Transform parent)
        {
            var rawPoints = new List<Vector3>();
            var rawCurves = new List<float>();
            float heading = 0f, y = 0f;
            Vector3 p = Vector3.zero;
            foreach (var b in def.blocks)
            {
                for (int i = 0; i < b.steps; i++)
                {
                    float t = (i + 0.5f) / Mathf.Max(1, b.steps);
                    rawPoints.Add(p);
                    rawCurves.Add(b.curve * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.95f + b.curve * 0.05f);
                    heading += b.curve * GameData.CurveRate;
                    y += b.hill * GameData.HillRate * Mathf.Sin(t * Mathf.PI);
                    p += new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading)) * spacing;
                }
            }
            int n = rawPoints.Count;
            points = new Vector3[n]; tangents = new Vector3[n]; rights = new Vector3[n]; curves = new float[n];
            Length = n * spacing;
            for (int i = 0; i < n; i++)
            {
                points[i] = rawPoints[i];
                var prev = rawPoints[(i - 1 + n) % n];
                var next = rawPoints[(i + 1) % n];
                var t = (next - prev);
                t.y = 0f;
                if (t.sqrMagnitude < 1e-4f) t = Vector3.forward;
                tangents[i] = t.normalized;
                rights[i] = Vector3.Cross(Vector3.up, tangents[i]).normalized;
                curves[i] = rawCurves[i];
            }
            BuildMeshes(def, parent);
            BuildProps(def, parent);
        }

        public float Wrap(float s)
        {
            if (Length <= 0f) return 0f;
            return ((s % Length) + Length) % Length;
        }

        private void Sample(float s, out int i0, out int i1, out float f)
        {
            float w = Wrap(s) / spacing;
            i0 = Mathf.FloorToInt(w) % Mathf.Max(1, Count);
            i1 = (i0 + 1) % Mathf.Max(1, Count);
            f = w - Mathf.Floor(w);
        }

        public Vector3 PointAt(float s)
        {
            Sample(s, out int i0, out int i1, out float f);
            return Vector3.Lerp(points[i0], points[i1], f);
        }

        public Vector3 TangentAt(float s)
        {
            Sample(s, out int i0, out int i1, out float f);
            return Vector3.Slerp(tangents[i0], tangents[i1], f).normalized;
        }

        public Vector3 RightAt(float s)
        {
            Sample(s, out int i0, out int i1, out float f);
            return Vector3.Slerp(rights[i0], rights[i1], f).normalized;
        }

        public Vector3 PosAt(float s, float xNorm, float height = 0f)
        {
            return PointAt(s) + RightAt(s) * (xNorm * GameData.RoadHalfWidth) + Vector3.up * height;
        }

        public Quaternion RotationAt(float s)
        {
            return Quaternion.LookRotation(TangentAt(s), Vector3.up);
        }

        public float CurveAt(float s)
        {
            Sample(s, out int i0, out int i1, out float f);
            return Mathf.Lerp(curves[i0], curves[i1], f);
        }

        public float AvgCurveAhead(float s, float range = 28f)
        {
            float sum = 0f;
            for (int k = 1; k <= 4; k++) sum += CurveAt(s + range * k / 4f);
            return sum / 4f;
        }

        // ---------- Mesh helpers ----------
        private class MeshBuf
        {
            public List<Vector3> v = new List<Vector3>();
            public List<Color> c = new List<Color>();
            public List<int> t = new List<int>();
            public void Quad(Vector3 a, Vector3 b, Vector3 c1, Vector3 d, Color col)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c1); v.Add(d);
                c.Add(col); c.Add(col); c.Add(col); c.Add(col);
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }
            public void ToMesh(string name, Transform parent)
            {
                if (v.Count == 0) return;
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var mesh = new Mesh { name = name };
                if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(t, 0);
                mesh.RecalculateBounds();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = FlatMaterial();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        private Vector3 Off(int i, float lateral, float up) => points[i] + rights[i] * lateral + Vector3.up * up;
        private Vector3 OffAt(int i, int j, float lat, float up) => Vector3.Lerp(Off(i, lat, up), Off(j, lat, up), 0f);

        private void BuildMeshes(GameData.TrackDef def, Transform parent)
        {
            var road = new MeshBuf(); var curbs = new MeshBuf(); var ground = new MeshBuf(); var lanes = new MeshBuf(); var checker = new MeshBuf();
            const float halfW = GameData.RoadHalfWidth;
            for (int i = 0; i < Count; i++)
            {
                int j = (i + 1) % Count;
                Color rc = ((i / 4) % 2 == 0) ? def.road : def.roadAlt;
                Color gc = ((i / 4) % 2 == 0) ? def.ground : def.groundAlt;
                // 草地（左右两条宽带）
                ground.Quad(Off(i, -halfW - 60f, -0.06f), Off(i, -halfW - 0.9f, -0.06f), Off(j, -halfW - 0.9f, -0.06f), Off(j, -halfW - 60f, -0.06f), gc);
                ground.Quad(Off(i, halfW + 0.9f, -0.06f), Off(i, halfW + 60f, -0.06f), Off(j, halfW + 60f, -0.06f), Off(j, halfW + 0.9f, -0.06f), gc);
                // 路面
                road.Quad(Off(i, -halfW, 0f), Off(i, halfW, 0f), Off(j, halfW, 0f), Off(j, -halfW, 0f), rc);
                // 路肩（红白交替）
                Color cc = ((i / 4) % 2 == 0) ? def.curbA : def.curbB;
                curbs.Quad(Off(i, -halfW - 0.9f, 0.01f), Off(i, -halfW, 0.01f), Off(j, -halfW, 0.01f), Off(j, -halfW - 0.9f, 0.01f), cc);
                curbs.Quad(Off(i, halfW, 0.01f), Off(i, halfW + 0.9f, 0.01f), Off(j, halfW + 0.9f, 0.01f), Off(j, halfW, 0.01f), cc);
                // 三条车道虚线
                if (i % 8 < 4)
                {
                    Color lc = new Color(1f, 1f, 1f, 0.92f);
                    foreach (float off in new[] { -halfW * 0.36f, halfW * 0.36f })
                    {
                        lanes.Quad(Off(i, off - 0.13f, 0.02f), Off(i, off + 0.13f, 0.02f), Off(j, off + 0.13f, 0.02f), Off(j, off - 0.13f, 0.02f), lc);
                    }
                }
                // 起跑 / 终点黑白格（前 3 段）
                if (i < 3)
                {
                    int cols = 10;
                    for (int c = 0; c < cols; c++)
                    {
                        float x0 = Mathf.Lerp(-halfW, halfW, c / (float)cols), x1 = Mathf.Lerp(-halfW, halfW, (c + 1) / (float)cols);
                        Color fc = ((c + i) % 2 == 0) ? new Color(0.98f, 0.97f, 1f) : new Color(0.08f, 0.07f, 0.16f);
                        checker.Quad(Off(i, x0, 0.03f), Off(i, x1, 0.03f), Off(j, x1, 0.03f), Off(j, x0, 0.03f), fc);
                    }
                }
            }
            road.ToMesh("Road", parent);
            curbs.ToMesh("Curbs", parent);
            ground.ToMesh("Ground", parent);
            lanes.ToMesh("LaneMarks", parent);
            checker.ToMesh("StartLine", parent);
        }

        private void BuildProps(GameData.TrackDef def, Transform parent)
        {
            var root = new GameObject("Props");
            root.transform.SetParent(parent, false);
            int idx = 0;
            for (int i = 6; i < Count; i += 7)
            {
                float side = (idx % 2 == 0) ? 1f : -1f;
                float lateral = side * (GameData.RoadHalfWidth + 4.5f + (idx % 3) * 1.6f);
                Vector3 ground = points[i] + rights[i] * lateral;
                float h = 1.8f + (idx % 4) * 0.7f;
                MakePrimitive(PrimitiveType.Cylinder, "PropTrunk", root.transform, ground + Vector3.up * (h * 0.5f), new Vector3(0.28f, h * 0.5f, 0.28f), def.propB * 0.5f);
                PrimitiveType crownType = (idx % 3 == 0) ? PrimitiveType.Cube : PrimitiveType.Sphere;
                float cs = (idx % 3 == 0) ? 2.1f : 2.6f;
                MakePrimitive(crownType, "PropCrown", root.transform, ground + Vector3.up * (h + 1.1f), new Vector3(cs, cs * (idx % 3 == 0 ? 1f : 0.9f), cs), (idx % 2 == 0) ? def.propA : def.propB);
                if (idx % 2 == 0)
                {
                    MakePrimitive(PrimitiveType.Cylinder, "Cone", root.transform, points[i] + rights[i] * (side * (GameData.RoadHalfWidth + 1.7f)) + Vector3.up * 0.45f, new Vector3(0.35f, 0.45f, 0.35f), def.curbA);
                }
                idx++;
            }
        }

        /// <summary>用内置网格创建“纯视觉”几何体，不引入 Collider / Physics 模块，避免 WebGL 构建被裁剪后报错。</summary>
        public static GameObject MakePrimitive(PrimitiveType type, string name, Transform parent, Vector3 worldPos, Vector3 scale, Color color, Quaternion? rotation = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.localScale = scale;
            if (rotation.HasValue) go.transform.rotation = rotation.Value;
            string meshName = "Cube.fbx";
            if (type == PrimitiveType.Sphere) meshName = "Sphere.fbx";
            else if (type == PrimitiveType.Cylinder) meshName = "Cylinder.fbx";
            else if (type == PrimitiveType.Capsule) meshName = "Capsule.fbx";
            var mesh = Resources.GetBuiltinResource<Mesh>(meshName);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = new Material(FlatMaterial()) { color = color };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        public static void Tint(GameObject go, Color c)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            var mat = new Material(FlatMaterial()) { color = c };
            r.sharedMaterial = mat;
        }
    }
}

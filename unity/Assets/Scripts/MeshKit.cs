using System;
using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>
    /// 程序化建模工具箱：超椭球、旋转体、圆环、管道扫掠、挤出多边形、宝石切面等 Q 版圆润造型，
    /// 以及把大量部件按顶点色合并成单个网格的 MeshBuilder（一次 DrawCall 渲染一个完整模型）。
    /// </summary>
    public static class MeshKit
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static void ClearCache() { Cache.Clear(); }

        /// <summary>带符号的幂（超椭球参数方程用）。</summary>
        public static float PS(float x, float e)
        {
            return x >= 0f ? Mathf.Pow(x, e) : -Mathf.Pow(-x, e);
        }

        // ==================== 网格生成基础 ====================
        private static Mesh Grid(string key, int uSeg, int vSeg, bool wrapU, Func<float, float, Vector3> f, Func<float, float, Vector2> uv = null)
        {
            if (Cache.TryGetValue(key, out var hit) && hit != null) return hit;
            int nu = uSeg + 1, nv = vSeg + 1;
            var verts = new Vector3[nu * nv];
            var norms = new Vector3[nu * nv];
            var uvs = new Vector2[nu * nv];
            const float e = 0.012f;
            for (int j = 0; j < nv; j++)
            {
                float v = j / (float)vSeg;
                for (int i = 0; i < nu; i++)
                {
                    float u = i / (float)uSeg;
                    Vector3 p = f(u, v);
                    int idx = j * nu + i;
                    verts[idx] = p;
                    float u0 = wrapU ? u - e : Mathf.Max(0f, u - e);
                    float u1 = wrapU ? u + e : Mathf.Min(1f, u + e);
                    Vector3 du = f(u1, v) - f(u0, v);
                    Vector3 dv = f(u, Mathf.Min(1f, v + e)) - f(u, Mathf.Max(0f, v - e));
                    Vector3 n = Vector3.Cross(du, dv);
                    if (n.sqrMagnitude < 1e-14f)
                        n = (v < 0.5f ? -1f : 1f) * Vector3.up;
                    norms[idx] = n.normalized;
                    uvs[idx] = uv != null ? uv(u, v) : new Vector2(u, v);
                }
            }
            var tris = new int[uSeg * vSeg * 6];
            int k = 0;
            for (int j = 0; j < vSeg; j++)
            {
                for (int i = 0; i < uSeg; i++)
                {
                    int a = j * nu + i, b = a + 1, c = a + nu, d = c + 1;
                    tris[k++] = a; tris[k++] = b; tris[k++] = c;
                    tris[k++] = b; tris[k++] = d; tris[k++] = c;
                }
            }
            var m = new Mesh { name = key };
            if (verts.Length > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.vertices = verts; m.normals = norms; m.uv = uvs; m.triangles = tris;
            m.RecalculateBounds();
            Cache[key] = m;
            return m;
        }

        // ==================== 基础体 ====================
        /// <summary>超椭球（直径 1，中心原点）。e=1 为球；e≈0.35 为圆角方垫；e≈0.8~0.95 为软蛋形。</summary>
        public static Mesh SuperEllipsoid(float e1, float e2, int lon = 20, int lat = 14)
        {
            string key = "se" + e1.ToString("F2") + "_" + e2.ToString("F2") + "_" + lon + "_" + lat;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            return Grid(key, lon, lat, true, (u, v) =>
            {
                float latA = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, v);
                float lonA = u * Mathf.PI * 2f;
                float cv = PS(Mathf.Cos(latA), e1), sv = PS(Mathf.Sin(latA), e1);
                return new Vector3(cv * PS(Mathf.Cos(lonA), e2) * 0.5f, sv * 0.5f, cv * PS(Mathf.Sin(lonA), e2) * 0.5f);
            });
        }

        public static Mesh Sphere(int lon = 18, int lat = 12) => SuperEllipsoid(1f, 1f, lon, lat);
        public static Mesh SoftBox(int seg = 18) => SuperEllipsoid(0.36f, 0.36f, seg, seg);
        public static Mesh Cushion(int seg = 18) => SuperEllipsoid(0.55f, 0.55f, seg, seg);
        public static Mesh Egg(int seg = 18) => SuperEllipsoid(0.86f, 0.94f, seg, seg);
        public static Mesh Blob(int seg = 16) => SuperEllipsoid(0.8f, 0.86f, seg, seg);

        private static Mesh quadMesh;

        /// <summary>1x1 面片，正面朝本地 -Z（LookRotation(朝向反方向) 使其面向观察者）。</summary>
        public static Mesh QuadMesh()
        {
            if (quadMesh != null) return quadMesh;
            const float h = 0.5f;
            var mesh = new Mesh { name = "M80Quad" };
            mesh.SetVertices(new List<Vector3> { new Vector3(-h, -h, 0f), new Vector3(-h, h, 0f), new Vector3(h, h, 0f), new Vector3(h, -h, 0f) });
            mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
            mesh.SetNormals(new List<Vector3> { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateBounds();
            quadMesh = mesh;
            return quadMesh;
        }

        // ==================== 轮廓 / 路径工具 ====================
        /// <summary>Catmull-Rom 平滑二维轮廓（可用于旋转体母线）。</summary>
        public static Vector2[] SmoothProfile(Vector2[] p, int subdiv)
        {
            if (subdiv <= 1 || p.Length < 3) return p;
            var res = new List<Vector2>();
            int n = p.Length;
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 p0 = p[Mathf.Max(0, i - 1)], p1 = p[i], p2 = p[i + 1], p3 = p[Mathf.Min(n - 1, i + 2)];
                for (int s = 0; s < subdiv; s++)
                {
                    float t = s / (float)subdiv, t2 = t * t, t3 = t2 * t;
                    Vector2 q = 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
                    res.Add(new Vector2(Mathf.Max(0.0006f, q.x), q.y));
                }
            }
            res.Add(p[n - 1]);
            return res.ToArray();
        }

        /// <summary>按弧长均匀重采样母线，使旋转体 UV 的 v 与长度成正比（贴图不被拉伸）。</summary>
        public static Vector2[] ResampleProfile(Vector2[] p, int count)
        {
            var res = new Vector2[count];
            var acc = new float[p.Length];
            for (int i = 1; i < p.Length; i++) acc[i] = acc[i - 1] + Vector2.Distance(p[i - 1], p[i]);
            float total = Mathf.Max(0.0001f, acc[p.Length - 1]);
            int seg = 0;
            for (int k = 0; k < count; k++)
            {
                float d = total * k / (count - 1);
                while (seg < p.Length - 2 && acc[seg + 1] < d) seg++;
                float len = Mathf.Max(0.0001f, acc[seg + 1] - acc[seg]);
                res[k] = Vector2.Lerp(p[seg], p[seg + 1], Mathf.Clamp01((d - acc[seg]) / len));
            }
            return res;
        }

        /// <summary>三维 Catmull-Rom 平滑路径。</summary>
        public static Vector3[] Curve(Vector3[] p, int subdiv, bool closed = false)
        {
            if (subdiv <= 1 || p.Length < 2) return p;
            int n = p.Length;
            var res = new List<Vector3>();
            int segs = closed ? n : n - 1;
            for (int i = 0; i < segs; i++)
            {
                Vector3 p0 = closed ? p[(i - 1 + n) % n] : p[Mathf.Max(0, i - 1)];
                Vector3 p1 = p[i % n];
                Vector3 p2 = p[(i + 1) % n];
                Vector3 p3 = closed ? p[(i + 2) % n] : p[Mathf.Min(n - 1, i + 2)];
                for (int s = 0; s < subdiv; s++)
                {
                    float t = s / (float)subdiv, t2 = t * t, t3 = t2 * t;
                    res.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            if (closed) res.Add(p[0]);
            else res.Add(p[n - 1]);
            return res.ToArray();
        }

        /// <summary>圆弧取点：center + (cos a * axisA + sin a * axisB) * radius，角度为度。</summary>
        public static Vector3[] Arc(Vector3 center, Vector3 axisA, Vector3 axisB, float radius, float a0Deg, float a1Deg, int seg)
        {
            var res = new Vector3[seg + 1];
            Vector3 ra = axisA.normalized * radius, rb = axisB.normalized * radius;
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(a0Deg, a1Deg, i / (float)seg);
                res[i] = center + ra * Mathf.Cos(a) + rb * Mathf.Sin(a);
            }
            return res;
        }

        // ==================== 旋转体 ====================
        /// <summary>绕 Y 轴旋转 profile（x=半径，y=高度）；subdiv 用 Catmull-Rom 平滑母线。</summary>
        public static Mesh Lathe(string key, Vector2[] profile, int seg = 20, int subdiv = 3)
        {
            string k = "la_" + key + "_" + seg + "_" + subdiv;
            if (Cache.TryGetValue(k, out var m) && m != null) return m;
            Vector2[] prof = SmoothProfile(profile, subdiv);
            return Grid(k, seg, prof.Length - 1, true, (u, v) =>
            {
                float f = v * (prof.Length - 1);
                int i0 = Mathf.Min(prof.Length - 2, Mathf.FloorToInt(f));
                Vector2 pr = Vector2.Lerp(prof[i0], prof[i0 + 1], f - i0);
                float r = Mathf.Max(0.0006f, pr.x);
                float a = u * Mathf.PI * 2f;
                return new Vector3(Mathf.Cos(a) * r, pr.y, Mathf.Sin(a) * r);
            });
        }

        /// <summary>按弧长均匀采样母线的旋转体（UV 的 v 与长度成正比，适合贴窗格贴图）。</summary>
        public static Mesh LatheEven(string key, Vector2[] profile, int seg, int samples)
        {
            string k = "le_" + key + "_" + seg + "_" + samples;
            if (Cache.TryGetValue(k, out var m) && m != null) return m;
            Vector2[] prof = ResampleProfile(profile, samples);
            return Grid(k, seg, prof.Length - 1, true, (u, v) =>
            {
                float f = v * (prof.Length - 1);
                int i0 = Mathf.Min(prof.Length - 2, Mathf.FloorToInt(f));
                Vector2 pr = Vector2.Lerp(prof[i0], prof[i0 + 1], f - i0);
                float r = Mathf.Max(0.0006f, pr.x);
                float a = u * Mathf.PI * 2f;
                return new Vector3(Mathf.Cos(a) * r, pr.y, Mathf.Sin(a) * r);
            });
        }

        /// <summary>圆环：主半径 R，管半径 r，位于 XZ 平面（绕 Y 轴）。</summary>
        public static Mesh Torus(float R, float r, int seg = 20, int side = 10)
        {
            string k = "tor_" + R.ToString("F2") + "_" + r.ToString("F2") + "_" + seg + "_" + side;
            if (Cache.TryGetValue(k, out var m) && m != null) return m;
            return Grid(k, seg, side, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, b = v * Mathf.PI * 2f;
                float rr = R + r * Mathf.Cos(b);
                return new Vector3(Mathf.Cos(a) * rr, r * Mathf.Sin(b), Mathf.Sin(a) * rr);
            });
        }

        /// <summary>胶囊：半径 radius，中段直线长 straight，轴为 Y，总高 straight + 2*radius。</summary>
        public static Mesh Capsule(float radius = 0.5f, float straight = 1f, int seg = 16)
        {
            string key = "cap_" + radius.ToString("F2") + "_" + straight.ToString("F2");
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            var prof = new Vector2[9];
            for (int i = 0; i < 4; i++)
            {
                float a = -Mathf.PI * 0.5f + i / 3f * Mathf.PI * 0.5f;
                prof[i] = new Vector2(Mathf.Max(0.0006f, Mathf.Cos(a) * radius), -straight * 0.5f + Mathf.Sin(a) * radius);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = i / 4f * Mathf.PI * 0.5f;
                prof[4 + i] = new Vector2(Mathf.Max(0.0006f, Mathf.Cos(a) * radius), straight * 0.5f + Mathf.Sin(a) * radius);
            }
            return Lathe(key, prof, seg, 2);
        }

        /// <summary>软圆锥：底面半径 0.5（直径 1）在 y=0，顶点在 (0,1,0)。</summary>
        public static Mesh Cone(int seg = 14)
        {
            string key = "cone_" + seg;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            return Lathe(key, new[]
            {
                new Vector2(0.0006f, 0f), new Vector2(0.5f, 0f), new Vector2(0.44f, 0.22f), new Vector2(0.28f, 0.55f), new Vector2(0.0006f, 1f)
            }, seg, 3);
        }

        /// <summary>水滴 / 火苗：底端细、下端饱满、顶端尖，高 1，底在 y=0。</summary>
        public static Mesh Flame(int seg = 12)
        {
            string key = "flame_" + seg;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            return Lathe(key, new[]
            {
                new Vector2(0.0006f, 0f), new Vector2(0.22f, 0.06f), new Vector2(0.5f, 0.3f), new Vector2(0.4f, 0.62f), new Vector2(0.16f, 0.86f), new Vector2(0.0006f, 1f)
            }, seg, 2);
        }

        /// <summary>切面宝石 / 冰晶：腰部半径 0.5 在 y=0，上尖端 topH，下尖端 -botH；平面着色（硬边）。</summary>
        public static Mesh Gem(int sides = 6, float topH = 0.7f, float botH = 0.9f)
        {
            string key = "gem_" + sides + "_" + topH.ToString("F2") + "_" + botH.ToString("F2");
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var c = new List<Color>();
            var tr = new List<int>();
            var ring = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                ring[i] = new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f);
            }
            Vector3 top = new Vector3(0f, topH, 0f), bot = new Vector3(0f, -botH, 0f);
            Action<Vector3, Vector3, Vector3> tri = (a, b, cpt) =>
            {
                int i0 = v.Count;
                Vector3 nn = Vector3.Cross(b - a, cpt - a).normalized;
                v.Add(a); v.Add(b); v.Add(cpt);
                n.Add(nn); n.Add(nn); n.Add(nn);
                c.Add(Color.white); c.Add(Color.white); c.Add(Color.white);
                tr.Add(i0); tr.Add(i0 + 1); tr.Add(i0 + 2);
            };
            for (int i = 0; i < sides; i++)
            {
                Vector3 r0 = ring[i], r1 = ring[(i + 1) % sides];
                tri(top, r1, r0);
                tri(bot, r0, r1);
            }
            var mesh = new Mesh { name = key };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetTriangles(tr, 0);
            mesh.RecalculateBounds();
            Cache[key] = mesh;
            return mesh;
        }

        // ==================== 轮廓多边形 ====================
        public static Vector2[] CirclePts(float r, int n = 24)
        {
            var p = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                p[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            return p;
        }

        /// <summary>二维闭合 Catmull-Rom 圆角（用于把星形 / 心形等圆润化）。</summary>
        public static Vector2[] SmoothClosed(Vector2[] p, int sub)
        {
            if (sub <= 1) return p;
            int n = p.Length;
            var res = new List<Vector2>(n * sub);
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = p[(i - 1 + n) % n], p1 = p[i], p2 = p[(i + 1) % n], p3 = p[(i + 2) % n];
                for (int s = 0; s < sub; s++)
                {
                    float t = s / (float)sub, t2 = t * t, t3 = t2 * t;
                    res.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            return res.ToArray();
        }

        public static Vector2[] StarPts(int points, float outer, float inner, int round = 3)
        {
            var raw = new Vector2[points * 2];
            for (int i = 0; i < points * 2; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / points;
                float r = (i % 2 == 0) ? outer : inner;
                raw[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            return round > 1 ? SmoothClosed(raw, round) : raw;
        }

        public static Vector2[] HeartPts(int n = 32, float size = 1f, int round = 0)
        {
            var raw = new Vector2[n];
            float k = size / 17f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n * Mathf.PI * 2f;
                float x = 16f * Mathf.Pow(Mathf.Sin(t), 3f);
                float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                raw[i] = new Vector2(x * k, y * k);
            }
            return round > 1 ? SmoothClosed(raw, round) : raw;
        }

        /// <summary>扇形（圆心 + 圆弧），总圆心角 2*halfAngleDeg。</summary>
        public static Vector2[] FanPts(float radius, float halfAngleDeg, int n = 14)
        {
            var p = new Vector2[n + 1];
            p[0] = Vector2.zero;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(-halfAngleDeg, halfAngleDeg, i / (float)(n - 1));
                p[1 + i] = new Vector2(Mathf.Sin(a) * radius, Mathf.Cos(a) * radius);
            }
            return p;
        }

        /// <summary>挤出多边形（带倒角），正面 +Z，厚度 depth，轮廓需可被重心扇形三角化（星形 / 凸多边形）。</summary>
        public static Mesh Extrude(string key, Vector2[] poly, float depth, float bevel = 0.035f, bool smoothWall = true)
        {
            string k = "ex_" + key + "_" + depth.ToString("F3") + "_" + bevel.ToString("F3") + (smoothWall ? "s" : "f");
            if (Cache.TryGetValue(k, out var m) && m != null) return m;
            int n = poly.Length;
            float area = 0f;
            for (int i = 0; i < n; i++) { var a = poly[i]; var b = poly[(i + 1) % n]; area += a.x * b.y - b.x * a.y; }
            float sgn = area >= 0f ? 1f : -1f;

            Vector2 cen = Vector2.zero;
            for (int i = 0; i < n; i++) cen += poly[i];
            cen /= n;

            float half = depth * 0.5f;
            float bv = Mathf.Min(bevel, Mathf.Min(half * 0.9f, 0.2f));
            var outN = new Vector2[n];
            var inset = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 pPrev = poly[(i - 1 + n) % n], pCur = poly[i], pNext = poly[(i + 1) % n];
                Vector2 e0 = pCur - pPrev, e1 = pNext - pCur;
                Vector2 n0 = new Vector2(e0.y, -e0.x) * sgn, n1 = new Vector2(e1.y, -e1.x) * sgn;
                float l0 = Mathf.Max(0.0001f, n0.magnitude), l1 = Mathf.Max(0.0001f, n1.magnitude);
                Vector2 nn = n0 / l0 + n1 / l1;
                if (nn.sqrMagnitude < 1e-8f) nn = n0 / l0;
                outN[i] = nn.normalized;
                Vector2 toC = cen - pCur;
                float len = Mathf.Max(0.0001f, toC.magnitude);
                inset[i] = pCur + toC / len * Mathf.Min(bv, len * 0.45f);
            }

            var v = new List<Vector3>();
            var nr = new List<Vector3>();
            var tr = new List<int>();
            int AddV(Vector3 pos, Vector3 normal) { v.Add(pos); nr.Add(normal); return v.Count - 1; }

            // 前后面（顶点独立，硬边）
            int cf = AddV(new Vector3(cen.x, cen.y, half), Vector3.forward);
            int[] fa = new int[n];
            for (int i = 0; i < n; i++) fa[i] = AddV(new Vector3(inset[i].x, inset[i].y, half), Vector3.forward);
            for (int i = 0; i < n; i++)
            {
                if (sgn > 0f) { tr.Add(cf); tr.Add(fa[i]); tr.Add(fa[(i + 1) % n]); }
                else { tr.Add(cf); tr.Add(fa[(i + 1) % n]); tr.Add(fa[i]); }
            }
            int cb = AddV(new Vector3(cen.x, cen.y, -half), Vector3.back);
            int[] da = new int[n];
            for (int i = 0; i < n; i++) da[i] = AddV(new Vector3(inset[i].x, inset[i].y, -half), Vector3.back);
            for (int i = 0; i < n; i++)
            {
                if (sgn > 0f) { tr.Add(cb); tr.Add(da[(i + 1) % n]); tr.Add(da[i]); }
                else { tr.Add(cb); tr.Add(da[i]); tr.Add(da[(i + 1) % n]); }
            }
            // 前倒角（A-B）
            {
                var a = new int[n]; var b = new int[n];
                for (int i = 0; i < n; i++)
                {
                    Vector3 n2 = new Vector3(outN[i].x, outN[i].y, 0f);
                    a[i] = AddV(new Vector3(inset[i].x, inset[i].y, half), (n2 + Vector3.forward).normalized);
                    b[i] = AddV(new Vector3(poly[i].x, poly[i].y, half - bv), n2);
                }
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    if (sgn > 0f) { tr.Add(a[i]); tr.Add(b[i]); tr.Add(b[j]); tr.Add(a[i]); tr.Add(b[j]); tr.Add(a[j]); }
                    else { tr.Add(a[i]); tr.Add(b[j]); tr.Add(b[i]); tr.Add(a[i]); tr.Add(a[j]); tr.Add(b[j]); }
                }
            }
            // 侧壁（B-C）
            {
                var b = new int[n]; var c = new int[n];
                for (int i = 0; i < n; i++)
                {
                    Vector3 n2 = new Vector3(outN[i].x, outN[i].y, 0f);
                    b[i] = AddV(new Vector3(poly[i].x, poly[i].y, half - bv), n2);
                    c[i] = AddV(new Vector3(poly[i].x, poly[i].y, -(half - bv)), n2);
                }
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    if (sgn > 0f) { tr.Add(b[i]); tr.Add(c[i]); tr.Add(c[j]); tr.Add(b[i]); tr.Add(c[j]); tr.Add(b[j]); }
                    else { tr.Add(b[i]); tr.Add(c[j]); tr.Add(c[i]); tr.Add(b[i]); tr.Add(b[j]); tr.Add(c[j]); }
                }
            }
            // 后倒角（C-D）
            {
                var c = new int[n]; var d = new int[n];
                for (int i = 0; i < n; i++)
                {
                    Vector3 n2 = new Vector3(outN[i].x, outN[i].y, 0f);
                    c[i] = AddV(new Vector3(poly[i].x, poly[i].y, -(half - bv)), n2);
                    d[i] = AddV(new Vector3(inset[i].x, inset[i].y, -half), (n2 + Vector3.back).normalized);
                }
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    if (sgn > 0f) { tr.Add(c[i]); tr.Add(d[i]); tr.Add(d[j]); tr.Add(c[i]); tr.Add(d[j]); tr.Add(c[j]); }
                    else { tr.Add(c[i]); tr.Add(d[j]); tr.Add(d[i]); tr.Add(c[i]); tr.Add(c[j]); tr.Add(d[j]); }
                }
            }
            var mesh = new Mesh { name = k };
            mesh.SetVertices(v); mesh.SetNormals(nr); mesh.SetTriangles(tr, 0);
            mesh.RecalculateBounds();
            Cache[k] = mesh;
            return mesh;
        }
    }

    /// <summary>把多个形状按矩阵变换与顶点色合并进一个网格（一次 DrawCall 渲染整个模型）。</summary>
    public class MeshBuilder
    {
        private readonly List<Vector3> verts = new List<Vector3>();
        private readonly List<Vector3> norms = new List<Vector3>();
        private readonly List<Color> cols = new List<Color>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> tris = new List<int>();
        private static readonly Dictionary<Mesh, Vector3[]> VCache = new Dictionary<Mesh, Vector3[]>();
        private static readonly Dictionary<Mesh, Vector3[]> NCache = new Dictionary<Mesh, Vector3[]>();
        private static readonly Dictionary<Mesh, int[]> TCache = new Dictionary<Mesh, int[]>();

        private static Vector3[] GetV(Mesh m)
        {
            if (!VCache.TryGetValue(m, out var a)) { a = m.vertices; VCache[m] = a; }
            return a;
        }

        private static Vector3[] GetN(Mesh m)
        {
            if (!NCache.TryGetValue(m, out var a)) { a = m.normals; NCache[m] = a; }
            return a;
        }

        private static int[] GetT(Mesh m)
        {
            if (!TCache.TryGetValue(m, out var a)) { a = m.triangles; TCache[m] = a; }
            return a;
        }

        public int VertexCount => verts.Count;

        /// <summary>追加形状：矩阵变换 + 单一顶点色；uvScale 可缩放/平铺 UV（贴图用）。</summary>
        public MeshBuilder AddRaw(Mesh mesh, Matrix4x4 m, Color color, Vector2? uvScale = null)
        {
            var mv = GetV(mesh);
            var mn = GetN(mesh);
            var mt = GetT(mesh);
            int baseIdx = verts.Count;
            Matrix4x4 nm = m.inverse.transpose;
            bool flip = m.determinant < 0f;
            bool hasN = mn != null && mn.Length == mv.Length;
            for (int i = 0; i < mv.Length; i++)
            {
                verts.Add(m.MultiplyPoint3x4(mv[i]));
                Vector3 nn = hasN ? nm.MultiplyVector(mn[i]) : Vector3.up;
                norms.Add(nn.sqrMagnitude > 1e-12f ? nn.normalized : Vector3.up);
                cols.Add(color);
                uvs.Add(Vector2.zero);
            }
            if (flip)
            {
                for (int i = 0; i < mt.Length; i += 3) { tris.Add(baseIdx + mt[i]); tris.Add(baseIdx + mt[i + 2]); tris.Add(baseIdx + mt[i + 1]); }
            }
            else
            {
                for (int i = 0; i < mt.Length; i++) tris.Add(baseIdx + mt[i]);
            }
            return this;
        }

        /// <summary>追加形状并保留原网格 UV（再乘 uvScale）。</summary>
        public MeshBuilder AddTextured(Mesh mesh, Matrix4x4 m, Color color, Vector2? uvScale = null)
        {
            var mv = GetV(mesh);
            var mn = GetN(mesh);
            var muv = mesh.uv;
            var mt = GetT(mesh);
            int baseIdx = verts.Count;
            Matrix4x4 nm = m.inverse.transpose;
            bool flip = m.determinant < 0f;
            bool hasN = mn != null && mn.Length == mv.Length;
            bool hasUv = muv != null && muv.Length == mv.Length;
            float sx = uvScale.HasValue ? uvScale.Value.x : 1f, sy = uvScale.HasValue ? uvScale.Value.y : 1f;
            for (int i = 0; i < mv.Length; i++)
            {
                verts.Add(m.MultiplyPoint3x4(mv[i]));
                Vector3 nn = hasN ? nm.MultiplyVector(mn[i]) : Vector3.up;
                norms.Add(nn.sqrMagnitude > 1e-12f ? nn.normalized : Vector3.up);
                cols.Add(color);
                uvs.Add(hasUv ? new Vector2(muv[i].x * sx, muv[i].y * sy) : Vector2.zero);
            }
            if (flip)
            {
                for (int i = 0; i < mt.Length; i += 3) { tris.Add(baseIdx + mt[i]); tris.Add(baseIdx + mt[i + 2]); tris.Add(baseIdx + mt[i + 1]); }
            }
            else
            {
                for (int i = 0; i < mt.Length; i++) tris.Add(baseIdx + mt[i]);
            }
            return this;
        }

        /// <summary>直接在世界空间追加一条管道（平行输运标架 + 解析法线）。</summary>
        public MeshBuilder AddTube(Vector3[] pts, float[] radii, int seg, Color color, bool caps = true)
        {
            int n = pts.Length;
            if (n < 2) return this;
            var tangents = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 t = i == 0 ? pts[1] - pts[0] : (i == n - 1 ? pts[n - 1] - pts[n - 2] : pts[i + 1] - pts[i - 1]);
                tangents[i] = t.sqrMagnitude > 1e-10f ? t.normalized : Vector3.forward;
            }
            Vector3 normal = Vector3.Cross(tangents[0], Mathf.Abs(tangents[0].y) > 0.9f ? Vector3.right : Vector3.up);
            if (normal.sqrMagnitude < 1e-8f) normal = Vector3.right;
            normal.Normalize();
            int baseV = verts.Count;
            int ring = seg + 1;
            for (int i = 0; i < n; i++)
            {
                Vector3 t = tangents[i];
                normal = normal - t * Vector3.Dot(normal, t);
                if (normal.sqrMagnitude < 1e-8f)
                    normal = Vector3.Cross(t, Mathf.Abs(t.y) > 0.9f ? Vector3.right : Vector3.up);
                normal.Normalize();
                Vector3 binormal = Vector3.Cross(t, normal);
                float r = radii[Mathf.Min(i, radii.Length - 1)];
                for (int s = 0; s <= seg; s++)
                {
                    float a = s / (float)seg * Mathf.PI * 2f;
                    Vector3 dir = normal * Mathf.Cos(a) + binormal * Mathf.Sin(a);
                    verts.Add(pts[i] + dir * r);
                    norms.Add(dir);
                    cols.Add(color);
                    uvs.Add(new Vector2(i / (float)(n - 1), s / (float)seg));
                }
            }
            for (int i = 0; i < n - 1; i++)
            {
                for (int s = 0; s < seg; s++)
                {
                    int a = baseV + i * ring + s, b = a + 1, c = a + ring, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            if (caps)
            {
                for (int e = 0; e < 2; e++)
                {
                    int ri = e == 0 ? 0 : n - 1;
                    Vector3 cn = e == 0 ? -tangents[0] : tangents[n - 1];
                    int ci = verts.Count;
                    verts.Add(pts[ri]); norms.Add(cn); cols.Add(color); uvs.Add(new Vector2(0.5f, 0.5f));
                    for (int s = 0; s < seg; s++)
                    {
                        int a = baseV + ri * ring + s, b = a + 1;
                        if (e == 0) { tris.Add(ci); tris.Add(b); tris.Add(a); }
                        else { tris.Add(ci); tris.Add(a); tris.Add(b); }
                    }
                }
            }
            return this;
        }

        public Mesh Build(string name = "M80Mesh")
        {
            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetColors(cols);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

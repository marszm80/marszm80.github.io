using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>
    /// Q 版世界模型工厂：起跑门楼、星糖金币，以及四条主题赛道的建筑与装饰。
    /// 全部由 MeshKit 的圆润造型拼装：超椭球 / 旋转体 / 管道 / 挤出星形与心形 / 切面宝石，
    /// 静态布景合并为 1 个 toon 网格 + 1 个发光网格，大幅减少 DrawCall。
    /// </summary>
    public static class WorldModels
    {
        private static Color C(float r, float g, float b) => new Color(r, g, b, 1f);
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static Matrix4x4 Frame(Vector3 pos, Quaternion rot, float scale = 1f)
        {
            return Matrix4x4.TRS(pos, rot, Vector3.one * scale);
        }

        private static void P(MeshBuilder mb, Matrix4x4 f, Mesh shape, float x, float y, float z, float sx, float sy, float sz, Color col, float rx = 0f, float ry = 0f, float rz = 0f)
        {
            mb.AddRaw(shape, f * Matrix4x4.TRS(V(x, y, z), Quaternion.Euler(rx, ry, rz), V(sx, sy, sz)), col);
        }

        private static void PT(MeshBuilder mb, Matrix4x4 f, Color col, float radius, int seg, params Vector3[] localPts)
        {
            var sm = MeshKit.Curve(localPts, 4);
            var wp = new Vector3[sm.Length];
            for (int i = 0; i < sm.Length; i++) wp[i] = f.MultiplyPoint3x4(sm[i]);
            mb.AddTube(wp, new[] { radius }, seg, col, true);
        }

        /// <summary>分段变色的圆管（拐杖糖、糖果柱等）：沿路径切成 stripes 段交替着色。</summary>
        private static void StripedTube(MeshBuilder mb, Matrix4x4 f, Vector3[] localPts, float radius, Color a, Color b, int stripes, int seg = 10)
        {
            var sm = MeshKit.Curve(localPts, 5);
            var wp = new Vector3[sm.Length];
            for (int i = 0; i < sm.Length; i++) wp[i] = f.MultiplyPoint3x4(sm[i]);
            int n = wp.Length;
            for (int s = 0; s < stripes; s++)
            {
                int i0 = Mathf.FloorToInt(s * (n - 1) / (float)stripes);
                int i1 = Mathf.FloorToInt((s + 1) * (n - 1) / (float)stripes);
                if (i1 <= i0) i1 = i0 + 1;
                if (i1 >= n) i1 = n - 1;
                var piece = new Vector3[i1 - i0 + 1];
                System.Array.Copy(wp, i0, piece, 0, piece.Length);
                mb.AddTube(piece, new[] { radius }, seg, s % 2 == 0 ? a : b, s == 0 || s == stripes - 1);
            }
        }

        private static GameObject SpawnRoot(Transform parent, string name, MeshBuilder mb, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = mb.Build(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private static void Billboard(Transform parent, Vector3 pos, float width, float height, Quaternion rot, Texture2D tex, Color tint)
        {
            var go = new GameObject("Billboard");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = new Vector3(width, height, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = MeshKit.QuadMesh();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = TrackBuilder.SpriteMaterial(tex, tint);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        // ==================== 通用：贴图圆润高楼 ====================
        private static void Tower(Transform parent, Vector3 basePos, Quaternion rot, float radius, float height, Color tint, Texture2D tex, string matKey, float cell = 4.8f)
        {
            var prof = new List<Vector2>
            {
                new Vector2(radius * 1.12f, 0f), new Vector2(radius * 1.12f, 0.4f), new Vector2(radius * 1.02f, 0.95f)
            };
            float y0 = 1.6f, y1 = height - 1.5f;
            int rows = Mathf.Max(2, Mathf.RoundToInt((y1 - y0) / 1.5f));
            for (int i = 0; i <= rows; i++) prof.Add(new Vector2(radius, Mathf.Lerp(y0, y1, i / (float)rows)));
            prof.Add(new Vector2(radius * 0.97f, height - 0.9f));
            prof.Add(new Vector2(radius * 0.84f, height - 0.42f));
            prof.Add(new Vector2(radius * 0.56f, height - 0.06f));
            prof.Add(new Vector2(0.0006f, height));
            string mk = "tower_" + radius.ToString("F2") + "_" + height.ToString("F1");
            var mesh = MeshKit.LatheEven(mk, prof.ToArray(), 24, 30);
            var mb = new MeshBuilder();
            float around = Mathf.Max(3f, Mathf.Round(2f * Mathf.PI * radius / cell));
            float along = (height + radius) / cell;
            mb.AddTextured(mesh, Matrix4x4.identity, Color.white, new Vector2(around, along));
            var go = new GameObject("Tower");
            go.transform.SetParent(parent, false);
            go.transform.position = basePos;
            go.transform.rotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = mb.Build("TowerMesh_" + mk);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = TrackBuilder.ToonTexture(tex, tint, matKey, 0.12f, 0.2f);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static void Clouds(TrackBuilder tb, MeshBuilder toon, int stride, float minLat, float maxLat, float minH, float maxH, Color col)
        {
            int k = 0;
            for (int i = 5; i < tb.Count; i += stride)
            {
                float side = (k % 2 == 0) ? 1f : -1f;
                float lat = side * Mathf.Lerp(minLat, maxLat, tb.R(i, 21));
                Vector3 c = tb.At(i, lat) + Vector3.up * Mathf.Lerp(minH, maxH, tb.R(i, 23));
                float sz = 9f + tb.R(i, 25) * 7f;
                var f = Frame(c, Quaternion.LookRotation(tb.tangents[i], Vector3.up));
                P(toon, f, MeshKit.Blob(), 0f, 0f, 0f, sz * 1.7f, sz * 0.78f, sz, col);
                P(toon, f, MeshKit.Blob(), sz * 0.72f, sz * 0.12f, 0.3f, sz * 1.0f, sz * 0.62f, sz * 0.8f, col);
                P(toon, f, MeshKit.Blob(), -sz * 0.7f, sz * 0.06f, -0.2f, sz * 0.95f, sz * 0.58f, sz * 0.78f, col);
                P(toon, f, MeshKit.Blob(), sz * 0.1f, sz * 0.32f, 0.2f, sz * 0.8f, sz * 0.55f, sz * 0.7f, Color.Lerp(col, Color.white, 0.3f));
                k++;
            }
        }

        // ==================== 起跑门楼 ====================
        public static void BuildGantry(TrackBuilder tb, Transform parent)
        {
            var def = tb.Def;
            var toon = new MeshBuilder();
            var glow = new MeshBuilder();
            const float halfW = GameData.RoadHalfWidth;
            float gateLat = halfW + 4.3f;
            Vector3 c0 = tb.PointAt(0f), t0 = tb.TangentAt(0f);
            var f = Frame(c0, Quaternion.LookRotation(t0, Vector3.up), 1f);
            Color team = Color.Lerp(def.accent, C(0.26f, 0.15f, 0.46f), 0.22f), cream = C(1f, 0.96f, 0.9f), gold = C(1f, 0.86f, 0.4f);
            var pillar = MeshKit.Lathe("gatepillar", new[]
            {
                new Vector2(0.001f, 0f), new Vector2(1.3f, 0f), new Vector2(1.34f, 0.32f), new Vector2(0.98f, 0.62f), new Vector2(0.82f, 1.15f),
                new Vector2(0.8f, 6.4f), new Vector2(0.94f, 6.82f), new Vector2(0.62f, 7.08f), new Vector2(0.001f, 7.15f)
            }, 22, 2);
            for (int side = -1; side <= 1; side += 2)
            {
                float px = side * gateLat;
                P(toon, f, pillar, px, 0f, 0f, 1f, 1f, 1f, team);
                P(toon, f, MeshKit.Torus(0.88f, 0.14f, 22, 8), px, 2.1f, 0f, 1f, 1f, 1f, cream);
                P(toon, f, MeshKit.Torus(0.84f, 0.14f, 22, 8), px, 4.3f, 0f, 1f, 1f, 1f, def.curbA);
                P(glow, f, MeshKit.Egg(), px, 7.38f, 0f, 1.5f, 1.42f, 1.5f, gold);
                // 气球束
                PT(toon, f, cream, 0.035f, 6, V(px, 7.8f, 0f), V(px + side * 0.4f, 8.4f, 0.2f), V(px + side * 0.62f, 8.95f, 0.3f));
                P(toon, f, MeshKit.Egg(), px + side * 0.72f, 9.35f, 0.3f, 1.0f, 1.25f, 1.0f, C(1f, 0.45f, 0.62f));
                P(toon, f, MeshKit.Egg(), px + side * 1.45f, 9.05f, 0.1f, 0.86f, 1.05f, 0.86f, C(0.45f, 0.88f, 1f));
                P(toon, f, MeshKit.Egg(), px + side * 0.25f, 9.95f, 0.5f, 0.82f, 1.0f, 0.82f, gold);
            }
            // 拱形横梁
            var arch = new[]
            {
                V(-gateLat, 7.0f, 0f), V(-gateLat * 0.84f, 7.72f, 0f), V(-gateLat * 0.5f, 8.28f, 0f), V(0f, 8.5f, 0f),
                V(gateLat * 0.5f, 8.28f, 0f), V(gateLat * 0.84f, 7.72f, 0f), V(gateLat, 7.0f, 0f)
            };
            var archSm = MeshKit.Curve(arch, 6);
            var archW = new Vector3[archSm.Length];
            for (int i = 0; i < archSm.Length; i++) archW[i] = f.MultiplyPoint3x4(archSm[i]);
            toon.AddTube(archW, new[] { 0.42f }, 12, team, true);
            for (int i = 2; i < archSm.Length - 1; i += 3)
            {
                Vector3 p = archSm[i];
                Color bc = (i / 3) % 2 == 0 ? C(1f, 0.92f, 0.58f) : C(1f, 0.52f, 0.7f);
                P(glow, f, MeshKit.Sphere(10, 8), p.x, p.y - 0.56f, 0.08f, 0.32f, 0.32f, 0.32f, bc);
            }
            // 悬挂横幅
            P(toon, f, MeshKit.SoftBox(), 0f, 6.7f, -0.55f, 9.4f, 3.3f, 0.42f, cream);
            P(toon, f, MeshKit.SoftBox(), 0f, 8.42f, -0.55f, 9.9f, 0.3f, 0.56f, def.curbA);
            P(toon, f, MeshKit.SoftBox(), 0f, 4.98f, -0.55f, 9.9f, 0.3f, 0.56f, def.curbB);
            // 两侧三角彩旗
            for (int side = -1; side <= 1; side += 2)
                P(toon, f, MeshKit.Extrude("pennant", new[] { new Vector2(0f, 0f), new Vector2(1.9f, -0.55f), new Vector2(0f, -1.1f) }, 0.18f, 0.04f),
                    side * (gateLat - 1.7f), 8.15f, 0f, 1f, 1f, 1f, side < 0 ? def.curbB : def.curbA);
            SpawnRoot(parent, "GantryToon", toon, TrackBuilder.ToonVertexMat());
            SpawnRoot(parent, "GantryGlow", glow, TrackBuilder.GlowVertexMat());

            var logoTex = Resources.Load<Texture2D>("UI/logo");
            if (logoTex != null)
                Billboard(parent, c0 + Vector3.up * 6.72f - t0 * 0.82f, 7.6f, 7.6f * logoTex.height / logoTex.width, Quaternion.LookRotation(t0, Vector3.up), logoTex, Color.white);
        }

        // ==================== 星糖金币 ====================
        public static Mesh BuildStarCoin()
        {
            var mb = new MeshBuilder();
            var star = MeshKit.Extrude("coinStar", MeshKit.StarPts(5, 0.5f, 0.26f, 3), 0.32f, 0.09f);
            Color gold = C(1f, 0.78f, 0.2f), goldL = C(1f, 0.95f, 0.62f);
            mb.AddRaw(star, Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * 1.3f), gold);
            mb.AddRaw(star, Matrix4x4.TRS(new Vector3(0f, 0f, 0.11f), Quaternion.identity, new Vector3(0.72f, 0.72f, 0.7f)), goldL);
            return mb.Build("StarCoin");
        }

        // ==================== 霓虹环城 ====================
        public static void BuildNeon(TrackBuilder tb, Transform parent)
        {
            var def = tb.Def;
            var toon = new MeshBuilder();
            var glow = new MeshBuilder();
            const float halfW = GameData.RoadHalfWidth;
            Color[] palette = { C(0.62f, 0.5f, 1f), C(0.42f, 0.72f, 1f), C(1f, 0.58f, 0.82f), C(0.55f, 0.92f, 1f) };
            Color cream = C(1f, 0.96f, 0.92f), yellow = C(1f, 0.86f, 0.4f), eyeC = C(1f, 0.95f, 0.78f);
            var texA = TrackBuilder.FacadeTexture(C(0.17f, 0.12f, 0.4f), def.accent, def.accent2, def.accent);
            var texB = TrackBuilder.FacadeTexture(C(0.11f, 0.1f, 0.3f), def.accent3, def.accent2, def.accent2);
            var texC = TrackBuilder.FacadeTexture(C(0.3f, 0.16f, 0.46f), def.accent2, C(1f, 0.9f, 0.6f), def.accent3);
            var star = MeshKit.Extrude("star", MeshKit.StarPts(5, 0.5f, 0.26f, 3), 0.3f, 0.08f);
            var heart = MeshKit.Extrude("heart", MeshKit.HeartPts(28, 1f), 0.3f, 0.08f);
            var signTex = Resources.Load<Texture2D>("UI/track_neon");

            // 1) Kenney City Kit (Commercial) 圆角高楼（CC0）：近排 + 远景天际线，屋顶霓虹球 / 星形招牌 + 赛道灯牌
            string[] bModels = { "building-a", "building-e", "building-h", "building-k", "building-n", "building-b", "building-d", "building-f", "building-g",
                "building-skyscraper-a", "building-skyscraper-c", "building-skyscraper-e", "building-skyscraper-b", "building-skyscraper-d", "building-c", "building-i", "building-j", "building-l", "building-m" };
            string[] bTex = { "colormap.png", "variation-a.png", "variation-b.png" };
            Color bTint = new Color(0.8f, 0.76f, 0.97f, 1f);
            int idx = 0;
            for (int i = 2; i < tb.Count; i += 12)
            {
                float side = (idx % 2 == 0) ? 1f : -1f;
                for (int b = 0; b < 2; b++)
                {
                    float sd = b == 0 ? side : -side;
                    string mdl = bModels[(idx * 3 + b * 7) % bModels.Length];
                    bool sky = mdl.Contains("skyscraper");
                    float size = sky ? 17f + tb.R(i, 3 + b) * 12f : 10f + tb.R(i, 5 + b) * 6f;
                    float lat = halfW + 6.0f + size * 0.27f + tb.R(i, 7 + b) * 3.2f;
                    Vector3 bp = tb.At(i, sd * lat);
                    Quaternion rot = Quaternion.LookRotation(-tb.rights[i] * sd, Vector3.up) * Quaternion.Euler(0f, (tb.R(i, 9 + b) - 0.5f) * 26f, 0f);
                    var bgo = KenneyLib.Spawn("City", mdl, parent, bp, rot, size, out float bh, bTex[(idx + b) % 3], bTint, 0.32f, 0.24f);
                    if (bgo == null) continue;
                    Color neon = palette[(idx + b) % palette.Length];
                    var f = Frame(bp, rot);
                    P(glow, f, MeshKit.Torus(0.8f, 0.13f, 20, 8), 0f, bh + 0.46f, 0f, 1f, 1f, 1f, neon);
                    P(glow, f, MeshKit.Sphere(10, 8), 0f, bh + 0.96f, 0f, 0.68f, 0.68f, 0.68f, C(1f, 0.95f, 0.75f));
                    if ((idx + b) % 3 == 0)
                    {
                        P(toon, f, MeshKit.Capsule(0.07f, 0.8f, 8), 0f, bh + 1.3f, 0f, 1f, 1f, 1f, cream);
                        P(glow, f, star, 0f, bh + 2.25f, 0f, 1.4f, 1.4f, 1.4f, neon, 0f, idx * 23f, 0f);
                    }
                }
                // 远景天际线（每隔一组补一栋更远的楼）
                if (idx % 2 == 0)
                {
                    float sd = (idx % 4 == 0) ? side : -side;
                    string mdl2 = bModels[(idx * 5 + 3) % bModels.Length];
                    float size2 = 20f + tb.R(i, 13) * 14f;
                    float lat2 = halfW + 24f + size2 * 0.3f + tb.R(i, 15) * 10f;
                    Vector3 bp2 = tb.At(i, sd * lat2);
                    Quaternion rot2 = Quaternion.LookRotation(-tb.rights[i] * sd, Vector3.up) * Quaternion.Euler(0f, (tb.R(i, 17) - 0.5f) * 40f, 0f);
                    KenneyLib.Spawn("City", mdl2, parent, bp2, rot2, size2, bTex[(idx + 1) % 3], new Color(0.72f, 0.68f, 0.92f, 1f), 0.3f, 0.26f);
                }
                if (idx % 3 == 1 && signTex != null)
                {
                    Vector3 bp = tb.At(i, side * (halfW + 8.8f));
                    Vector3 normal = (-tb.rights[i] * side - tb.tangents[i] * 0.3f).normalized;
                    var bf = Frame(bp, Quaternion.LookRotation(-normal, Vector3.up), 1f);
                    P(toon, bf, MeshKit.SoftBox(), 0f, 6.5f, -0.35f, 10.4f, 4.2f, 0.5f, palette[(idx + 1) % palette.Length]);
                    P(toon, bf, MeshKit.SoftBox(), 0f, 6.5f, -0.42f, 9.4f, 3.2f, 0.5f, cream);
                    PT(toon, bf, cream, 0.16f, 10, V(-3f, 4.4f, -0.3f), V(-3f, 2f, -0.3f), V(-3f, 0f, -0.3f));
                    PT(toon, bf, cream, 0.16f, 10, V(3f, 4.4f, -0.3f), V(3f, 2f, -0.3f), V(3f, 0f, -0.3f));
                    Billboard(parent, bp + Vector3.up * 6.55f - normal * 0.74f, 8.6f, 8.6f * signTex.height / signTex.width, Quaternion.LookRotation(normal, Vector3.up), signTex, Color.white);
                }
                idx++;
            }

            // 2) 天鹅颈街灯（弯管 + 灯罩 + 发光大灯球）
            int lk = 0;
            for (int i = 6; i < tb.Count; i += 13)
            {
                float side = (lk % 2 == 0) ? 1f : -1f;
                Vector3 dir = -tb.rights[i] * side;
                var f = Frame(tb.At(i, side * (halfW + 5.2f)), Quaternion.LookRotation(dir, Vector3.up), 1f);
                Color pc = palette[lk % palette.Length];
                P(toon, f, MeshKit.Lathe("lampbase", new[] { new Vector2(0.46f, 0f), new Vector2(0.48f, 0.22f), new Vector2(0.3f, 0.46f), new Vector2(0.18f, 0.6f) }, 14, 2), 0f, 0f, 0f, 1f, 1f, 1f, pc);
                PT(toon, f, cream, 0.12f, 10, V(0f, 0.4f, 0f), V(0f, 3.6f, 0f), V(0f, 4.5f, 0.35f), V(0f, 4.88f, 1.0f), V(0f, 4.62f, 1.68f));
                P(toon, f, MeshKit.Lathe("lampshade", new[] { new Vector2(0.72f, 0f), new Vector2(0.64f, 0.12f), new Vector2(0.32f, 0.26f), new Vector2(0.001f, 0.3f) }, 16, 2), 0f, 4.44f, 1.7f, 1f, 1f, 1f, pc);
                P(glow, f, MeshKit.Egg(), 0f, 4.18f, 1.7f, 0.8f, 0.88f, 0.8f, eyeC);
                lk++;
            }

            // 3) 星星 / 爱心霓虹招牌
            int sk = 0;
            for (int i = 10; i < tb.Count; i += 17)
            {
                float side = (sk % 2 == 0) ? 1f : -1f;
                Vector3 dir = -tb.rights[i] * side;
                var f = Frame(tb.At(i, side * (halfW + 6.6f)), Quaternion.LookRotation(dir, Vector3.up), 1f);
                PT(toon, f, cream, 0.09f, 8, V(0f, 0f, 0f), V(0f, 2.2f, 0f), V(0f, 3.5f, 0.12f));
                Color nc = sk % 3 == 0 ? C(1f, 0.45f, 0.7f) : (sk % 3 == 1 ? C(0.4f, 0.9f, 1f) : C(1f, 0.86f, 0.4f));
                if (sk % 2 == 0) P(glow, f, star, 0f, 4.25f, 0.2f, 1.6f, 1.6f, 1.6f, nc, 0f, 0f, sk * 17f);
                else P(glow, f, heart, 0f, 4.3f, 0.2f, 1.3f, 1.3f, 1.4f, nc, 0f, 0f, sk * 9f);
                P(toon, f, MeshKit.Egg(), 0f, 0.22f, 0f, 0.9f, 0.45f, 0.9f, palette[(sk + 2) % palette.Length]);
                sk++;
            }

            // 4) 糖果色圆球树
            int tk = 0;
            for (int i = 11; i < tb.Count; i += 19)
            {
                float side = (tk % 2 == 0) ? 1f : -1f;
                var f = Frame(tb.At(i, side * (halfW + 5.8f + tb.R(i, 60) * 1.4f)), Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 0.9f + tb.R(i, 61) * 0.3f);
                Color tc = palette[(tk + 1) % palette.Length];
                P(toon, f, MeshKit.Capsule(0.17f, 1.4f, 10), 0f, 1.05f, 0f, 1f, 1f, 1f, cream);
                P(toon, f, MeshKit.Egg(), 0f, 2.45f, 0f, 2.1f, 2.0f, 2.1f, tc);
                P(toon, f, MeshKit.Egg(), -0.55f, 2.9f, 0.25f, 1.25f, 1.15f, 1.25f, Color.Lerp(tc, Color.white, 0.45f));
                P(toon, f, MeshKit.Egg(), 0.55f, 2.3f, -0.2f, 1.1f, 1.0f, 1.1f, Color.Lerp(tc, Color.white, 0.25f));
                P(glow, f, MeshKit.Sphere(10, 8), 0f, 2.2f, -1.02f, 0.2f, 0.2f, 0.2f, yellow);
                tk++;
            }

            // 5) 气球 & 云朵
            int bk = 0;
            for (int i = 9; i < tb.Count; i += 27)
            {
                float side = (bk % 2 == 0) ? 1f : -1f;
                var f = Frame(tb.At(i, side * (halfW + 4.6f)), Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 1f);
                Color bc = palette[bk % palette.Length];
                PT(toon, f, cream, 0.03f, 6, V(0f, 0.2f, 0f), V(0.15f, 1.6f, 0.05f), V(0.1f, 2.9f, 0f), V(0f, 4.0f, 0f));
                P(toon, f, MeshKit.Egg(), 0f, 4.75f, 0f, 1.25f, 1.5f, 1.25f, bc);
                P(toon, f, MeshKit.Egg(), 0.9f, 4.2f, 0.2f, 0.9f, 1.05f, 0.9f, Color.Lerp(bc, Color.white, 0.4f));
                P(glow, f, MeshKit.Sphere(8, 6), 0f, 4.0f, 0f, 0.2f, 0.2f, 0.2f, yellow);
                P(toon, f, MeshKit.Egg(), 0f, 0.15f, 0f, 0.9f, 0.42f, 0.9f, cream);
                bk++;
            }
            Clouds(tb, toon, 24, halfW + 34f, halfW + 70f, 26f, 42f, def.cloudColor);

            SpawnRoot(parent, "NeonToon", toon, TrackBuilder.ToonVertexMat());
            SpawnRoot(parent, "NeonGlow", glow, TrackBuilder.GlowVertexMat());
        }

        // ==================== 蜜糖森林 ====================
        public static void BuildCandy(TrackBuilder tb, Transform parent)
        {
            var def = tb.Def;
            var toon = new MeshBuilder();
            var glow = new MeshBuilder();
            const float halfW = GameData.RoadHalfWidth;
            Color[] sweets = { C(1f, 0.55f, 0.72f), C(1f, 0.84f, 0.45f), C(0.55f, 0.92f, 0.74f), C(0.72f, 0.68f, 1f), C(1f, 0.72f, 0.55f) };
            Color cream = C(1f, 0.97f, 0.92f), choco = C(0.62f, 0.38f, 0.24f), biscuit = C(0.93f, 0.73f, 0.5f), red = C(1f, 0.32f, 0.42f), yellow = C(1f, 0.86f, 0.4f);
            Mesh egg = MeshKit.Egg(), sph = MeshKit.Sphere(), soft = MeshKit.SoftBox();

            // 1) 拐杖糖
            int k = 0;
            for (int i = 8; i < tb.Count; i += 16)
            {
                float side = (k % 2 == 0) ? 1f : -1f;
                var f = Frame(tb.At(i, side * (halfW + 5.8f + tb.R(i, 70) * 1.3f)), Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 0.92f + tb.R(i, 71) * 0.32f);
                var path = new[] { V(0f, 0f, 0f), V(0f, 1.5f, 0f), V(0f, 3.0f, 0f), V(0f, 3.9f, 0.12f), V(0f, 4.5f, 0.55f), V(0f, 4.55f, 1.15f), V(0f, 4.2f, 1.55f), V(0f, 3.72f, 1.6f) };
                StripedTube(toon, f, path, 0.27f, k % 3 == 1 ? sweets[k % sweets.Length] : red, cream, 13, 10);
                P(toon, f, sph, 0f, 3.72f, 1.6f, 0.56f, 0.56f, 0.56f, k % 3 == 1 ? sweets[k % sweets.Length] : red);
                k++;
            }
            // 2) 棒棒糖（圆盘朝向路面，带蝴蝶结）
            int lk = 0;
            for (int i = 13; i < tb.Count; i += 17)
            {
                float side = (lk % 2 == 0) ? 1f : -1f;
                var f = Frame(tb.At(i, side * (halfW + 6.8f + tb.R(i, 72) * 1.6f)), Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 0.95f + tb.R(i, 73) * 0.3f);
                Color sc = sweets[lk % sweets.Length];
                P(toon, f, MeshKit.Capsule(0.14f, 2.7f, 10), 0f, 1.8f, 0f, 1f, 1f, 1f, cream);
                P(toon, f, egg, 0f, 4.05f, 0f, 2.8f, 2.8f, 0.64f, sc);
                P(toon, f, egg, 0f, 4.05f, 0.2f, 0.98f, 0.98f, 0.44f, cream);
                P(toon, f, egg, 0f, 4.05f, 0.34f, 0.44f, 0.44f, 0.32f, sc);
                P(toon, f, egg, -0.27f, 2.62f, 0.22f, 0.44f, 0.3f, 0.26f, sc, 0f, 0f, 24f);
                P(toon, f, egg, 0.27f, 2.62f, 0.22f, 0.44f, 0.3f, 0.26f, sc, 0f, 0f, -24f);
                P(toon, f, sph, 0f, 2.62f, 0.24f, 0.24f, 0.24f, 0.24f, yellow);
                lk++;
            }
            // 3) 纸杯蛋糕小屋
            int ck = 0;
            for (int i = 9; i < tb.Count; i += 29)
            {
                float side = (ck % 2 == 0) ? 1f : -1f;
                var f = Frame(tb.At(i, side * (halfW + 12.5f + tb.R(i, 74) * 3f)), Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 1.05f + tb.R(i, 75) * 0.25f);
                Color linen = sweets[(ck + 2) % sweets.Length];
                P(toon, f, MeshKit.Lathe("cupcakecup", new[] { new Vector2(1.9f, 0f), new Vector2(2.06f, 0.25f), new Vector2(2.3f, 2.5f), new Vector2(2.38f, 2.92f) }, 22, 2), 0f, 0f, 0f, 1f, 1f, 1f, linen);
                P(toon, f, MeshKit.Torus(2.3f, 0.16f, 22, 8), 0f, 2.88f, 0f, 1f, 1f, 1f, cream);
                P(toon, f, MeshKit.SuperEllipsoid(0.75f, 0.86f, 20, 12), 0f, 3.5f, 0f, 5.1f, 2.0f, 5.1f, cream);
                P(toon, f, MeshKit.SuperEllipsoid(0.75f, 0.86f, 20, 12), 0.35f, 4.66f, 0.25f, 3.9f, 1.7f, 3.9f, Color.Lerp(cream, C(1f, 0.85f, 0.9f), 0.55f));
                P(toon, f, MeshKit.SuperEllipsoid(0.8f, 0.86f, 18, 10), -0.3f, 5.6f, -0.1f, 2.6f, 1.4f, 2.6f, cream);
                P(toon, f, MeshKit.Flame(12), 0.1f, 5.95f, 0.05f, 1.4f, 1.25f, 1.4f, Color.Lerp(cream, C(1f, 0.8f, 0.9f), 0.6f));
                P(toon, f, sph, 0f, 7.42f, 0f, 0.98f, 0.98f, 0.98f, red);
                PT(toon, f, choco, 0.055f, 7, V(0f, 7.82f, 0f), V(0.16f, 8.3f, 0.05f), V(0.44f, 8.6f, 0.1f));
                P(toon, f, soft, 0f, 1.32f, 2.28f, 1.42f, 2.3f, 0.4f, choco);
                P(toon, f, egg, 0f, 2.48f, 2.3f, 1.52f, 1.32f, 0.42f, choco);
                P(toon, f, sph, 0.3f, 1.32f, 2.5f, 0.18f, 0.18f, 0.12f, yellow);
                P(glow, f, sph, 1.16f, 1.92f, 2.24f, 0.62f, 0.62f, 0.2f, C(1f, 0.93f, 0.62f));
                P(glow, f, sph, -1.16f, 1.92f, 2.24f, 0.62f, 0.62f, 0.2f, C(1f, 0.93f, 0.62f));
                for (int s = 0; s < 9; s++)
                {
                    float a = s * 0.85f + ck;
                    float rr = 1.15f + (s % 3) * 0.45f;
                    P(glow, f, sph, Mathf.Cos(a) * rr * 0.82f, 4.6f + (s % 3) * 0.46f, Mathf.Sin(a) * rr * 0.82f, 0.3f, 0.14f, 0.14f, sweets[(s + ck) % sweets.Length], 0f, a * 57f, 0f);
                }
                ck++;
            }
            // 4) 甜甜圈堆
            int dk = 0;
            for (int i = 17; i < tb.Count; i += 24)
            {
                float side = (dk % 2 == 0) ? 1f : -1f;
                var f = Frame(tb.At(i, side * (halfW + 7.0f + tb.R(i, 76) * 2.2f)), Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 1f);
                var donut = MeshKit.Torus(0.95f, 0.52f, 22, 12);
                var icing = MeshKit.Torus(0.95f, 0.45f, 22, 12);
                int stack = 1 + dk % 3;
                for (int s = 0; s < stack; s++)
                {
                    float yy = 0.54f + s * 1.0f;
                    float ox = (s == 1 ? 0.32f : (s == 2 ? -0.22f : 0f));
                    Color ic = sweets[(dk + s) % sweets.Length];
                    P(toon, f, donut, ox, yy, 0.05f * s, 1f, 1f, 1f, biscuit, (s == 1 ? 7f : (s == 2 ? -6f : 0f)), 0f, (s == 1 ? -5f : 0f));
                    P(toon, f, icing, ox, yy + 0.2f, 0.05f * s, 1f, 0.9f, 1f, ic, (s == 1 ? 7f : (s == 2 ? -6f : 0f)), 0f, (s == 1 ? -5f : 0f));
                    for (int sp = 0; sp < 5; sp++)
                    {
                        float a = sp * 1.26f + s + dk;
                        P(glow, f, sph, ox + Mathf.Cos(a) * 0.95f, yy + 0.62f, 0.05f * s + Mathf.Sin(a) * 0.95f, 0.3f, 0.13f, 0.13f, sweets[(sp + s + dk) % sweets.Length], 0f, a * 57f, 0f);
                    }
                }
                dk++;
            }
            // 5) 蘑菇
            int mk = 0;
            for (int i = 14; i < tb.Count; i += 19)
            {
                float side = (mk % 2 == 0) ? 1f : -1f;
                var f = Frame(tb.At(i, side * (halfW + 5.6f + tb.R(i, 78) * 1.6f)), Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 0.85f + tb.R(i, 79) * 0.35f);
                Color cap = mk % 2 == 0 ? C(1f, 0.42f, 0.54f) : C(0.95f, 0.55f, 0.9f);
                P(toon, f, MeshKit.Lathe("mushstem", new[] { new Vector2(0.88f, 0f), new Vector2(0.76f, 0.5f), new Vector2(0.62f, 1.6f), new Vector2(0.64f, 2.12f) }, 16, 2), 0f, 0f, 0f, 1f, 1f, 1f, cream);
                P(toon, f, MeshKit.Lathe("mushcap", new[] { new Vector2(0.001f, 0f), new Vector2(2.12f, 0f), new Vector2(2.28f, 0.35f), new Vector2(2.02f, 1.15f), new Vector2(1.3f, 1.95f), new Vector2(0.001f, 2.4f) }, 22, 3), 0f, 2.05f, 0f, 1f, 1f, 1f, cap);
                P(toon, f, sph, 0f, 4.2f, 0f, 0.86f, 0.5f, 0.86f, cream);
                for (int d = 0; d < 4; d++)
                {
                    float a = d * 1.57f + mk * 0.6f;
                    P(toon, f, sph, Mathf.Cos(a) * 1.4f, 3.05f, Mathf.Sin(a) * 1.4f, 0.66f, 0.42f, 0.66f, cream, 0f, 0f, 0f);
                }
                mk++;
            }
            // 6) 冰淇淋甜筒
            int ik = 0;
            for (int i = 21; i < tb.Count; i += 31)
            {
                float side = (ik % 2 == 0) ? 1f : -1f;
                var f = Frame(tb.At(i, side * (halfW + 8.4f + tb.R(i, 80) * 2f)), Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 1f);
                Color s1 = sweets[ik % sweets.Length], s2 = sweets[(ik + 2) % sweets.Length];
                P(toon, f, egg, 0f, 1.0f, 0f, 2.2f, 1.7f, 2.2f, s1);
                P(toon, f, MeshKit.Cone(14), 0f, 5.0f, 0f, 1.5f, 2.9f, 1.5f, C(0.95f, 0.74f, 0.42f), 180f, 0f, 0f);
                P(toon, f, MeshKit.Torus(0.72f, 0.12f, 18, 8), 0f, 5.0f, 0f, 1f, 1f, 1f, cream);
                P(toon, f, egg, 0f, 5.75f, 0f, 2.15f, 1.75f, 2.15f, s2);
                P(toon, f, egg, 0.12f, 7.05f, 0.08f, 1.55f, 1.35f, 1.55f, Color.Lerp(s1, cream, 0.35f));
                P(toon, f, sph, 0.12f, 8.0f, 0.08f, 0.62f, 0.62f, 0.62f, red);
                PT(toon, f, choco, 0.045f, 6, V(0.12f, 8.3f, 0.08f), V(0.3f, 8.65f, 0.12f), V(0.5f, 8.85f, 0.16f));
                ik++;
            }
            // 7) 软糖丘（半埋的彩色糖丘）
            int gk = 0;
            for (int i = 6; i < tb.Count; i += 15)
            {
                float side = (gk % 2 == 0) ? 1f : -1f;
                float sc = 3.2f + tb.R(i, 82) * 3.4f;
                Vector3 bp = tb.At(i, side * (halfW + 15.5f + tb.R(i, 83) * 7f));
                P(toon, Frame(bp, Quaternion.LookRotation(tb.tangents[i], Vector3.up), 1f), MeshKit.Blob(), 0f, sc * 0.12f, 0f, sc * 1.5f, sc * 0.82f, sc * 1.25f, sweets[gk % sweets.Length]);
                gk++;
            }
            // 8) Kenney Food Kit / Holiday Kit 甜点与拐杖糖（CC0）
            string[] foods = { "cupcake", "donut-sprinkles", "ice-cream-cne", "lollypop", "donut-chocolate", "cake-birthday", "sundae", "muffin", "popsicle", "donut", "pudding", "cupcake" };
            int fk = 0;
            for (int i = 10; i < tb.Count; i += 10)
            {
                float side = (fk % 2 == 0) ? 1f : -1f;
                string mdl = foods[fk % foods.Length];
                float size = mdl == "cake-birthday" ? 3.0f : (mdl == "sundae" ? 2.6f : (mdl == "popsicle" ? 2.3f : (mdl == "lollypop" ? 2.0f : 1.9f + tb.R(i, 86) * 0.6f)));
                Vector3 bp = tb.At(i, side * (halfW + 8.8f + tb.R(i, 87) * 2.4f));
                Quaternion rot = Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up) * Quaternion.Euler(0f, (tb.R(i, 88) - 0.5f) * 70f, 0f);
                KenneyLib.Spawn("Food", mdl, parent, bp, rot, size, "colormap.png", null, 0.45f, 0.25f);
                if (fk % 4 == 0)
                {
                    Vector3 bp2 = tb.At(i, side * (halfW + 6.4f + tb.R(i, 89) * 1.2f)) + tb.tangents[i] * 1.6f;
                    KenneyLib.Spawn("Holiday", fk % 8 == 0 ? "candy-cane-red" : "candy-cane-green", parent, bp2,
                        Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up) * Quaternion.Euler(0f, 18f, 0f), 2.3f, "colormap.png", null, 0.4f, 0.22f);
                }
                if (fk % 3 == 1)
                {
                    Vector3 bp3 = tb.At(i, side * (halfW + 5.8f + tb.R(i, 90) * 0.8f)) + tb.tangents[i] * 2.6f;
                    KenneyLib.Spawn("Food", fk % 2 == 0 ? "donut-sprinkles" : "muffin", parent, bp3, Quaternion.identity, 1.4f, "colormap.png", null, 0.45f, 0.25f);
                }
                fk++;
            }
            Clouds(tb, toon, 26, halfW + 34f, halfW + 64f, 25f, 39f, def.cloudColor);

            SpawnRoot(parent, "CandyToon", toon, TrackBuilder.ToonVertexMat());
            SpawnRoot(parent, "CandyGlow", glow, TrackBuilder.GlowVertexMat());
        }

        // ==================== 云上灯会 ====================
        private static void HangingLantern(MeshBuilder toon, MeshBuilder glow, Matrix4x4 f, float x, float y, float z, float s, Color col, Color gold)
        {
            var body = MeshKit.Lathe("lantern", new[] { new Vector2(0.001f, 0f), new Vector2(0.24f, 0.02f), new Vector2(0.5f, 0.3f), new Vector2(0.57f, 0.62f), new Vector2(0.5f, 0.94f), new Vector2(0.24f, 1.22f), new Vector2(0.001f, 1.24f) }, 20, 3);
            var cap = MeshKit.Lathe("lanterncap", new[] { new Vector2(0.001f, 0f), new Vector2(0.3f, 0.02f), new Vector2(0.34f, 0.16f), new Vector2(0.001f, 0.2f) }, 14, 2);
            float by = y - 0.62f * s;
            toon.AddRaw(body, f * Matrix4x4.TRS(V(x, by, z), Quaternion.identity, Vector3.one * s), col);
            P(toon, f, cap, x, by + 1.18f * s, z, s, s, s, gold);
            P(toon, f, cap, x, by - 0.18f * s, z, s, s, s, gold, 180f, 0f, 0f);
            P(toon, f, MeshKit.Torus(0.6f * s, 0.05f * s, 18, 6), x, by + 0.62f * s, z, 1f, 1f, 1f, gold);
            P(toon, f, MeshKit.Capsule(0.06f * s, 0.34f * s, 8), x, by - 0.44f * s, z, 1f, 1f, 1f, gold);
            P(glow, f, MeshKit.Sphere(10, 8), x, by - 0.66f * s, z, 0.16f * s, 0.16f * s, 0.16f * s, col);
        }

        private static void BunnyLantern(MeshBuilder toon, MeshBuilder glow, Matrix4x4 f)
        {
            Color cream = C(1f, 0.97f, 0.93f), pink = C(1f, 0.63f, 0.73f), red = C(0.96f, 0.3f, 0.24f), gold = C(1f, 0.82f, 0.36f), eye = C(0.12f, 0.1f, 0.2f);
            var egg = MeshKit.Egg();
            var sph = MeshKit.Sphere();
            P(glow, f, MeshKit.Torus(1.15f, 0.11f, 22, 8), 0f, 0.14f, 0f, 1f, 1f, 1f, gold);
            P(toon, f, MeshKit.Lathe("bunnybase", new[] { new Vector2(1.0f, 0f), new Vector2(1.1f, 0.16f), new Vector2(0.88f, 0.36f), new Vector2(0.7f, 0.42f) }, 18, 2), 0f, 0f, 0f, 1f, 1f, 1f, red);
            P(toon, f, egg, 0f, 1.25f, 0f, 1.4f, 1.55f, 1.28f, cream);
            P(toon, f, egg, 0f, 2.35f, 0.12f, 1.08f, 1.0f, 1.0f, cream);
            P(toon, f, egg, -0.27f, 3.12f, 0.02f, 0.36f, 1.12f, 0.32f, cream, 0f, 0f, 11f);
            P(toon, f, egg, 0.27f, 3.12f, 0.02f, 0.36f, 1.12f, 0.32f, cream, 0f, 0f, -11f);
            P(toon, f, egg, -0.27f, 3.12f, 0.15f, 0.18f, 0.78f, 0.13f, pink, 0f, 0f, 11f);
            P(toon, f, egg, 0.27f, 3.12f, 0.15f, 0.18f, 0.78f, 0.13f, pink, 0f, 0f, -11f);
            P(toon, f, sph, -0.2f, 2.42f, 0.56f, 0.15f, 0.2f, 0.1f, eye);
            P(toon, f, sph, 0.2f, 2.42f, 0.56f, 0.15f, 0.2f, 0.1f, eye);
            P(toon, f, sph, -0.15f, 2.47f, 0.6f, 0.06f, 0.06f, 0.05f, Color.white);
            P(toon, f, sph, 0.25f, 2.47f, 0.6f, 0.06f, 0.06f, 0.05f, Color.white);
            P(toon, f, egg, 0f, 2.28f, 0.61f, 0.14f, 0.1f, 0.08f, pink);
            P(toon, f, egg, -0.37f, 2.26f, 0.47f, 0.19f, 0.11f, 0.08f, pink, 0f, -28f, 0f);
            P(toon, f, egg, 0.37f, 2.26f, 0.47f, 0.19f, 0.11f, 0.08f, pink, 0f, 28f, 0f);
            P(toon, f, sph, 0f, 0.98f, -0.74f, 0.44f, 0.44f, 0.44f, Color.white);
            P(glow, f, sph, 0.24f, 1.05f, 0.62f, 0.4f, 0.46f, 0.34f, red);
            P(toon, f, MeshKit.Capsule(0.04f, 0.12f, 6), 0.24f, 1.42f, 0.62f, 1f, 1f, 1f, gold);
        }

        public static void BuildLantern(TrackBuilder tb, Transform parent)
        {
            var def = tb.Def;
            var toon = new MeshBuilder();
            var glow = new MeshBuilder();
            const float halfW = GameData.RoadHalfWidth;
            Color red = C(0.97f, 0.28f, 0.2f), gold = C(1f, 0.8f, 0.34f), cream = C(1f, 0.95f, 0.85f), wood = C(0.42f, 0.2f, 0.16f), roofNavy = C(0.24f, 0.16f, 0.44f);
            Color pink = C(1f, 0.62f, 0.78f), pinkL = C(1f, 0.8f, 0.88f), brown = C(0.38f, 0.21f, 0.16f);
            var egg = MeshKit.Egg();
            var soft = MeshKit.SoftBox();
            var blob = MeshKit.Blob();

            // 1) 宫灯灯杆（弯臂 + 大灯笼）
            int k = 0;
            for (int i = 5; i < tb.Count; i += 15)
            {
                float side = (k % 2 == 0) ? 1f : -1f;
                var f = Frame(tb.At(i, side * (halfW + 6.2f)), Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 1f);
                P(toon, f, MeshKit.Capsule(0.21f, 3.9f, 12), 0f, 2.15f, 0f, 1f, 1f, 1f, wood);
                P(toon, f, MeshKit.Lathe("polebase", new[] { new Vector2(0.52f, 0f), new Vector2(0.48f, 0.2f), new Vector2(0.26f, 0.42f), new Vector2(0.22f, 0.62f) }, 14, 2), 0f, 0f, 0f, 1f, 1f, 1f, gold);
                P(toon, f, MeshKit.Sphere(), 0f, 4.36f, 0f, 0.54f, 0.54f, 0.54f, gold);
                PT(toon, f, wood, 0.115f, 8, V(0f, 4.2f, 0f), V(0f, 4.78f, 0.32f), V(0f, 4.84f, 1.05f), V(0f, 4.62f, 2.0f));
                PT(toon, f, gold, 0.05f, 6, V(0f, 4.62f, 2.0f), V(0f, 4.52f, 2.0f));
                HangingLantern(toon, glow, f, 0f, 3.95f, 2.0f, 1.12f + tb.R(i, 80) * 0.3f, (k % 3 == 0) ? gold : red, gold);
                k++;
            }
            // 2) 横跨赛道的灯笼拱（圆管拱 + 垂挂灯笼 + 立柱）
            float[] aFr = { 0.3f, 0.52f, 0.72f };
            foreach (float fr in aFr)
            {
                float s = fr * tb.Length;
                Vector3 c = tb.PointAt(s), t = tb.TangentAt(s);
                var f = Frame(c, Quaternion.LookRotation(t, Vector3.up), 1f);
                float lat = halfW + 4.4f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float px = side * lat;
                    P(toon, f, MeshKit.Lathe("archpillar", new[] { new Vector2(0.001f, 0f), new Vector2(0.95f, 0f), new Vector2(1.0f, 0.3f), new Vector2(0.7f, 0.6f), new Vector2(0.58f, 1.0f), new Vector2(0.56f, 6.6f), new Vector2(0.7f, 6.9f), new Vector2(0.001f, 7.0f) }, 18, 2), px, 0f, 0f, 1f, 1f, 1f, red);
                    P(toon, f, MeshKit.Torus(0.62f, 0.12f, 18, 8), px, 2.0f, 0f, 1f, 1f, 1f, gold);
                    P(glow, f, MeshKit.Sphere(), px, 7.25f, 0f, 0.9f, 0.9f, 0.9f, gold);
                }
                var arch = new[] { V(-lat, 6.7f, 0f), V(-lat * 0.78f, 7.55f, 0f), V(-lat * 0.42f, 8.1f, 0f), V(0f, 8.28f, 0f), V(lat * 0.42f, 8.1f, 0f), V(lat * 0.78f, 7.55f, 0f), V(lat, 6.7f, 0f) };
                var sm = MeshKit.Curve(arch, 6);
                var wp = new Vector3[sm.Length];
                for (int i = 0; i < sm.Length; i++) wp[i] = f.MultiplyPoint3x4(sm[i]);
                toon.AddTube(wp, new[] { 0.34f }, 12, red, true);
                var wp2 = new Vector3[sm.Length];
                for (int i = 0; i < sm.Length; i++) wp2[i] = f.MultiplyPoint3x4(sm[i] + Vector3.up * 0.42f);
                toon.AddTube(wp2, new[] { 0.1f }, 8, gold, true);
                foreach (float hx in new[] { -7.2f, -3.6f, 0f, 3.6f, 7.2f })
                {
                    float archY = 8.3f - Mathf.Pow(Mathf.Abs(hx) / lat, 2f) * 1.62f;
                    Color lc = Mathf.Abs(hx) < 0.1f ? gold : red;
                    float sz = Mathf.Abs(hx) < 0.1f ? 1.25f : 0.95f;
                    PT(toon, f, wood, 0.035f, 6, V(hx, archY, 0f), V(hx, archY - 0.7f, 0f));
                    HangingLantern(toon, glow, f, hx, archY - 1.42f, 0f, sz, lc, gold);
                }
            }
            // 3) 楼阁（三层飞檐 + 发光窗 + 塔刹）
            float[] pFr = { 0.17f, 0.42f, 0.66f, 0.9f };
            for (int pi = 0; pi < pFr.Length; pi++)
            {
                float side = (pi % 2 == 0) ? 1f : -1f;
                float s = pFr[pi] * tb.Length;
                var f = Frame(tb.PointAt(s) + tb.RightAt(s) * (side * (halfW + 21f)), Quaternion.LookRotation(tb.TangentAt(s), Vector3.up), 1f);
                P(toon, f, MeshKit.Lathe("pagodabase", new[] { new Vector2(5.6f, 0f), new Vector2(5.9f, 0.4f), new Vector2(5.4f, 0.85f), new Vector2(4.6f, 1.05f) }, 8, 1), 0f, 0f, 0f, 1f, 1f, 1f, cream);
                float ty = 1.0f, tw = 6.6f;
                for (int tier = 0; tier < 3; tier++)
                {
                    P(toon, f, soft, 0f, ty + 1.5f, 0f, tw, 3.0f, tw, C(0.74f, 0.25f, 0.22f));
                    for (int w = 0; w < 4; w++)
                    {
                        float ang = w * Mathf.PI * 0.5f;
                        float dx = Mathf.Sin(ang), dz = Mathf.Cos(ang);
                        P(glow, f, egg, dx * (tw * 0.5f + 0.03f), ty + 1.6f, dz * (tw * 0.5f + 0.03f),
                            Mathf.Abs(dz) > 0.5f ? tw * 0.2f : 0.34f, tw * 0.26f, Mathf.Abs(dx) > 0.5f ? tw * 0.2f : 0.34f, C(1f, 0.9f, 0.56f));
                    }
                    float rw = tw * 0.9f;
                    var roofProf = new[] { new Vector2(rw * 0.62f, 0f), new Vector2(rw, 0.06f), new Vector2(rw * 0.95f, 0.24f), new Vector2(rw * 0.68f, 0.62f), new Vector2(rw * 0.38f, 1.0f), new Vector2(rw * 0.12f, 1.28f), new Vector2(0.001f, 1.42f) };
                    P(toon, f, MeshKit.Lathe("pagodaroof", roofProf, 8, 2), 0f, ty + 3.0f, 0f, 1f, 1f, 1f, roofNavy);
                    P(glow, f, MeshKit.Torus(rw * 0.98f, 0.09f, 8, 6), 0f, ty + 3.08f, 0f, 1f, 1f, 1f, gold);
                    for (int cc = 0; cc < 4; cc++)
                    {
                        float a = cc * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                        P(glow, f, MeshKit.Sphere(8, 6), Mathf.Cos(a) * rw * 0.68f, ty + 3.24f, Mathf.Sin(a) * rw * 0.68f, 0.48f, 0.48f, 0.48f, gold);
                    }
                    ty += 4.42f;
                    tw *= 0.74f;
                }
                P(toon, f, MeshKit.Lathe("spire", new[] { new Vector2(0.3f, 0f), new Vector2(0.24f, 0.6f), new Vector2(0.34f, 0.82f), new Vector2(0.18f, 1.2f), new Vector2(0.001f, 1.95f) }, 12, 2), 0f, ty - 1.2f, 0f, 1.5f, 1.5f, 1.5f, gold);
                HangingLantern(toon, glow, f, 2.9f, ty - 1.2f, 2.2f, 0.75f, red, gold);
                HangingLantern(toon, glow, f, -2.9f, ty - 1.2f, 2.2f, 0.75f, red, gold);
            }
            // 4) 花树（弯曲树干 + 圆润花团）
            int tk = 0;
            for (int i = 9; i < tb.Count; i += 17)
            {
                float side = (tk % 2 == 0) ? 1f : -1f;
                var f = Frame(tb.At(i, side * (halfW + 7.6f + tb.R(i, 30) * 3.2f)), Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 0.95f + tb.R(i, 31) * 0.3f);
                PT(toon, f, brown, 0.3f, 10, V(0f, 0f, 0f), V(0.16f, 0.7f, 0.05f), V(-0.1f, 1.5f, 0f), V(0.05f, 2.2f, 0.1f));
                PT(toon, f, brown, 0.16f, 8, V(0.08f, 1.3f, 0.02f), V(0.8f, 2.0f, 0.3f), V(1.25f, 2.5f, 0.4f));
                PT(toon, f, brown, 0.15f, 8, V(0f, 1.5f, 0.05f), V(-0.7f, 2.1f, 0.2f), V(-1.1f, 2.6f, 0.1f));
                P(toon, f, blob, 0f, 3.15f, 0f, 2.6f, 2.0f, 2.6f, pink);
                P(toon, f, blob, 1.25f, 2.75f, 0.4f, 1.8f, 1.5f, 1.8f, pinkL);
                P(toon, f, blob, -1.15f, 2.9f, 0.2f, 1.9f, 1.55f, 1.9f, pink);
                P(toon, f, blob, 0.35f, 4.1f, -0.3f, 1.9f, 1.45f, 1.9f, pinkL);
                P(toon, f, blob, -0.3f, 2.5f, 0.9f, 1.6f, 1.3f, 1.6f, pinkL);
                for (int p = 0; p < 5; p++)
                    P(glow, f, MeshKit.Sphere(8, 6), Mathf.Cos(p * 1.7f) * 1.4f, 3.05f + (p % 3) * 0.5f, Mathf.Sin(p * 1.7f) * 1.2f, 0.24f, 0.18f, 0.24f, cream);
                tk++;
            }
            // 5) 玉兔灯
            int bk = 0;
            for (int i = 16; i < tb.Count; i += 37)
            {
                float side = (bk % 2 == 0) ? 1f : -1f;
                var f = Frame(tb.At(i, side * (halfW + 5.6f + tb.R(i, 84) * 1.2f)), Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 1.1f + tb.R(i, 85) * 0.25f);
                BunnyLantern(toon, glow, f);
                bk++;
            }
            // 6) 大鼓
            int dk = 0;
            for (int i = 12; i < tb.Count; i += 41)
            {
                float side = (dk % 2 == 0) ? 1f : -1f;
                var f = Frame(tb.At(i, side * (halfW + 5.4f)), Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 1f);
                P(toon, f, MeshKit.Lathe("drum", new[] { new Vector2(0.001f, 0f), new Vector2(0.9f, 0f), new Vector2(1.08f, 0.3f), new Vector2(1.16f, 0.7f), new Vector2(1.08f, 1.1f), new Vector2(0.9f, 1.4f), new Vector2(0.001f, 1.4f) }, 20, 3), 0f, 0.8f, 0f, 1f, 1f, 1f, red, 0f, 0f, 90f);
                P(toon, f, MeshKit.Lathe("drumhead", new[] { new Vector2(0.001f, 0f), new Vector2(0.86f, 0.02f), new Vector2(0.9f, 0.08f) }, 18, 1), 0f, 1.62f, 0.34f, 1f, 1f, 1f, cream, 0f, 0f, 90f);
                P(glow, f, MeshKit.Sphere(10, 8), 0f, 2.0f, 0f, 0.9f, 0.5f, 0.9f, gold);
                PT(toon, f, wood, 0.09f, 8, V(-0.9f, 0f, 0f), V(-0.8f, 0.3f, 0f), V(-0.78f, 0.5f, 0f));
                PT(toon, f, wood, 0.09f, 8, V(0.9f, 0f, 0f), V(0.8f, 0.3f, 0f), V(0.78f, 0.5f, 0f));
                dk++;
            }

            // 7) Kenney Fantasy Town / Holiday / Food 元素（CC0）：摊位、推车、宫灯、花树、喷泉与中式小吃
            string[] townModels = { "stall-red", "stall-green", "cart-high", "lantern", "tree-high-round", "stall-red", "stall-green", "tree-high" };
            int nk = 0;
            for (int i = 6; i < tb.Count; i += 11)
            {
                float side = (nk % 2 == 0) ? 1f : -1f;
                string mdl = townModels[nk % townModels.Length];
                float size = mdl.StartsWith("tree") ? 5.4f : (mdl == "lantern" ? 3.8f : (mdl == "cart-high" ? 2.6f : 3.0f));
                Vector3 bp = tb.At(i, side * (halfW + 8.8f + tb.R(i, 92) * 2.4f));
                Quaternion rot = Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up) * Quaternion.Euler(0f, (tb.R(i, 93) - 0.5f) * 30f, 0f);
                KenneyLib.Spawn("Town", mdl, parent, bp, rot, size, "colormap.png", new Color(1f, 0.95f, 0.9f), 0.36f, 0.24f);
                if (mdl.StartsWith("stall"))
                {
                    Vector3 fp = bp - tb.rights[i] * side * 1.9f + tb.tangents[i] * (nk % 2 == 0 ? 1.2f : -1.2f);
                    string fm = nk % 3 == 0 ? "chinese" : (nk % 3 == 1 ? "steamer" : "dim-sum");
                    KenneyLib.Spawn("Food", fm, parent, fp, Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), fm == "dim-sum" ? 1.0f : 1.6f, "colormap.png", null, 0.4f, 0.24f);
                    KenneyLib.Spawn("Town", "stall-stool", parent, fp + tb.tangents[i] * 1.2f, Quaternion.identity, 0.95f, "colormap.png", null, 0.35f, 0.22f);
                }
                nk++;
            }
            for (int i = 0; i < 3; i++)
            {
                float s2 = (0.12f + i * 0.3f) * tb.Length;
                if (Mathf.Abs(tb.WrapDelta(s2, 0f)) < 22f) continue;
                Vector3 bp = tb.PointAt(s2) + tb.RightAt(s2) * ((i % 2 == 0 ? 1f : -1f) * (halfW + 6.8f));
                KenneyLib.Spawn("Holiday", "lantern", parent, bp, Quaternion.LookRotation(tb.TangentAt(s2), Vector3.up), 4.0f, "colormap.png", null, 0.42f, 0.24f);
            }
            for (int i = 0; i < 2; i++)
            {
                float s2 = (0.14f + i * 0.46f) * tb.Length;
                if (Mathf.Abs(tb.WrapDelta(s2, 0f)) < 18f) continue;
                float side = i == 0 ? 1f : -1f;
                Vector3 bp = tb.PointAt(s2) + tb.RightAt(s2) * (side * (halfW + 9.6f));
                KenneyLib.Spawn("Town", "fountain-round", parent, bp, Quaternion.LookRotation(tb.TangentAt(s2), Vector3.up), 4.8f, "colormap.png", null, 0.4f, 0.24f);
            }
            SpawnRoot(parent, "LanternToon", toon, TrackBuilder.ToonVertexMat());
            SpawnRoot(parent, "LanternGlow", glow, TrackBuilder.GlowVertexMat());
        }

        // ==================== 极光冰原 ====================
        private static void Penguin(MeshBuilder toon, Matrix4x4 f, float x, float z, float s, float yaw)
        {
            Color navy = C(0.2f, 0.22f, 0.42f), white = C(0.97f, 0.98f, 1f), orange = C(1f, 0.62f, 0.2f), pink = C(1f, 0.62f, 0.68f), coal = C(0.12f, 0.11f, 0.2f), scarf = C(1f, 0.5f, 0.36f);
            var p = f * Matrix4x4.TRS(V(x, 0f, z), Quaternion.Euler(0f, yaw, 0f), Vector3.one * s);
            var egg = MeshKit.Egg();
            var sph = MeshKit.Sphere(12, 9);
            P(toon, p, egg, 0f, 0.86f, 0f, 0.96f, 1.42f, 0.92f, navy);
            P(toon, p, egg, 0f, 0.78f, 0.2f, 0.72f, 1.1f, 0.64f, white);
            P(toon, p, egg, 0f, 1.62f, 0.02f, 0.86f, 0.8f, 0.82f, navy);
            P(toon, p, egg, 0f, 1.58f, 0.2f, 0.6f, 0.56f, 0.48f, white);
            P(toon, p, sph, -0.17f, 1.68f, 0.42f, 0.13f, 0.17f, 0.09f, coal);
            P(toon, p, sph, 0.17f, 1.68f, 0.42f, 0.13f, 0.17f, 0.09f, coal);
            P(toon, p, sph, -0.14f, 1.72f, 0.46f, 0.055f, 0.055f, 0.04f, Color.white);
            P(toon, p, sph, 0.2f, 1.72f, 0.46f, 0.055f, 0.055f, 0.04f, Color.white);
            P(toon, p, MeshKit.Cone(10), 0f, 1.52f, 0.44f, 0.24f, 0.34f, 0.22f, orange, 90f, 0f, 0f);
            P(toon, p, egg, -0.3f, 1.5f, 0.32f, 0.17f, 0.09f, 0.07f, pink, 0f, -30f, 0f);
            P(toon, p, egg, 0.3f, 1.5f, 0.32f, 0.17f, 0.09f, 0.07f, pink, 0f, 30f, 0f);
            P(toon, p, egg, -0.5f, 0.9f, 0.02f, 0.22f, 0.88f, 0.5f, navy, 0f, 0f, -24f);
            P(toon, p, egg, 0.5f, 0.9f, 0.02f, 0.22f, 0.88f, 0.5f, navy, 0f, 0f, 24f);
            P(toon, p, egg, -0.2f, 0.07f, 0.22f, 0.3f, 0.14f, 0.44f, orange);
            P(toon, p, egg, 0.2f, 0.07f, 0.22f, 0.3f, 0.14f, 0.44f, orange);
            P(toon, p, MeshKit.Torus(0.36f, 0.09f, 18, 8), 0f, 1.32f, 0.02f, 1f, 1f, 1f, scarf);
            P(toon, p, MeshKit.SoftBox(), 0.26f, 1.02f, 0.32f, 0.16f, 0.46f, 0.12f, scarf, 10f, 0f, 12f);
        }

        public static void BuildAurora(TrackBuilder tb, Transform parent)
        {
            var def = tb.Def;
            var toon = new MeshBuilder();
            var glow = new MeshBuilder();
            const float halfW = GameData.RoadHalfWidth;
            Color pine = C(0.16f, 0.52f, 0.46f), pineD = C(0.12f, 0.42f, 0.44f), snow = C(0.94f, 0.97f, 1f), snowB = C(0.8f, 0.9f, 1f), brown = C(0.42f, 0.3f, 0.24f);
            Color orange = C(1f, 0.58f, 0.2f), coal = C(0.16f, 0.15f, 0.24f), scarfR = C(0.96f, 0.32f, 0.32f), navy = C(0.18f, 0.2f, 0.38f), gold = C(1f, 0.86f, 0.4f);
            var egg = MeshKit.Egg();
            var sph = MeshKit.Sphere();
            var soft = MeshKit.SoftBox();
            var star = MeshKit.Extrude("star", MeshKit.StarPts(5, 0.5f, 0.26f, 3), 0.3f, 0.08f);
            var whip = MeshKit.Lathe("whip", new[]
            {
                new Vector2(0.001f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.12f), new Vector2(0.44f, 0.2f), new Vector2(0.36f, 0.55f),
                new Vector2(0.26f, 0.85f), new Vector2(0.14f, 1.05f), new Vector2(0.001f, 1.12f)
            }, 18, 3);

            // 1) 奶油状分层雪松（部分带星星）
            int k = 0;
            for (int i = 4; i < tb.Count; i += 9)
            {
                float side = (k % 2 == 0) ? 1f : -1f;
                bool both = k % 3 == 1;
                for (int b = 0; b < (both ? 2 : 1); b++)
                {
                    float sd = b == 0 ? side : -side;
                    float sc = 0.85f + tb.R(i, 41 + b) * 0.55f;
                    var f = Frame(tb.At(i, sd * (halfW + 6.2f + tb.R(i, 40 + b) * 5f)), Quaternion.LookRotation(tb.tangents[i], Vector3.up), sc);
                    P(toon, f, MeshKit.Capsule(0.26f, 0.8f, 10), 0f, 0.45f, 0f, 1f, 1f, 1f, brown);
                    for (int layer = 0; layer < 3; layer++)
                    {
                        float w = 3.7f - layer * 0.85f;
                        Color lc = layer == 2 ? snow : (layer == 0 ? pineD : pine);
                        P(toon, f, whip, 0f, 0.78f + layer * 1.12f, 0f, w, w * 0.98f, w, lc);
                    }
                    if (k % 4 == 0) P(glow, f, star, 0f, 4.62f, 0f, 0.62f, 0.62f, 0.62f, gold, 0f, 20f, 0f);
                }
                k++;
            }
            // 2) Kenney Holiday Kit 雪人 / 驯鹿 / 雪橇 / 雪松 / 礼物 / 胡桃夹子（CC0）
            int nk = 0;
            for (int i = 8; i < tb.Count; i += 21)
            {
                float side = (nk % 2 == 0) ? 1f : -1f;
                Vector3 bp = tb.At(i, side * (halfW + 7.0f + tb.R(i, 55) * 1.8f));
                Quaternion rot = Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up) * Quaternion.Euler(0f, (tb.R(i, 56) - 0.5f) * 26f, 0f);
                KenneyLib.Spawn("Holiday", "snowman-hat", parent, bp, rot, 3.5f + tb.R(i, 57) * 0.6f, "colormap.png", null, 0.42f, 0.25f);
                if (nk % 2 == 0)
                {
                    Vector3 bp2 = bp + tb.tangents[i] * 2.6f - tb.rights[i] * side * 0.7f;
                    KenneyLib.Spawn("Holiday", nk % 4 == 0 ? "reindeer" : "sled", parent, bp2, rot * Quaternion.Euler(0f, 30f, 0f), nk % 4 == 0 ? 2.9f : 2.0f, "colormap.png", null, 0.4f, 0.24f);
                }
                if (nk % 3 == 0)
                {
                    Vector3 bp3 = bp - tb.tangents[i] * 2.4f + tb.rights[i] * side * 0.9f;
                    KenneyLib.Spawn("Holiday", nk % 2 == 0 ? "present-a-cube" : "present-b-round", parent, bp3, rot, 1.5f, "colormap.png", null, 0.42f, 0.25f);
                }
                nk++;
            }
            string[] snowTrees = { "tree-snow-a", "tree-snow-b", "tree-snow-c", "tree-decorated-snow" };
            int sk2 = 0;
            for (int i = 6; i < tb.Count; i += 13)
            {
                float side = (sk2 % 2 == 0) ? 1f : -1f;
                string mdl = snowTrees[sk2 % snowTrees.Length];
                Vector3 bp = tb.At(i, side * (halfW + 8.6f + tb.R(i, 60) * 3.6f));
                KenneyLib.Spawn("Holiday", mdl, parent, bp, Quaternion.LookRotation(tb.tangents[i], Vector3.up) * Quaternion.Euler(0f, sk2 * 37f, 0f), 5.4f + tb.R(i, 61) * 1.8f, "colormap.png", null, 0.38f, 0.24f);
                sk2++;
            }
            int wk = 0;
            for (int i = 15; i < tb.Count; i += 37)
            {
                float side = (wk % 2 == 0) ? 1f : -1f;
                Vector3 bp = tb.At(i, side * (halfW + 5.8f + tb.R(i, 62) * 0.8f));
                Quaternion wr = Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up);
                KenneyLib.Spawn("Holiday", "nutcracker", parent, bp, wr, 2.4f, "colormap.png", null, 0.42f, 0.24f);
                KenneyLib.Spawn("Holiday", wk % 2 == 0 ? "gingerbread-man" : "snow-pile", parent, bp + tb.tangents[i] * 1.6f, wr, wk % 2 == 0 ? 1.15f : 2.6f, "colormap.png", null, 0.4f, 0.24f);
                wk++;
            }
            // 3) 企鹅家族（保留程序化圆润造型）
            // 3) 企鹅家族（2~3 只一组）
            float[] pgFr = { 0.16f, 0.4f, 0.62f, 0.86f };
            for (int gi = 0; gi < pgFr.Length; gi++)
            {
                float side = (gi % 2 == 0) ? 1f : -1f;
                float s = (pgFr[gi] + 0.05f) * tb.Length;
                var f = Frame(tb.PointAt(s) + tb.RightAt(s) * (side * (halfW + 5.4f)), Quaternion.LookRotation(-tb.RightAt(s) * side, Vector3.up), 1f);
                Penguin(toon, f, 0f, 0f, 0.95f, 0f);
                Penguin(toon, f, 0.9f, -0.35f, 0.7f, 18f + gi * 9f);
                if (gi % 2 == 0) Penguin(toon, f, -0.85f, 0.2f, 0.6f, -22f);
            }
            // 4) 冰屋
            int ik = 0;
            for (int i = 26; i < tb.Count; i += 58)
            {
                float side = (ik % 2 == 0) ? 1f : -1f;
                var f = Frame(tb.At(i, side * (halfW + 11.5f + tb.R(i, 58) * 2f)), Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 1f);
                P(toon, f, MeshKit.Lathe("igloo", new[] { new Vector2(2.95f, 0f), new Vector2(2.86f, 1.2f), new Vector2(2.36f, 2.2f), new Vector2(1.42f, 2.86f), new Vector2(0.001f, 3.06f) }, 22, 3), 0f, 0f, 0f, 1f, 1f, 1f, snow);
                P(toon, f, MeshKit.Torus(0.95f, 0.36f, 18, 8), 0f, 1.05f, 2.62f, 1f, 1.15f, 1f, snowB, 90f, 0f, 0f);
                P(toon, f, egg, 0f, 0.98f, 2.56f, 1.5f, 1.9f, 0.72f, C(0.2f, 0.32f, 0.52f));
                ik++;
            }
            // 5) 冰晶簇 + 冰星雕塑
            int ck = 0;
            for (int i = 13; i < tb.Count; i += 21)
            {
                float side = (ck % 2 == 0) ? 1f : -1f;
                var f = Frame(tb.At(i, side * (halfW + 5.4f + tb.R(i, 44) * 1.8f)), Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 1f);
                for (int j = 0; j < 3 + (ck % 2); j++)
                {
                    float h = 2.0f + tb.R(i, 45 + j) * 2.2f;
                    float tilt = (j - 1) * 16f;
                    Color cc = j % 3 == 0 ? C(0.72f, 0.97f, 1f) : (j % 3 == 1 ? C(0.42f, 0.88f, 1f) : C(0.66f, 0.62f, 1f));
                    P(glow, f, MeshKit.Gem(6, 0.72f, 0.28f), (j - 1) * 0.5f, h * 0.28f, 0.1f * j, 1.0f + 0.15f * (j % 2), h, 1.0f, cc, tilt * 0.6f, 30f * j, tilt);
                }
                ck++;
            }
            int sk = 0;
            for (int i = 19; i < tb.Count; i += 67)
            {
                float side = (sk % 2 == 0) ? 1f : -1f;
                var f = Frame(tb.At(i, side * (halfW + 7.6f)), Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 1f);
                P(glow, f, MeshKit.Lathe("iceped", new[] { new Vector2(1.6f, 0f), new Vector2(1.5f, 0.3f), new Vector2(1.1f, 0.62f), new Vector2(0.82f, 1.35f), new Vector2(0.95f, 1.55f), new Vector2(0.001f, 1.62f) }, 20, 2), 0f, 0f, 0f, 1f, 1f, 1f, C(0.68f, 0.92f, 1f));
                P(glow, f, star, 0f, 3.15f, 0f, 1.9f, 1.9f, 1.2f, C(0.62f, 0.95f, 1f), 0f, 0f, 0f);
                sk++;
            }
            // 6) 雪堆
            int dk = 0;
            for (int i = 7; i < tb.Count; i += 11)
            {
                float side = (dk % 2 == 0) ? 1f : -1f;
                float sc = 2.6f + tb.R(i, 90) * 2.6f;
                Vector3 bp = tb.At(i, side * (halfW + 7.4f + tb.R(i, 91) * 2.5f));
                P(toon, Frame(bp, Quaternion.LookRotation(tb.tangents[i], Vector3.up), 1f), MeshKit.Blob(), 0f, sc * 0.1f, 0f, sc * 1.6f, sc * 0.7f, sc * 1.3f, dk % 3 == 0 ? snowB : snow);
                dk++;
            }
            Clouds(tb, toon, 30, halfW + 36f, halfW + 68f, 26f, 40f, C(0.86f, 0.93f, 1f));

            SpawnRoot(parent, "AuroraToon", toon, TrackBuilder.ToonVertexMat());
            SpawnRoot(parent, "AuroraGlow", glow, TrackBuilder.GlowVertexMat());
        }

        // ==================== 通用 Q 版点缀：表情云 / 花丛灌木 / 星星气球 ====================
        public static void BuildCuteBackdrop(TrackBuilder tb, Transform parent)
        {
            var def = tb.Def;
            float halfW = GameData.RoadHalfWidth;
            var toon = new MeshBuilder();
            var glow = new MeshBuilder();
            Color cloudCol = Color.Lerp(C(0.94f, 0.95f, 1f), def.cloudColor, 0.24f);
            Color eye = C(0.16f, 0.19f, 0.36f), pink = C(1f, 0.58f, 0.7f);

            // 1) 带表情的软云（在赛道两侧半空，面对来车）
            int ck = 0;
            for (int i = 10; i < tb.Count; i += 24)
            {
                float side = (ck % 2 == 0) ? 1f : -1f;
                float lat = side * (halfW + 15f + tb.R(i, 101) * 11f);
                Vector3 cp = tb.At(i, lat) + Vector3.up * (10.5f + tb.R(i, 102) * 6f);
                Vector3 dir = (-tb.rights[i] * side * 0.84f - tb.tangents[i] * 0.45f).normalized;
                var f = Frame(cp, Quaternion.LookRotation(dir, Vector3.up), 1f);
                float sz = 3.0f + tb.R(i, 103) * 1.4f;
                P(toon, f, MeshKit.Blob(), 0f, 0f, -0.3f * sz, sz * 2.1f, sz * 1.25f, sz * 1.4f, cloudCol);
                P(toon, f, MeshKit.Blob(), -sz * 0.92f, -sz * 0.2f, -0.25f * sz, sz * 1.2f, sz * 0.9f, sz * 1.1f, cloudCol);
                P(toon, f, MeshKit.Blob(), sz * 0.98f, -sz * 0.16f, -0.2f * sz, sz * 1.25f, sz * 0.95f, sz * 1.1f, cloudCol);
                // 表情：两只椭圆眼 + 高光 + 腮红 + 微笑
                P(toon, f, MeshKit.Egg(), -0.46f * sz, 0.12f * sz, 0.34f * sz, 0.34f * sz, 0.44f * sz, 0.22f * sz, eye);
                P(toon, f, MeshKit.Egg(), 0.46f * sz, 0.12f * sz, 0.34f * sz, 0.34f * sz, 0.44f * sz, 0.22f * sz, eye);
                P(toon, f, MeshKit.Sphere(8, 6), -0.52f * sz, 0.22f * sz, 0.44f * sz, 0.11f * sz, 0.11f * sz, 0.08f * sz, Color.white);
                P(toon, f, MeshKit.Sphere(8, 6), 0.4f * sz, 0.22f * sz, 0.44f * sz, 0.11f * sz, 0.11f * sz, 0.08f * sz, Color.white);
                P(toon, f, MeshKit.Egg(), -0.86f * sz, -0.16f * sz, 0.32f * sz, 0.28f * sz, 0.15f * sz, 0.14f * sz, pink);
                P(toon, f, MeshKit.Egg(), 0.86f * sz, -0.16f * sz, 0.32f * sz, 0.28f * sz, 0.15f * sz, 0.14f * sz, pink);
                P(toon, f, MeshKit.Egg(), 0f, -0.2f * sz, 0.4f * sz, 0.24f * sz, 0.13f * sz, 0.12f * sz, C(0.84f, 0.34f, 0.4f));
                ck++;
            }

            // 2) 护栏外的小灌木 + 发光小花
            Color bushA, bushB, fl1, fl2, fl3;
            switch (def.id)
            {
                case "candy": bushA = C(0.34f, 0.68f, 0.44f); bushB = C(0.26f, 0.58f, 0.4f); fl1 = C(1f, 0.6f, 0.74f); fl2 = C(1f, 0.86f, 0.44f); fl3 = C(1f, 1f, 1f); break;
                case "lantern": bushA = C(0.24f, 0.46f, 0.38f); bushB = C(0.34f, 0.28f, 0.5f); fl1 = C(1f, 0.52f, 0.6f); fl2 = C(1f, 0.82f, 0.42f); fl3 = C(1f, 0.8f, 0.88f); break;
                case "aurora": bushA = C(0.7f, 0.84f, 0.96f); bushB = C(0.54f, 0.7f, 0.92f); fl1 = C(0.66f, 0.93f, 1f); fl2 = C(1f, 0.84f, 0.52f); fl3 = C(1f, 1f, 1f); break;
                default: bushA = C(0.34f, 0.5f, 0.8f); bushB = C(0.5f, 0.38f, 0.82f); fl1 = C(1f, 0.48f, 0.7f); fl2 = C(1f, 0.86f, 0.48f); fl3 = C(0.52f, 0.9f, 1f); break;
            }
            int bk = 0;
            for (int i = 6; i < tb.Count; i += 8)
            {
                if (bk % 3 == 0) { bk++; continue; }
                float side = (bk % 2 == 0) ? 1f : -1f;
                Vector3 bp = tb.At(i, side * (halfW + 4.35f + tb.R(i, 104) * 0.4f));
                var f = Frame(bp, Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 0.85f + tb.R(i, 105) * 0.35f);
                P(toon, f, MeshKit.Blob(), 0f, 0.5f, 0f, 2.0f, 1.35f, 1.7f, bushA);
                P(toon, f, MeshKit.Blob(), -0.75f, 0.36f, 0.1f, 1.25f, 0.95f, 1.15f, bushB);
                P(toon, f, MeshKit.Blob(), 0.78f, 0.38f, -0.1f, 1.3f, 1.0f, 1.2f, bushA);
                Color fc = bk % 3 == 1 ? fl1 : (bk % 3 == 2 ? fl2 : fl3);
                P(glow, f, MeshKit.Sphere(8, 6), 0.2f, 0.98f, 0.42f, 0.3f, 0.3f, 0.22f, fc);
                P(glow, f, MeshKit.Sphere(8, 6), -0.62f, 0.82f, 0.25f, 0.26f, 0.26f, 0.2f, fc);
                P(glow, f, MeshKit.Sphere(8, 6), 0.78f, 0.72f, -0.3f, 0.22f, 0.22f, 0.18f, fc);
                bk++;
            }

            // 3) 星星气球 + 小气球束
            var star = MeshKit.Extrude("star", MeshKit.StarPts(5, 0.5f, 0.24f, 3), 0.3f, 0.08f);
            int sk = 0;
            for (int i = 13; i < tb.Count; i += 23)
            {
                float side = (sk % 2 == 0) ? 1f : -1f;
                Vector3 bp = tb.At(i, side * (halfW + 4.7f));
                var f = Frame(bp, Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up), 1f);
                Color bc = sk % 3 == 0 ? C(1f, 0.94f, 0.98f) : (sk % 3 == 1 ? C(0.84f, 0.96f, 1f) : C(1f, 0.95f, 0.82f));
                Color sc = sk % 3 == 0 ? C(1f, 0.45f, 0.66f) : (sk % 3 == 1 ? C(0.34f, 0.76f, 1f) : C(1f, 0.74f, 0.28f));
                PT(toon, f, C(1f, 0.96f, 0.9f), 0.03f, 6, V(0f, 0f, 0f), V(0.12f, 1.6f, 0.04f), V(0.26f, 3.1f, 0.08f));
                P(toon, f, star, 0.28f, 3.55f, 0.08f, 0.95f, 0.95f, 0.95f, sc, 0f, sk * 24f, 0f);
                P(glow, f, MeshKit.Sphere(10, 8), -0.75f, 2.7f, 0.3f, 0.52f, 0.64f, 0.52f, bc);
                P(glow, f, MeshKit.Sphere(10, 8), -0.92f, 3.28f, 0.36f, 0.42f, 0.52f, 0.42f, bc);
                PT(toon, f, C(1f, 0.96f, 0.9f), 0.022f, 6, V(0.26f, 3.1f, 0.08f), V(-0.25f, 2.9f, 0.2f), V(-0.72f, 2.9f, 0.3f));
                sk++;
            }
            SpawnRoot(parent, "CuteToon", toon, TrackBuilder.ToonVertexMat());
            SpawnRoot(parent, "CuteGlow", glow, TrackBuilder.GlowVertexMat());
        }

        // ==================== 赛道通用装饰：Kenney Racing Kit / ToyCar Kit（CC0） ====================
        public static void BuildRacingDressing(TrackBuilder tb, Transform parent)
        {
            float halfW = GameData.RoadHalfWidth;
            // 看台（发车直道两侧，面向赛道）
            float[] gS = { 0.008f, 0.028f, 0.05f };
            for (int gi = 0; gi < 3; gi++)
            {
                float s = gS[gi] * tb.Length;
                float side = gi % 2 == 0 ? 1f : -1f;
                Vector3 bp = tb.PointAt(s) + tb.RightAt(s) * (side * (halfW + 10.6f));
                Quaternion rot = Quaternion.LookRotation(-tb.RightAt(s) * side, Vector3.up);
                KenneyLib.Spawn("Racing", gi == 1 ? "grandStandCovered" : (gi == 2 ? "grandStandRound" : "grandStand"), parent, bp, rot,
                    gi == 2 ? 9.5f : 10.5f, "colormap.png", null, 0.36f, 0.22f, -90f);
            }
            // 起跑区旗杆
            for (int k = 0; k < 8; k++)
            {
                int i = 2 + k * 2;
                if (i >= tb.Count) break;
                float side = k % 2 == 0 ? 1f : -1f;
                string mdl = k < 2 ? "flagCheckers" : (k % 4 == 0 ? "flagRed" : (k % 4 == 2 ? "flagGreen" : "flagCheckers"));
                KenneyLib.Spawn("Racing", mdl, parent, tb.At(i, side * (halfW + 4.4f)), Quaternion.LookRotation(tb.tangents[i], Vector3.up) * Quaternion.Euler(0f, 20f, 0f), 4.4f);
            }
            // 旗帜塔 / 帐篷
            int k2 = 0;
            for (int i = 5; i < tb.Count; i += 15)
            {
                float side = (k2 % 2 == 0) ? 1f : -1f;
                string mdl = (k2 % 5 == 0) ? "bannerTowerRed" : ((k2 % 5 == 1) ? "bannerTowerGreen" : ((k2 % 5 == 2) ? "tentLong" : ((k2 % 5 == 3) ? "bannerTowerRed" : "tent")));
                float size = mdl.StartsWith("bannerTower") ? 4.6f : (mdl == "tentLong" ? 4.2f : 3.2f);
                Vector3 bp = tb.At(i, side * (halfW + 6.8f + tb.R(i, 95) * 1.6f));
                KenneyLib.Spawn("Racing", mdl, parent, bp, Quaternion.LookRotation(-tb.rights[i] * side, Vector3.up) * Quaternion.Euler(0f, (tb.R(i, 96) - 0.5f) * 24f, 0f), size, "colormap.png", null, 0.36f, 0.22f);
                k2++;
            }
            // 雪糕筒（ToyCar item-cone）摆在内侧路肩边
            int ck = 0;
            for (int i = 3; i < tb.Count; i += 9)
            {
                float side = (ck % 2 == 0) ? 1f : -1f;
                Vector3 bp = tb.At(i, side * (halfW + 1.15f + (ck % 3) * 0.35f));
                KenneyLib.Spawn("ToyCar", "item-cone", parent, bp, Quaternion.LookRotation(tb.tangents[i], Vector3.up), 1.15f, "colormap.png", null, 0.45f, 0.26f);
                ck++;
            }
        }
    }
}

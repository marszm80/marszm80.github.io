using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>程序化 Q 版赛道：主题贴图路面、护栏、起跑门楼、加速带、金币、主题装饰与天空穹顶。</summary>
    public class TrackBuilder : MonoBehaviour
    {
        public class Coin
        {
            public float s, x, phase;
            public Vector3 basePos;
            public bool collected;
            public GameObject go;
        }

        public Vector3[] points;
        public Vector3[] tangents;
        public Vector3[] rights;
        public float[] curves;
        public float spacing = GameData.StepLength;
        public float Length { get; private set; }
        public int Count => points != null ? points.Length : 0;
        public GameData.TrackDef Def { get; private set; }
        public readonly List<Coin> coins = new List<Coin>();
        public readonly List<float> padCenters = new List<float>();
        public Vector2[] minimap;
        public Transform skyDome;
        private float mmMinX, mmMinZ, mmScale = 1f, mmOffX, mmOffZ;

        public const float PadHalfLength = 3.5f;
        public const float PadHalfWidth = 0.46f;

        private static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Mesh> MeshCache = new Dictionary<string, Mesh>();
        private static readonly Dictionary<Texture2D, int> TexIds = new Dictionary<Texture2D, int>();

        private static int TexId(Texture2D tex)
        {
            if (tex == null) return 0;
            if (!TexIds.TryGetValue(tex, out int id)) { id = TexIds.Count + 1; TexIds[tex] = id; }
            return id;
        }
        private static Material litBase, unlitTexBase, unlitColorBase, spriteBase;
        private static Mesh coneMesh, boxMesh, quadMesh;

        // ==================== 材质 ====================
        private static string ColorKey(Color c)
        {
            return ((int)(Mathf.Clamp01(c.r) * 255f)).ToString("X2") + ((int)(Mathf.Clamp01(c.g) * 255f)).ToString("X2")
                 + ((int)(Mathf.Clamp01(c.b) * 255f)).ToString("X2") + ((int)(Mathf.Clamp01(c.a) * 255f)).ToString("X2");
        }

        private static Material BaseMat(string res, string shader, ref Material cache)
        {
            if (cache != null) return cache;
            var m = Resources.Load<Material>("Mats/" + res);
            if (m == null)
            {
                var sh = Shader.Find(shader);
                if (sh == null) sh = Shader.Find("Sprites/Default");
                m = new Material(sh);
            }
            cache = m;
            return cache;
        }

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

        /// <summary>受光材质（Legacy Diffuse：支持方向光、环境光与雾）。</summary>
        public static Material LitMaterial(Color c)
        {
            string key = "lit:" + ColorKey(c);
            if (MatCache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(BaseMat("Lit", "Legacy Shaders/Diffuse", ref litBase));
            if (m.HasProperty("_Color")) m.color = c;
            MatCache[key] = m;
            return m;
        }

        /// <summary>不受光纯色（自发光装饰）。</summary>
        public static Material GlowMaterial(Color c)
        {
            string key = "glow:" + ColorKey(c);
            if (MatCache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(BaseMat("UnlitColor", "Unlit/Color", ref unlitColorBase));
            if (m.HasProperty("_Color")) m.color = c;
            MatCache[key] = m;
            return m;
        }

        public static Material LitTexture(Texture2D tex, Color tint, string key)
        {
            string k = "lt:" + key + ":" + ColorKey(tint);
            if (MatCache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(BaseMat("Lit", "Legacy Shaders/Diffuse", ref litBase));
            m.mainTexture = tex;
            if (m.HasProperty("_Color")) m.color = tint;
            MatCache[k] = m;
            return m;
        }

        public static Material UnlitTexture(Texture2D tex, Color tint)
        {
            string k = "ut:" + TexId(tex) + ":" + ColorKey(tint);
            if (MatCache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(BaseMat("UnlitTex", "Unlit/Texture", ref unlitTexBase));
            m.mainTexture = tex;
            if (m.HasProperty("_Color")) m.color = tint;
            MatCache[k] = m;
            return m;
        }

        public static Material SpriteMaterial(Texture2D tex, Color tint)
        {
            string k = "sp:" + TexId(tex) + ":" + ColorKey(tint);
            if (MatCache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(BaseMat("Sprite", "Sprites/Default", ref spriteBase));
            m.mainTexture = tex;
            if (m.HasProperty("_Color")) m.color = tint;
            MatCache[k] = m;
            return m;
        }


        // ==================== 网格缓存 ====================
        private static Mesh Builtin(string name)
        {
            if (MeshCache.TryGetValue(name, out var m) && m != null) return m;
            m = Resources.GetBuiltinResource<Mesh>(name);
            MeshCache[name] = m;
            return m;
        }

        /// <summary>单位圆锥：底面半径 0.5（直径 1）在 y=0，顶点在 (0,1,0)。</summary>
        public static Mesh GetConeMesh()
        {
            if (coneMesh != null) return coneMesh;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            const int seg = 14;
            v.Add(new Vector3(0f, 1f, 0f)); uv.Add(new Vector2(0.5f, 1f));
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                v.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f));
                uv.Add(new Vector2(i / (float)seg, 0f));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = 1 + i, b = 1 + (i + 1) % seg;
                t.Add(0); t.Add(a); t.Add(b);
            }
            int c = v.Count;
            v.Add(Vector3.zero); uv.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < seg; i++)
            {
                int a = 1 + i, b = 1 + (i + 1) % seg;
                t.Add(c); t.Add(a); t.Add(b);
            }
            var mesh = new Mesh { name = "M80Cone" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            coneMesh = mesh;
            return coneMesh;
        }

        /// <summary>带 UV 的单位立方体（贴图楼宇用，仅 5 个面）。</summary>
        private static Mesh GetBoxMesh()
        {
            if (boxMesh != null) return boxMesh;
            const float h = 0.5f;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            System.Action<Vector3, Vector3, Vector3, Vector3> face = (a, b, c, d) =>
            {
                int i0 = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
                t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2); t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 3);
            };
            face(new Vector3(h, -h, -h), new Vector3(h, h, -h), new Vector3(h, h, h), new Vector3(h, -h, h));      // +X
            face(new Vector3(-h, -h, h), new Vector3(-h, h, h), new Vector3(-h, h, -h), new Vector3(-h, -h, -h)); // -X
            face(new Vector3(h, -h, h), new Vector3(h, h, h), new Vector3(-h, h, h), new Vector3(-h, -h, h));     // +Z
            face(new Vector3(-h, -h, -h), new Vector3(-h, h, -h), new Vector3(h, h, -h), new Vector3(h, -h, -h)); // -Z
            face(new Vector3(-h, h, -h), new Vector3(-h, h, h), new Vector3(h, h, h), new Vector3(h, h, -h));     // +Y
            face(new Vector3(-h, -h, h), new Vector3(-h, -h, -h), new Vector3(h, -h, -h), new Vector3(h, -h, h)); // -Y
            var mesh = new Mesh { name = "M80Box" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            boxMesh = mesh;
            return boxMesh;
        }

        /// <summary>1x1 面片，正面朝本地 -Z（LookRotation(-normal) 即可面向 normal）。</summary>
        private static Mesh GetQuadMesh()
        {
            if (quadMesh != null) return quadMesh;
            const float h = 0.5f;
            var v = new List<Vector3> { new Vector3(-h, -h, 0), new Vector3(-h, h, 0), new Vector3(h, h, 0), new Vector3(h, -h, 0) };
            var uv = new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            var t = new List<int> { 0, 1, 2, 0, 2, 3 };
            var mesh = new Mesh { name = "M80Quad" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            quadMesh = mesh;
            return quadMesh;
        }

        private class MeshBuf
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Color> c = new List<Color>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> t = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c1, Vector3 d, Color col)
            {
                QuadUV(a, b, c1, d, col, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            }

            public void QuadUV(Vector3 a, Vector3 b, Vector3 c1, Vector3 d, Color col, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c1); v.Add(d);
                c.Add(col); c.Add(col); c.Add(col); c.Add(col);
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }

            public void DoubleQuad(Vector3 a, Vector3 b, Vector3 c1, Vector3 d, Color col)
            {
                Quad(a, b, c1, d, col);
                Quad(d, c1, b, a, col);
            }

            public void ToMesh(string name, Transform parent, Material mat)
            {
                if (v.Count == 0) return;
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var mesh = new Mesh { name = name };
                if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        // ==================== 纹理生成 ====================
        private static float H(int x, int y)
        {
            unchecked
            {
                uint n = (uint)(x * 374761393 + y * 668265263);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xFFFFFF) / 16777215f;
            }
        }

        private static Texture2D NewTex(int w, int h, bool repeat = true)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        private static Texture2D RoadTexture(Color road, Color edge, Color dash)
        {
            const int S = 128;
            var t = NewTex(S, S);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float n = H(x, y) * 0.55f + H(x / 3, y / 3) * 0.45f;
                    Color c = road * (0.94f + n * 0.12f);
                    if (H(x * 7 + 3, y * 5 + 1) > 0.966f) c = Color.Lerp(c, Color.white, 0.14f);
                    if ((x >= 2 && x <= 6) || (x >= S - 7 && x <= S - 3)) c = Color.Lerp(c, edge, 0.86f);
                    if (((x >= 40 && x <= 44) || (x >= 84 && x <= 88)) && y < 56) c = Color.Lerp(c, dash, 0.9f);
                    c.a = 1f;
                    px[y * S + x] = c;
                }
            }
            t.SetPixels(px); t.Apply(true);
            return t;
        }

        private static Texture2D GroundTexture(GameData.TrackDef def)
        {
            const int S = 128;
            var t = NewTex(S, S);
            var px = new Color[S * S];
            Color g0 = def.ground, g1 = def.groundAlt;
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    Color c;
                    if (def.id == "candy")
                    {
                        c = Color.Lerp(g0, g1, 0.5f + 0.5f * Mathf.Sin(y * Mathf.PI * 2f / 16f));
                        c *= 0.95f + H(x / 2, y / 2) * 0.1f;
                        int fx = 16, fy = 16;
                        if (H(x / 32 + 5, y / 32 + 9) > 0.82f) { fx += 9; fy += 7; }
                        int dx = Mathf.Abs(x - fx), dy = Mathf.Abs(y - fy);
                        if ((dx <= 1 && dy <= 5) || (dy <= 1 && dx <= 5)) c = Color.Lerp(c, new Color(1f, 0.96f, 0.86f), 0.85f);
                        if (dx <= 2 && dy <= 2) c = Color.Lerp(c, new Color(1f, 0.84f, 0.36f), 0.92f);
                    }
                    else if (def.id == "neon")
                    {
                        c = g0 * (0.92f + H(x, y) * 0.14f);
                        Color line = Color.Lerp(def.accent2, def.accent, 0.5f);
                        if ((x % 32) <= 1 || (y % 32) <= 1) c = Color.Lerp(c, line, 0.4f);
                        int gx = x % 32, gy = y % 32;
                        if (gx <= 2 && gy <= 2) c = Color.Lerp(c, ((x / 32 + y / 32) % 2 == 0) ? def.accent : def.accent2, 0.95f);
                        if (H(x * 3 + 11, y * 3 + 7) > 0.993f) c = Color.Lerp(c, Color.white, 0.5f);
                    }
                    else if (def.id == "lantern")
                    {
                        c = g0 * (0.92f + H(x, y) * 0.14f);
                        if ((x % 32) <= 1 || (y % 32) <= 1) c = Color.Lerp(c, def.accent2, 0.15f);
                        int gx = x % 32 - 16, gy = y % 32 - 16;
                        float r = Mathf.Sqrt(gx * gx + gy * gy);
                        if (r <= 9.5f && r >= 7f) c = Color.Lerp(c, def.accent2, 0.68f);
                        if (r <= 3.2f) c = Color.Lerp(c, def.accent, 0.85f);
                        if (H(x * 5 + 9, y * 5 + 4) > 0.994f) c = Color.Lerp(c, new Color(1f, 0.92f, 0.7f), 0.6f);
                    }
                    else
                    {
                        float wave = Mathf.Sin(y * 0.16f + Mathf.Sin(x * 0.055f) * 2.4f);
                        c = Color.Lerp(g1, g0, 0.5f + 0.5f * wave);
                        c *= 0.96f + H(x, y) * 0.07f;
                        if (H(x * 11 + 5, y * 7 + 2) > 0.972f) c = Color.Lerp(c, Color.white, 0.8f);
                    }
                    c.a = 1f;
                    px[y * S + x] = c;
                }
            }
            t.SetPixels(px); t.Apply(true);
            return t;
        }

        private static Texture2D FacadeTexture(Color wall, Color winA, Color winB, Color trim)
        {
            const int S = 64;
            var t = NewTex(S, S);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    Color c = wall * (0.9f + H(x, y) * 0.14f);
                    if (y >= S - 3) c = trim;
                    else if (y <= 2) c = wall * 0.55f;
                    else
                    {
                        int wx = x % 16, wy = (y - 4) % 16;
                        if (wx >= 4 && wx <= 11 && wy >= 4 && wy <= 11)
                        {
                            float h = H(x / 16 + 17, y / 16 + 3);
                            if (h > 0.24f)
                            {
                                Color wc = h > 0.64f ? winB : winA;
                                float glow = (wx >= 5 && wx <= 10 && wy >= 5 && wy <= 10) ? 1f : 0.74f;
                                c = wc * glow;
                            }
                            else c = wall * 0.42f;
                        }
                        if ((y - 4) % 16 == 0) c = Color.Lerp(c, wall * 0.6f, 0.6f);
                    }
                    c.a = 1f;
                    px[y * S + x] = c;
                }
            }
            t.SetPixels(px); t.Apply(true);
            return t;
        }

        private static Texture2D SkyTexture(GameData.TrackDef def)
        {
            // 穹顶经度 v：0=脚下 -30°，0.25=地平线，1=天顶；穹顶 UV 与之一致，所以地平线以下的渐变很短
            const int W = 64, HH = 256;
            const float VH = 0.25f;
            var t = NewTex(W, HH, false);
            t.wrapModeU = TextureWrapMode.Repeat;
            t.wrapModeV = TextureWrapMode.Clamp;
            var px = new Color[W * HH];
            bool aurora = def.id == "aurora";
            Color horizon = Color.Lerp(def.skyGround, def.skyTint, 0.72f);
            Color top = Color.Lerp(def.sky, def.skyTint, aurora ? 0.12f : 0.3f);
            Color glow = Color.Lerp(def.accent, def.accent3, 0.5f);
            bool stars = def.atmosphere > 1.1f;
            for (int y = 0; y < HH; y++)
            {
                float v = y / (float)(HH - 1);
                Color c;
                float up = Mathf.Clamp01((v - VH) / (1f - VH));   // 0 地平线 .. 1 天顶
                if (v < VH)
                {
                    c = Color.Lerp(Color.Lerp(def.skyGround, horizon, 0.4f), horizon, Mathf.SmoothStep(0f, 1f, v / VH));
                }
                else
                {
                    c = Color.Lerp(horizon, top, Mathf.Pow(up, 0.72f));
                    float band = Mathf.Exp(-Mathf.Pow(up * 16f, 2f));
                    c = Color.Lerp(c, glow, band * 0.2f);
                }
                c.a = 1f;
                for (int x = 0; x < W; x++)
                {
                    Color cc = c;
                    if (aurora && up > 0.02f && up < 0.92f)
                    {
                        float u = x / (float)W * Mathf.PI * 2f;
                        float h = (up - 0.02f) / 0.9f;
                        float env = Mathf.Sin(Mathf.Clamp01(h * 1.12f) * Mathf.PI);
                        float wave1 = Mathf.Sin(u * 2f + Mathf.Sin(h * 5f + 0.6f) * 1.5f + h * 2.2f);
                        float wave2 = Mathf.Sin(u * 3f - Mathf.Sin(h * 4f + 2.1f) * 1.2f - h * 1.4f + 1.2f);
                        float band1 = Mathf.Pow(Mathf.Max(0f, wave1), 3f);
                        float band2 = Mathf.Pow(Mathf.Max(0f, wave2), 5f);
                        float lum = env * (0.95f * band1 + 0.7f * band2);
                        lum *= 0.72f + 0.28f * Mathf.Sin(h * 64f + u * 2f);
                        Color ac = Color.Lerp(new Color(0.52f, 0.34f, 1f), new Color(0.22f, 1f, 0.7f), Mathf.Clamp01(band1 * 1.3f + 0.15f));
                        ac = Color.Lerp(ac, new Color(0.6f, 0.97f, 1f), Mathf.Clamp01(band2));
                        cc = Color.Lerp(cc, ac, Mathf.Clamp01(lum * 1.0f));
                    }
                    if (stars && up > 0.06f)
                    {
                        float sh = H(x * 37 + 11, y * 7 + 3);
                        if (sh > 0.955f) cc = Color.Lerp(cc, Color.white, Mathf.Clamp01((sh - 0.955f) * 26f) * up * (0.4f + 0.6f * H(x + 5, y + 77)));
                    }
                    px[y * W + x] = cc;
                }
            }
            t.SetPixels(px); t.Apply(true);
            return t;
        }

        // ==================== 构建入口 ====================
        public void Build(GameData.TrackDef def, Transform parent)
        {
            Def = def;
            coins.Clear();
            padCenters.Clear();
            // 统计总步数与总转角，把总转角修正到整圈（360°），再平滑闭合首尾位置，保证赛道是真正的闭环
            int totalSteps = 0;
            float totalTurn = 0f;
            foreach (var b in def.blocks)
            {
                totalSteps += b.steps;
                totalTurn += b.curve * b.steps * GameData.CurveRate;
            }
            float targetTurn = Mathf.Round(totalTurn / (Mathf.PI * 2f)) * Mathf.PI * 2f;
            if (Mathf.Abs(targetTurn) < 0.5f) targetTurn = (totalTurn >= 0f ? 1f : -1f) * Mathf.PI * 2f;
            float extraStep = (targetTurn - totalTurn) / Mathf.Max(1, totalSteps);
            float extraCurve = extraStep / GameData.CurveRate;
            var rawPoints = new List<Vector3>();
            var rawCurves = new List<float>();
            float heading = 0f;
            Vector3 p = Vector3.zero;
            foreach (var b in def.blocks)
            {
                for (int i = 0; i < b.steps; i++)
                {
                    float t = (i + 0.5f) / Mathf.Max(1, b.steps);
                    float hill = b.hill * 2.6f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                    rawPoints.Add(new Vector3(p.x, hill, p.z));
                    rawCurves.Add(b.curve * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.95f + b.curve * 0.05f + extraCurve);
                    heading += b.curve * GameData.CurveRate + extraStep;
                    p += new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading)) * spacing;
                }
            }
            int n = rawPoints.Count;
            // 平滑闭合：把首尾位置差用 smoothstep 均摊到整圈，避免接缝处出现横穿赛道的“跳线”
            Vector3 gap = new Vector3(-p.x, 0f, -p.z);
            for (int i = 0; i < n; i++)
            {
                float s = i / (float)n;
                float sm = s * s * (3f - 2f * s);
                rawPoints[i] += new Vector3(gap.x * sm, 0f, gap.z * sm);
            }
            points = new Vector3[n]; tangents = new Vector3[n]; rights = new Vector3[n]; curves = new float[n];
            Length = n * spacing;
            for (int i = 0; i < n; i++)
            {
                points[i] = rawPoints[i];
                var prev = rawPoints[(i - 1 + n) % n];
                var next = rawPoints[(i + 1) % n];
                var t = next - prev;
                t.y = 0f;
                if (t.sqrMagnitude < 1e-4f) t = Vector3.forward;
                tangents[i] = t.normalized;
                rights[i] = Vector3.Cross(Vector3.up, tangents[i]).normalized;
                curves[i] = rawCurves[i];
            }
            BuildMinimap();
            BuildTrackMeshes(def, parent);
            BuildRails(def, parent);
            BuildStartArea(def, parent);
            BuildPads(def, parent);
            BuildCoins(def, parent);
            BuildProps(def, parent);
            BuildSky(def, parent);
        }

        private void BuildMinimap()
        {
            var pts = new List<Vector2>();
            int step = Mathf.Max(1, Count / 72);
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            for (int i = 0; i < Count; i += step)
            {
                var pt = new Vector2(points[i].x, points[i].z);
                pts.Add(pt);
                minX = Mathf.Min(minX, pt.x); maxX = Mathf.Max(maxX, pt.x);
                minZ = Mathf.Min(minZ, pt.y); maxZ = Mathf.Max(maxZ, pt.y);
            }
            float w = Mathf.Max(1f, maxX - minX), h = Mathf.Max(1f, maxZ - minZ);
            float sc = 1f / Mathf.Max(w, h);
            float offX = (1f - w * sc) * 0.5f, offZ = (1f - h * sc) * 0.5f;
            mmMinX = minX; mmMinZ = minZ; mmScale = sc; mmOffX = offX; mmOffZ = offZ;
            for (int i = 0; i < pts.Count; i++)
                pts[i] = new Vector2((pts[i].x - minX) * sc + offX, (pts[i].y - minZ) * sc + offZ);
            minimap = pts.ToArray();
        }

        /// <summary>把赛道距离 s 映射到 0..1 的小地图归一化坐标（与 minimap 折线同一坐标系）。</summary>
        public Vector2 MinimapPos(float s)
        {
            Vector3 p = PointAt(s);
            return new Vector2((p.x - mmMinX) * mmScale + mmOffX, (p.z - mmMinZ) * mmScale + mmOffZ);
        }

        // ==================== 采样 API ====================
        public float Wrap(float s)
        {
            if (Length <= 0f) return 0f;
            return ((s % Length) + Length) % Length;
        }

        public float WrapDelta(float a, float b)
        {
            if (Length <= 0f) return a - b;
            return Mathf.Repeat(a - b + Length * 0.5f, Length) - Length * 0.5f;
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

        private Vector3 Pos(float s, float xNorm, float h) => PosAt(s, xNorm, h);
        private Vector3 At(int i, float lateral) => points[i] + rights[i] * lateral;
        private static float R(int i, int salt) => H(i * 13 + salt * 7 + 3, i * 5 + salt * 11 + 1);

        // ==================== 路面 / 地面 / 路肩 ====================
        private static void QuadUp(MeshBuf buf, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
        {
            if (Vector3.Cross(b - a, c - a).y < 0f) { var tmp = b; b = d; d = tmp; }
            buf.Quad(a, b, c, d, col);
        }

        private static void QuadUpUV(MeshBuf buf, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            if (Vector3.Cross(b - a, c - a).y < 0f)
            {
                var tmp = b; b = d; d = tmp;
                var tu = ub; ub = ud; ud = tu;
            }
            buf.QuadUV(a, b, c, d, Color.white, ua, ub, uc, ud);
        }

        private Vector3 Off(int i, float lateral, float up) => points[i] + rights[i] * lateral + Vector3.up * up;

        private void BuildTrackMeshes(GameData.TrackDef def, Transform parent)
        {
            var road = new MeshBuf();
            var ground = new MeshBuf();
            var curbA = new MeshBuf();
            var curbB = new MeshBuf();
            const float halfW = GameData.RoadHalfWidth;
            const float curbW = 3.3f;
            const float roadTile = 9.2f, groundTile = 24f;
            const float groundOuter = halfW + 96f;
            for (int i = 0; i < Count; i++)
            {
                int j = (i + 1) % Count;
                float s0 = i * spacing, s1 = (i + 1) * spacing;
                float v0 = s0 / roadTile, v1 = s1 / roadTile;
                // 路面
                QuadUpUV(road, Off(i, -halfW, 0f), Off(j, -halfW, 0f), Off(j, halfW, 0f), Off(i, halfW, 0f),
                    new Vector2(0f, v0), new Vector2(0f, v1), new Vector2(1f, v1), new Vector2(1f, v0));
                // 地面
                float g0 = s0 / groundTile, g1 = s1 / groundTile;
                float uLin = (halfW + curbW) / groundTile, uLout = groundOuter / groundTile;
                QuadUpUV(ground, Off(i, -groundOuter, -0.08f), Off(j, -groundOuter, -0.08f), Off(j, -halfW - curbW, -0.08f), Off(i, -halfW - curbW, -0.08f),
                    new Vector2(-uLout, g0), new Vector2(-uLout, g1), new Vector2(-uLin, g1), new Vector2(-uLin, g0));
                QuadUpUV(ground, Off(i, halfW + curbW, -0.08f), Off(j, halfW + curbW, -0.08f), Off(j, groundOuter, -0.08f), Off(i, groundOuter, -0.08f),
                    new Vector2(uLin, g0), new Vector2(uLin, g1), new Vector2(uLout, g1), new Vector2(uLout, g0));
                // 路肩（交替色块）
                var curb = ((i / 3) % 2 == 0) ? curbA : curbB;
                QuadUp(curb, Off(i, -halfW - curbW, 0.02f), Off(j, -halfW - curbW, 0.02f), Off(j, -halfW, 0.02f), Off(i, -halfW, 0.02f), Color.white);
                QuadUp(curb, Off(i, halfW, 0.02f), Off(j, halfW, 0.02f), Off(j, halfW + curbW, 0.02f), Off(i, halfW + curbW, 0.02f), Color.white);
            }
            var roadTex = RoadTexture(def.road, Color.Lerp(def.curbB, Color.white, 0.35f), Color.Lerp(def.curbB, Color.white, 0.2f));
            road.ToMesh("Road", parent, LitTexture(roadTex, Color.white, "road_" + def.id));
            ground.ToMesh("Ground", parent, LitTexture(GroundTexture(def), Color.white, "ground_" + def.id));
            curbA.ToMesh("CurbA", parent, GlowMaterial(def.curbA));
            curbB.ToMesh("CurbB", parent, GlowMaterial(def.curbB));
        }

        private void BuildRails(GameData.TrackDef def, Transform parent)
        {
            var rail = new MeshBuf();
            var trim = new MeshBuf();
            const float halfW = GameData.RoadHalfWidth;
            const float L = halfW + 3.55f;
            const float hWall = 0.86f;
            for (int i = 0; i < Count; i++)
            {
                int j = (i + 1) % Count;
                foreach (float side in new[] { -1f, 1f })
                {
                    float lat = side * L;
                    Vector3 b0 = Off(i, lat, 0.0f), t0 = Off(i, lat, hWall);
                    Vector3 b1 = Off(j, lat, 0.0f), t1 = Off(j, lat, hWall);
                    rail.DoubleQuad(b0, t0, t1, b1, Color.white);
                    Vector3 u0 = Off(i, lat, hWall), u1 = Off(j, lat, hWall);
                    Vector3 v0 = Off(i, lat, hWall + 0.18f), v1 = Off(j, lat, hWall + 0.18f);
                    trim.DoubleQuad(u0, v0, v1, u1, Color.white);
                }
            }
            rail.ToMesh("Rail", parent, GlowMaterial(Color.Lerp(def.railColor, new Color(0.12f, 0.08f, 0.24f), 0.35f)));
            trim.ToMesh("RailTrim", parent, GlowMaterial(Color.Lerp(def.railColor, Color.white, 0.55f)));
        }

        // ==================== 起跑区 / 门楼 ====================
        private void BuildStartArea(GameData.TrackDef def, Transform parent)
        {
            var root = new GameObject("StartArea").transform;
            root.SetParent(parent, false);
            var white = new MeshBuf();
            var dark = new MeshBuf();
            const float halfW = GameData.RoadHalfWidth;
            for (int i = 0; i < 3; i++)
            {
                int j = (i + 1) % Count;
                const int cols = 12;
                for (int c = 0; c < cols; c++)
                {
                    float x0 = Mathf.Lerp(-halfW, halfW, c / (float)cols), x1 = Mathf.Lerp(-halfW, halfW, (c + 1) / (float)cols);
                    var buf = ((c + i) % 2 == 0) ? white : dark;
                    QuadUp(buf, Off(i, x0, 0.035f), Off(j, x0, 0.035f), Off(j, x1, 0.035f), Off(i, x1, 0.035f), Color.white);
                }
            }
            white.ToMesh("StartWhite", root, GlowMaterial(new Color(0.97f, 0.96f, 1f)));
            dark.ToMesh("StartDark", root, GlowMaterial(new Color(0.10f, 0.08f, 0.2f)));

            Vector3 c0 = PointAt(0f), t0 = TangentAt(0f), r0 = RightAt(0f);
            Quaternion yaw = Quaternion.LookRotation(t0, Vector3.up);
            Color pillar = Color.Lerp(def.accent, new Color(0.2f, 0.13f, 0.4f), 0.4f);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 basePos = c0 + r0 * (side * (halfW + 4.3f));
                Prim(PrimitiveType.Cube, root, basePos + Vector3.up * 4.3f, new Vector3(1.15f, 8.6f, 1.15f), pillar, yaw);
                Prim(PrimitiveType.Cube, root, basePos + Vector3.up * 0.45f, new Vector3(1.9f, 0.9f, 1.9f), def.curbA, yaw);
                Prim(PrimitiveType.Cube, root, basePos + Vector3.up * 8.0f, new Vector3(1.5f, 0.85f, 1.5f), def.curbB, yaw);
            }
            Vector3 beamPos = c0 + Vector3.up * 8.15f;
            Prim(PrimitiveType.Cube, root, beamPos, new Vector3(2f * (halfW + 5.0f), 1.05f, 1.35f), new Color(0.14f, 0.10f, 0.3f), yaw);
            Prim(PrimitiveType.Cube, root, beamPos + Vector3.up * 0.6f, new Vector3(2f * (halfW + 5.12f), 0.16f, 1.5f), def.curbA, yaw, true);
            Prim(PrimitiveType.Cube, root, beamPos + Vector3.up * (-0.6f), new Vector3(2f * (halfW + 5.12f), 0.16f, 1.5f), def.curbB, yaw, true);
            for (int i = 0; i < 9; i++)
            {
                float lx = Mathf.Lerp(-(halfW + 4.3f), halfW + 4.3f, i / 8f);
                Prim(PrimitiveType.Sphere, root, c0 + r0 * lx + Vector3.up * 7.42f - t0 * 0.75f, Vector3.one * 0.34f,
                    i % 2 == 0 ? def.curbB : def.accent3, null, true);
            }
            var logoTex = Resources.Load<Texture2D>("UI/logo");
            if (logoTex != null)
            {
                Vector3 lp = c0 + Vector3.up * 8.2f - t0 * 0.84f;
                MakeQuad(root, lp, 7.4f, 7.4f * logoTex.height / (float)logoTex.width, Quaternion.LookRotation(t0, Vector3.up), SpriteMaterial(logoTex, Color.white));
            }
        }

        // ==================== 加速带 ====================
        private void BuildPads(GameData.TrackDef def, Transform parent)
        {
            var baseBuf = new MeshBuf();
            var glowBuf = new MeshBuf();
            var edgeBuf = new MeshBuf();
            float[] fr = { 0.115f, 0.29f, 0.465f, 0.64f, 0.815f };
            foreach (float f in fr)
            {
                float pc = f * Length;
                padCenters.Add(pc);
                float x0 = -PadHalfWidth, x1 = PadHalfWidth;
                QuadUp(baseBuf, Pos(pc - 2.9f, x0, 0.042f), Pos(pc + 2.9f, x0, 0.042f), Pos(pc + 2.9f, x1, 0.042f), Pos(pc - 2.9f, x1, 0.042f), Color.white);
                QuadUp(edgeBuf, Pos(pc - 2.9f, x0, 0.05f), Pos(pc + 2.9f, x0, 0.05f), Pos(pc + 2.9f, x0 + 0.045f, 0.05f), Pos(pc - 2.9f, x0 + 0.045f, 0.05f), Color.white);
                QuadUp(edgeBuf, Pos(pc - 2.9f, x1 - 0.045f, 0.05f), Pos(pc + 2.9f, x1 - 0.045f, 0.05f), Pos(pc + 2.9f, x1, 0.05f), Pos(pc - 2.9f, x1, 0.05f), Color.white);
                for (int k = 0; k < 3; k++)
                {
                    float sA = pc - 1.75f + k * 1.7f;
                    // 左腿
                    QuadUp(glowBuf, Pos(sA + 0.55f, 0f, 0.058f), Pos(sA + 0.15f, 0f, 0.058f), Pos(sA - 0.85f, -0.36f, 0.058f), Pos(sA - 0.45f, -0.36f, 0.058f), Color.white);
                    // 右腿
                    QuadUp(glowBuf, Pos(sA + 0.55f, 0f, 0.058f), Pos(sA + 0.15f, 0f, 0.058f), Pos(sA - 0.85f, 0.36f, 0.058f), Pos(sA - 0.45f, 0.36f, 0.058f), Color.white);
                }
            }
            baseBuf.ToMesh("PadBase", parent, GlowMaterial(new Color(0.13f, 0.10f, 0.3f)));
            edgeBuf.ToMesh("PadEdge", parent, GlowMaterial(Color.Lerp(def.accent2, Color.white, 0.25f)));
            glowBuf.ToMesh("PadArrows", parent, GlowMaterial(new Color(1f, 0.84f, 0.22f)));
        }

        public int PadIndexAt(float s, float x)
        {
            for (int i = 0; i < padCenters.Count; i++)
                if (Mathf.Abs(WrapDelta(s, padCenters[i])) < PadHalfLength && Mathf.Abs(x) < PadHalfWidth + 0.06f) return i;
            return -1;
        }

        // ==================== 金币 ====================
        private bool NearPadOrStart(float s)
        {
            float w = Wrap(s);
            if (w < 14f || w > Length - 14f) return true;
            for (int i = 0; i < padCenters.Count; i++)
                if (Mathf.Abs(WrapDelta(s, padCenters[i])) < 7.5f) return true;
            return false;
        }

        private void BuildCoins(GameData.TrackDef def, Transform parent)
        {
            var root = new GameObject("Coins").transform;
            root.SetParent(parent, false);
            Color gold = new Color(1f, 0.78f, 0.2f), goldLight = new Color(1f, 0.95f, 0.62f);
            float[] lanes = { -0.42f, 0.02f, 0.42f };
            int run = 0;
            for (int i = 6; i < Count - 5; i += 14)
            {
                float x = lanes[(run * 2 + run / 3) % lanes.Length];
                for (int k = 0; k < 2; k++)
                {
                    float s = i * spacing + 2.3f + k * 2.7f;
                    if (NearPadOrStart(s)) continue;
                    Vector3 bp = Pos(s, x, 1.15f);
                    var cgo = new GameObject("Coin");
                    cgo.transform.SetParent(root, false);
                    cgo.transform.position = bp;
                    Prim(PrimitiveType.Cylinder, cgo.transform, bp, new Vector3(0.98f, 0.055f, 0.98f), gold, Quaternion.Euler(90f, 0f, 0f));
                    Prim(PrimitiveType.Sphere, cgo.transform, bp, new Vector3(0.5f, 0.5f, 0.5f), goldLight, null, true);
                    coins.Add(new Coin { s = s, x = x, basePos = bp, phase = run * 0.9f + k * 0.5f, go = cgo });
                }
                run++;
            }
        }

        public int TotalCoins => coins.Count;

        public int CollectCoins(float s, float x)
        {
            int got = 0;
            for (int i = 0; i < coins.Count; i++)
            {
                var c = coins[i];
                if (c.collected || c.go == null || !c.go.activeSelf) continue;
                if (Mathf.Abs(WrapDelta(c.s, s)) < 2.5f && Mathf.Abs(c.x - x) < 0.36f)
                {
                    c.collected = true;
                    c.go.SetActive(false);
                    got++;
                }
            }
            return got;
        }

        public void ResetCoins()
        {
            for (int i = 0; i < coins.Count; i++)
            {
                var c = coins[i];
                c.collected = false;
                if (c.go != null) c.go.SetActive(true);
            }
        }

        private void Update()
        {
            if (coins.Count == 0) return;
            float t = Time.time;
            for (int i = 0; i < coins.Count; i++)
            {
                var c = coins[i];
                if (c.go == null || !c.go.activeSelf) continue;
                c.go.transform.position = c.basePos + Vector3.up * (Mathf.Sin(t * 2.6f + c.phase) * 0.16f);
                c.go.transform.rotation = Quaternion.Euler(0f, t * 150f + c.phase * 57f, 0f);
            }
        }

        // ==================== 装饰素材辅助 ====================
        private static GameObject MakeMeshObject(string name, Transform parent, Vector3 pos, Vector3 scale, Quaternion rot, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.transform.rotation = rot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        private static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color, Quaternion? rot = null, bool glow = false)
        {
            return MakePrimitive(type, "P", parent, pos, scale, color, rot, glow);
        }

        /// <summary>用内置网格创建“纯视觉”几何体，不引入 Collider / Physics 模块，避免 WebGL 构建被裁剪后报错。</summary>
        public static GameObject MakePrimitive(PrimitiveType type, string name, Transform parent, Vector3 worldPos, Vector3 scale, Color color, Quaternion? rotation = null, bool glow = false)
        {
            string meshName = "Cube.fbx";
            if (type == PrimitiveType.Sphere) meshName = "Sphere.fbx";
            else if (type == PrimitiveType.Cylinder) meshName = "Cylinder.fbx";
            else if (type == PrimitiveType.Capsule) meshName = "Capsule.fbx";
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.localScale = scale;
            if (rotation.HasValue) go.transform.rotation = rotation.Value;
            go.AddComponent<MeshFilter>().sharedMesh = Builtin(meshName);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = glow ? GlowMaterial(color) : LitMaterial(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        public static GameObject Cone(Transform parent, Vector3 basePos, Vector3 scale, Color color, Quaternion? rot = null, bool glow = false, float alpha = 1f)
        {
            if (alpha < 0.999f)
            {
                var c = color; c.a = alpha;
                return MakeMeshObject("Cone", parent, basePos, scale, rot ?? Quaternion.identity, GetConeMesh(), SpriteMaterial(null, c));
            }
            return MakeMeshObject("Cone", parent, basePos, scale, rot ?? Quaternion.identity, GetConeMesh(), glow ? GlowMaterial(color) : LitMaterial(color));
        }


        private static void MakeQuad(Transform parent, Vector3 pos, float width, float height, Quaternion rot, Material mat)
        {
            MakeMeshObject("Quad", parent, pos, new Vector3(width, height, 1f), rot, GetQuadMesh(), mat);
        }

        private static void TexturedBox(Transform parent, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            MakeMeshObject("Box", parent, pos, scale, rot, GetBoxMesh(), mat);
        }

        public static void Tint(GameObject go, Color c)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            r.sharedMaterial = LitMaterial(c);
        }

        private void BuildClouds(Transform root, GameData.TrackDef def, int stride, float minLat, float maxLat, float minH, float maxH)
        {
            int k = 0;
            for (int i = 5; i < Count; i += stride)
            {
                float side = (k % 2 == 0) ? 1f : -1f;
                float lat = side * Mathf.Lerp(minLat, maxLat, R(i, 21));
                Vector3 c = At(i, lat) + Vector3.up * Mathf.Lerp(minH, maxH, R(i, 23));
                float sz = 7f + R(i, 25) * 6f;
                Color col = def.cloudColor;
                Prim(PrimitiveType.Sphere, root, c, new Vector3(sz * 1.55f, sz * 0.62f, sz), col, null, true);
                Prim(PrimitiveType.Sphere, root, c + new Vector3(sz * 0.82f, -sz * 0.1f, sz * 0.08f), new Vector3(sz * 0.92f, sz * 0.5f, sz * 0.82f), col, null, true);
                Prim(PrimitiveType.Sphere, root, c + new Vector3(-sz * 0.8f, -sz * 0.12f, -sz * 0.08f), new Vector3(sz * 0.86f, sz * 0.46f, sz * 0.76f), col, null, true);
                k++;
            }
        }

        // ==================== 主题装饰 ====================
        private void BuildProps(GameData.TrackDef def, Transform parent)
        {
            switch (def.id)
            {
                case "candy": BuildCandyProps(def, parent); break;
                case "lantern": BuildLanternProps(def, parent); break;
                case "aurora": BuildAuroraProps(def, parent); break;
                default: BuildNeonProps(def, parent); break;
            }
        }

        private void BuildNeonProps(GameData.TrackDef def, Transform parent)
        {
            var root = new GameObject("NeonCity").transform;
            root.SetParent(parent, false);
            const float halfW = GameData.RoadHalfWidth;
            var facA = LitTexture(FacadeTexture(new Color(0.16f, 0.11f, 0.36f), def.accent, def.accent2, def.accent), new Color(1.3f, 1.3f, 1.42f), "facneonA");
            var facB = LitTexture(FacadeTexture(new Color(0.10f, 0.09f, 0.27f), def.accent3, def.accent2, def.accent2), new Color(1.3f, 1.3f, 1.42f), "facneonB");
            var signTex = Resources.Load<Texture2D>("UI/track_neon");
            int idx = 0;
            for (int i = 2; i < Count; i += 12)
            {
                float side = (idx % 2 == 0) ? 1f : -1f;
                bool both = idx % 3 == 0;
                for (int b = 0; b < (both ? 2 : 1); b++)
                {
                    float sd = b == 0 ? side : -side;
                    float w = 4.8f + R(i, 3 + b) * 2.8f;
                    float h = 7.5f + R(i, 5 + b) * 11f;
                    float d = 5.2f + R(i, 7 + b) * 3f;
                    float lat = halfW + 10.5f + R(i, 9 + b) * 5.5f + w * 0.5f;
                    Vector3 pos = At(i, sd * lat) + Vector3.up * (h * 0.5f - 0.1f);
                    Quaternion rot = Quaternion.LookRotation(tangents[i], Vector3.up) * Quaternion.Euler(0f, (R(i, 11 + b) - 0.5f) * 18f, 0f);
                    TexturedBox(root, pos, new Vector3(w, h, d), rot, ((idx + b) % 2 == 0) ? facA : facB);
                    Color neon = (idx + b) % 3 == 0 ? def.accent : ((idx + b) % 3 == 1 ? def.accent2 : def.accent3);
                    Prim(PrimitiveType.Cube, root, pos + Vector3.up * (h * 0.5f + 0.42f), new Vector3(w * 0.8f, 0.5f, d * 0.72f), neon, rot, true);
                    if ((idx + b) % 4 == 0)
                        Prim(PrimitiveType.Sphere, root, pos + Vector3.up * (h * 0.5f + 1.4f), Vector3.one * 1.05f, neon, null, true);
                }
                if (idx % 4 == 2 && signTex != null)
                {
                    Vector3 bp = At(i, side * (halfW + 8.6f));
                    Vector3 normal = (-rights[i] * side - tangents[i] * 0.35f).normalized;
                    MakeQuad(root, bp + Vector3.up * 6.6f, 9.2f, 9.2f * signTex.height / signTex.width, Quaternion.LookRotation(-normal, Vector3.up), SpriteMaterial(signTex, Color.white));
                    Prim(PrimitiveType.Cube, root, bp + Vector3.up * 3.0f, new Vector3(0.36f, 6.0f, 0.36f), new Color(0.2f, 0.16f, 0.38f), Quaternion.LookRotation(tangents[i], Vector3.up));
                }
                idx++;
            }
            // 街灯
            int lk = 0;
            for (int i = 7; i < Count; i += 15)
            {
                float side = (lk % 2 == 0) ? 1f : -1f;
                Vector3 bp = At(i, side * (halfW + 5.0f));
                Vector3 toRoad = -rights[i] * side;
                Color pole = new Color(0.17f, 0.14f, 0.34f);
                Prim(PrimitiveType.Cylinder, root, bp + Vector3.up * 2.1f, new Vector3(0.24f, 2.1f, 0.24f), pole);
                Prim(PrimitiveType.Cube, root, bp + Vector3.up * 4.25f + toRoad * 0.8f, new Vector3(0.18f, 0.18f, 1.9f), pole, Quaternion.LookRotation(toRoad, Vector3.up));
                Vector3 lamp = bp + Vector3.up * 4.0f + toRoad * 1.65f;
                Prim(PrimitiveType.Sphere, root, lamp, Vector3.one * 0.62f, def.accent2, null, true);
                lk++;
            }
            BuildClouds(root, def, 24, halfW + 36f, halfW + 72f, 26f, 42f);
        }

        private void BuildCandyProps(GameData.TrackDef def, Transform parent)
        {
            var root = new GameObject("CandyLand").transform;
            root.SetParent(parent, false);
            const float halfW = GameData.RoadHalfWidth;
            Color[] pastel =
            {
                new Color(1f, 0.62f, 0.78f), new Color(0.55f, 0.9f, 0.72f), new Color(1f, 0.9f, 0.62f), new Color(0.72f, 0.72f, 1f)
            };
            Color trunk = new Color(0.64f, 0.42f, 0.34f);
            int idx = 0;
            for (int i = 4; i < Count; i += 11)
            {
                float side = (idx % 2 == 0) ? 1f : -1f;
                int kind = idx % 4;
                if (kind == 0 || kind == 2)
                {
                    // 棒棒糖树
                    Vector3 bp = At(i, side * (halfW + 6.3f + R(i, 2) * 2.6f));
                    float hh = 2.2f + R(i, 4) * 1.3f;
                    Prim(PrimitiveType.Cylinder, root, bp + Vector3.up * (hh * 0.5f), new Vector3(0.44f, hh * 0.5f, 0.44f), trunk);
                    float r = 1.9f + R(i, 6) * 0.8f;
                    Color c = pastel[(idx / 2) % pastel.Length];
                    Prim(PrimitiveType.Sphere, root, bp + Vector3.up * (hh + r * 0.8f), new Vector3(r * 2f, r * 1.85f, r * 2f), c);
                    Prim(PrimitiveType.Sphere, root, bp + Vector3.up * (hh + r * 1.05f) - rights[i] * (side * r * 0.62f), new Vector3(r * 1.05f, r * 0.95f, r * 1.05f), pastel[(idx / 2 + 2) % pastel.Length]);
                    Prim(PrimitiveType.Sphere, root, bp + Vector3.up * (hh + r * 1.3f) - rights[i] * (side * r * 0.4f), Vector3.one * r * 0.5f, Color.Lerp(c, Color.white, 0.55f));
                }
                else if (kind == 1)
                {
                    // 大棒棒糖
                    Vector3 bp = At(i, side * (halfW + 6.6f + R(i, 8) * 2.2f));
                    float hh = 3.4f + R(i, 10) * 1.8f;
                    Quaternion face = Quaternion.LookRotation(tangents[i], Vector3.up);
                    Prim(PrimitiveType.Cylinder, root, bp + Vector3.up * (hh * 0.5f + 0.6f), new Vector3(0.24f, hh * 0.5f + 0.6f, 0.24f), new Color(1f, 0.96f, 0.92f));
                    Vector3 top = bp + Vector3.up * (hh + 0.95f);
                    Prim(PrimitiveType.Sphere, root, top, new Vector3(2.6f, 2.6f, 0.6f), pastel[idx % pastel.Length], face);
                    Prim(PrimitiveType.Sphere, root, top, new Vector3(1.4f, 1.4f, 0.72f), Color.white, face);
                    Prim(PrimitiveType.Sphere, root, top - tangents[i] * 0.02f, new Vector3(0.6f, 0.6f, 0.8f), pastel[(idx + 1) % pastel.Length], face);
                }
                else
                {
                    // 纸杯蛋糕小屋
                    Vector3 cp = At(i, side * (halfW + 10.0f + R(i, 12) * 3f));
                    Quaternion yaw = Quaternion.LookRotation(tangents[i], Vector3.up);
                    Vector3 toRoad = -rights[i] * side;
                    Prim(PrimitiveType.Cylinder, root, cp + Vector3.up * 1.9f, new Vector3(5.4f, 1.9f, 5.4f), new Color(0.96f, 0.74f, 0.55f), yaw);
                    Prim(PrimitiveType.Sphere, root, cp + Vector3.up * 4.3f, new Vector3(6.2f, 3.9f, 6.2f), pastel[idx % pastel.Length], yaw);
                    Prim(PrimitiveType.Sphere, root, cp + Vector3.up * 5.9f, new Vector3(3.4f, 2.8f, 3.4f), Color.Lerp(pastel[idx % pastel.Length], Color.white, 0.45f), yaw);
                    Prim(PrimitiveType.Sphere, root, cp + Vector3.up * 7.5f, Vector3.one * 1.15f, new Color(1f, 0.34f, 0.44f));
                    Prim(PrimitiveType.Cube, root, cp + Vector3.up * 1.45f + toRoad * 2.55f, new Vector3(1.3f, 2.2f, 0.32f), new Color(0.55f, 0.32f, 0.3f), Quaternion.LookRotation(toRoad, Vector3.up));
                }
                idx++;
            }
            // 蘑菇
            int mk = 0;
            for (int i = 8; i < Count; i += 16)
            {
                float side = (mk % 2 == 0) ? 1f : -1f;
                Vector3 bp = At(i, side * (halfW + 5.4f + R(i, 14) * 1.4f));
                float sc = 0.8f + R(i, 15) * 0.5f;
                Color cap = mk % 2 == 0 ? new Color(1f, 0.42f, 0.56f) : new Color(0.95f, 0.55f, 0.9f);
                Prim(PrimitiveType.Cylinder, root, bp + Vector3.up * sc, new Vector3(0.9f * sc, sc, 0.9f * sc), new Color(1f, 0.95f, 0.9f));
                Prim(PrimitiveType.Sphere, root, bp + Vector3.up * (2.1f * sc), new Vector3(3.0f * sc, 2.0f * sc, 3.0f * sc), cap);
                Prim(PrimitiveType.Sphere, root, bp + Vector3.up * (2.85f * sc) + rights[i] * (0.45f * sc), Vector3.one * 0.42f * sc, Color.white);
                Prim(PrimitiveType.Sphere, root, bp + Vector3.up * (2.45f * sc) - rights[i] * (0.9f * sc), Vector3.one * 0.34f * sc, Color.white);
                Prim(PrimitiveType.Sphere, root, bp + Vector3.up * (2.5f * sc) + tangents[i] * (0.95f * sc), Vector3.one * 0.38f * sc, Color.white);
                mk++;
            }
            BuildClouds(root, def, 26, halfW + 34f, halfW + 64f, 24f, 38f);
        }

        private void BuildLanternProps(GameData.TrackDef def, Transform parent)
        {
            var root = new GameObject("LanternFair").transform;
            root.SetParent(parent, false);
            const float halfW = GameData.RoadHalfWidth;
            Color wood = new Color(0.36f, 0.19f, 0.14f), gold = new Color(1f, 0.78f, 0.34f), red = new Color(0.96f, 0.25f, 0.22f);
            // 宫灯灯杆
            int k = 0;
            for (int i = 5; i < Count; i += 17)
            {
                float side = (k % 2 == 0) ? 1f : -1f;
                Vector3 bp = At(i, side * (halfW + 6.2f));
                Vector3 toRoad = -rights[i] * side;
                Quaternion armRot = Quaternion.LookRotation(toRoad, Vector3.up);
                Prim(PrimitiveType.Cylinder, root, bp + Vector3.up * 2.3f, new Vector3(0.26f, 2.3f, 0.26f), wood);
                Prim(PrimitiveType.Cube, root, bp + Vector3.up * 4.55f + toRoad * 1.2f, new Vector3(0.16f, 0.2f, 2.7f), wood, armRot);
                Vector3 lp = bp + Vector3.up * 3.55f + toRoad * 2.2f;
                Color lc = (k % 3 == 0) ? gold : red;
                Prim(PrimitiveType.Sphere, root, lp, new Vector3(1.15f, 1.35f, 1.15f), lc, null, true);
                Prim(PrimitiveType.Cylinder, root, lp + Vector3.up * 0.68f, new Vector3(0.44f, 0.09f, 0.44f), gold);
                Prim(PrimitiveType.Cylinder, root, lp - Vector3.up * 0.72f, new Vector3(0.44f, 0.09f, 0.44f), gold);
                Prim(PrimitiveType.Cylinder, root, lp - Vector3.up * 1.15f, new Vector3(0.12f, 0.34f, 0.12f), gold);
                k++;
            }
            // 花树
            int tk = 0;
            for (int i = 9; i < Count; i += 15)
            {
                float side = (tk % 2 == 0) ? 1f : -1f;
                Vector3 bp = At(i, side * (halfW + 7.2f + R(i, 30) * 3.2f));
                float hh = 2.4f + R(i, 31) * 1.0f;
                Prim(PrimitiveType.Cylinder, root, bp + Vector3.up * (hh * 0.5f), new Vector3(0.72f, hh * 0.5f, 0.72f), new Color(0.32f, 0.17f, 0.16f));
                float r = 1.9f + R(i, 32) * 0.5f;
                Color pinkA = new Color(1f, 0.6f, 0.76f), pinkB = new Color(1f, 0.78f, 0.88f);
                Prim(PrimitiveType.Sphere, root, bp + Vector3.up * (hh + r * 0.75f), new Vector3(r * 2.1f, r * 1.6f, r * 2.1f), pinkA);
                Prim(PrimitiveType.Sphere, root, bp + Vector3.up * (hh + r * 1.35f) + rights[i] * (side * r * 0.55f), new Vector3(r * 1.3f, r * 1.05f, r * 1.3f), pinkB);
                Prim(PrimitiveType.Sphere, root, bp + Vector3.up * (hh + r * 0.55f) - rights[i] * (side * r * 0.65f) + tangents[i] * (r * 0.4f), new Vector3(r * 1.2f, r * 0.95f, r * 1.2f), pinkB);
                tk++;
            }
            // 楼阁
            float[] pFr = { 0.2f, 0.44f, 0.68f, 0.92f };
            for (int pi = 0; pi < pFr.Length; pi++)
            {
                float side = (pi % 2 == 0) ? 1f : -1f;
                Vector3 basePos = PointAt(pFr[pi] * Length) + RightAt(pFr[pi] * Length) * (side * (halfW + 19f)) + Vector3.up * 0.2f;
                Quaternion yaw = Quaternion.LookRotation(TangentAt(pFr[pi] * Length), Vector3.up);
                for (int tier = 0; tier < 3; tier++)
                {
                    float sc = 1f - tier * 0.24f;
                    float y0 = tier == 0 ? 0f : (tier == 1 ? 4.0f : 7.2f);
                    Prim(PrimitiveType.Cube, root, basePos + Vector3.up * (y0 + 1.7f * sc), new Vector3(7.4f * sc, 3.4f * sc, 7.4f * sc), new Color(0.62f, 0.2f, 0.2f), yaw);
                    Prim(PrimitiveType.Cube, root, basePos + Vector3.up * (y0 + 3.6f * sc), new Vector3(9.6f * sc, 0.5f, 9.6f * sc), new Color(0.2f, 0.12f, 0.3f), yaw);
                    Prim(PrimitiveType.Cube, root, basePos + Vector3.up * (y0 + 3.92f * sc), new Vector3(7.8f * sc, 0.18f, 7.8f * sc), gold, yaw, true);
                }
                Prim(PrimitiveType.Cylinder, root, basePos + Vector3.up * 10.4f, new Vector3(0.3f, 1.7f, 0.3f), gold);
                Prim(PrimitiveType.Sphere, root, basePos + Vector3.up * 12.2f, Vector3.one * 0.8f, red, null, true);
            }
            // 横跨赛道的灯笼拱
            float[] aFr = { 0.3f, 0.52f, 0.72f };
            for (int ai = 0; ai < aFr.Length; ai++)
            {
                float s = aFr[ai] * Length;
                Vector3 c = PointAt(s), r = RightAt(s), t = TangentAt(s);
                Quaternion yaw = Quaternion.LookRotation(t, Vector3.up);
                Prim(PrimitiveType.Cube, root, c + Vector3.up * 8.0f, new Vector3(2f * (halfW + 4.6f), 0.4f, 0.4f), new Color(0.5f, 0.16f, 0.16f), yaw);
                Prim(PrimitiveType.Cube, root, c + Vector3.up * 8.3f, new Vector3(2f * (halfW + 4.7f), 0.12f, 0.46f), gold, yaw, true);
                foreach (float x in new[] { -0.86f, -0.43f, 0f, 0.43f, 0.86f })
                {
                    Color lc = (Mathf.RoundToInt(x * 100f) % 3 == 0) ? gold : red;
                    Vector3 lp = c + r * (x * halfW) + Vector3.up * 6.75f;
                    Prim(PrimitiveType.Sphere, root, lp, new Vector3(1.05f, 1.25f, 1.05f), lc, null, true);
                    Prim(PrimitiveType.Cylinder, root, lp - Vector3.up * 1.0f, new Vector3(0.1f, 0.3f, 0.1f), gold);
                }
            }
        }

        private void BuildAuroraProps(GameData.TrackDef def, Transform parent)
        {
            var root = new GameObject("AuroraIce").transform;
            root.SetParent(parent, false);
            const float halfW = GameData.RoadHalfWidth;
            // 雪松
            int k = 0;
            for (int i = 4; i < Count; i += 10)
            {
                float side = (k % 2 == 0) ? 1f : -1f;
                Vector3 bp = At(i, side * (halfW + 5.8f + R(i, 40) * 5f));
                float sc = 0.85f + R(i, 41) * 0.6f;
                bool both = k % 3 == 1;
                for (int b = 0; b < (both ? 2 : 1); b++)
                {
                    Vector3 p = b == 0 ? bp : At(i, -side * (halfW + 7.0f + R(i, 42) * 5f));
                    Prim(PrimitiveType.Cylinder, root, p + Vector3.up * 0.7f * sc, new Vector3(0.55f, 0.7f * sc, 0.55f), new Color(0.36f, 0.26f, 0.22f));
                    Cone(root, p + Vector3.up * 1.0f * sc, new Vector3(4.4f * sc, 3.4f * sc, 4.4f * sc), new Color(0.16f, 0.5f, 0.46f));
                    Cone(root, p + Vector3.up * 2.9f * sc, new Vector3(3.0f * sc, 2.3f * sc, 3.0f * sc), new Color(0.9f, 0.97f, 1f));
                }
                k++;
            }
            // 冰晶簇
            int ck = 0;
            for (int i = 12; i < Count; i += 27)
            {
                float side = (ck % 2 == 0) ? 1f : -1f;
                Vector3 bp = At(i, side * (halfW + 5.2f + R(i, 44) * 1.6f));
                for (int j = 0; j < 3; j++)
                {
                    float h = 2.0f + R(i, 45 + j) * 1.8f;
                    float tilt = (j - 1) * 14f;
                    Color cc = j == 1 ? new Color(0.75f, 0.97f, 1f) : (j == 0 ? new Color(0.42f, 0.9f, 1f) : new Color(0.62f, 0.6f, 1f));
                    Quaternion rot = Quaternion.Euler(tilt, R(i, 50) * 90f, tilt * 0.5f);
                    Cone(root, bp + rights[i] * ((j - 1) * 0.55f), new Vector3(0.95f, h, 0.95f), cc, rot, true, 0.86f);
                }
                ck++;
            }
            // 雪人
            int sk = 0;
            for (int i = 18; i < Count; i += 48)
            {
                float side = (sk % 2 == 0) ? 1f : -1f;
                Vector3 bp = At(i, side * (halfW + 5.4f + R(i, 55) * 1.2f));
                Quaternion yaw = Quaternion.LookRotation(-rights[i] * side, Vector3.up);
                Color snow = new Color(0.96f, 0.98f, 1f);
                Prim(PrimitiveType.Sphere, root, bp + Vector3.up * 0.8f, Vector3.one * 1.65f, snow);
                Prim(PrimitiveType.Sphere, root, bp + Vector3.up * 2.1f, Vector3.one * 1.2f, snow);
                Prim(PrimitiveType.Sphere, root, bp + Vector3.up * 3.15f, Vector3.one * 0.9f, snow);
                Vector3 face = -rights[i] * side;
                Prim(PrimitiveType.Sphere, root, bp + Vector3.up * 3.28f + face * 0.4f - tangents[i] * 0.18f, Vector3.one * 0.1f, new Color(0.1f, 0.08f, 0.16f), null, true);
                Prim(PrimitiveType.Sphere, root, bp + Vector3.up * 3.28f + face * 0.4f + tangents[i] * 0.18f, Vector3.one * 0.1f, new Color(0.1f, 0.08f, 0.16f), null, true);
                Cone(root, bp + Vector3.up * 3.1f + face * 0.4f, new Vector3(0.18f, 0.5f, 0.18f), new Color(1f, 0.55f, 0.16f), Quaternion.LookRotation(face, Vector3.up) * Quaternion.Euler(90f, 0f, 0f));
                Prim(PrimitiveType.Cylinder, root, bp + Vector3.up * 3.62f, new Vector3(0.86f, 0.07f, 0.86f), new Color(0.16f, 0.14f, 0.3f));
                Prim(PrimitiveType.Cylinder, root, bp + Vector3.up * 3.92f, new Vector3(0.56f, 0.26f, 0.56f), new Color(0.16f, 0.14f, 0.3f));
                sk++;
            }
            // 冰屋
            int ik = 0;
            for (int i = 30; i < Count; i += 62)
            {
                float side = (ik % 2 == 0) ? 1f : -1f;
                Vector3 bp = At(i, side * (halfW + 11.0f + R(i, 58) * 2f));
                Vector3 toRoad = -rights[i] * side;
                Prim(PrimitiveType.Sphere, root, bp + Vector3.up * 0.3f, new Vector3(5.4f, 2.9f, 5.4f), new Color(0.93f, 0.97f, 1f));
                Prim(PrimitiveType.Cube, root, bp + Vector3.up * 0.75f + toRoad * 2.35f, new Vector3(1.7f, 1.5f, 1.3f), new Color(0.2f, 0.3f, 0.48f), Quaternion.LookRotation(toRoad, Vector3.up));
                ik++;
            }
            BuildClouds(root, def, 28, halfW + 36f, halfW + 68f, 26f, 40f);
        }

        // ==================== 天空穹顶 ====================
        private void BuildSky(GameData.TrackDef def, Transform parent)
        {
            var tex = SkyTexture(def);
            var go = new GameObject("SkyDome");
            go.transform.SetParent(parent, false);
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var col = new List<Color>();
            var tr = new List<int>();
            const int lon = 20, lat = 12;
            const float radius = 380f;
            for (int y = 0; y <= lat; y++)
            {
                float fy = y / (float)lat;
                float elev = Mathf.Lerp(-0.35f, 1f, fy) * Mathf.PI * 0.5f;
                float cy = Mathf.Sin(elev) * radius, cr = Mathf.Cos(elev) * radius;
                for (int x = 0; x <= lon; x++)
                {
                    float a = x / (float)lon * Mathf.PI * 2f;
                    v.Add(new Vector3(Mathf.Cos(a) * cr, cy, Mathf.Sin(a) * cr));
                    uv.Add(new Vector2(x / (float)lon, fy));
                    col.Add(Color.white);
                }
            }
            for (int y = 0; y < lat; y++)
            {
                for (int x = 0; x < lon; x++)
                {
                    int a = y * (lon + 1) + x, b = a + 1, c = a + lon + 1, d = c + 1;
                    tr.Add(a); tr.Add(c); tr.Add(b); tr.Add(b); tr.Add(c); tr.Add(d);
                }
            }
            var mesh = new Mesh { name = "SkyDome" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(col); mesh.SetTriangles(tr, 0);
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = SpriteMaterial(tex, Color.white);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            skyDome = go.transform;
        }
    }
}

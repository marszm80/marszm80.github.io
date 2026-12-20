using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>程序化 Q 版赛道：闭环中心线、贴图路面、路肩、圆管护栏、加速带、星糖金币、主题布景与天空穹顶。</summary>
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

        // ==================== 材质库（Toon / 发光顶点色 / 无光照） ====================
        private static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();
        private static readonly Dictionary<Texture2D, int> TexIds = new Dictionary<Texture2D, int>();
        private static Material toonBase, unlitVBase, unlitTexBase, unlitColorBase, spriteBase, toonV, glowV;

        private static int TexId(Texture2D tex)
        {
            if (tex == null) return 0;
            if (!TexIds.TryGetValue(tex, out int id)) { id = TexIds.Count + 1; TexIds[tex] = id; }
            return id;
        }

        private static string ColorKey(Color c)
        {
            return ((int)(Mathf.Clamp01(c.r) * 255f)).ToString("X2") + ((int)(Mathf.Clamp01(c.g) * 255f)).ToString("X2")
                 + ((int)(Mathf.Clamp01(c.b) * 255f)).ToString("X2") + ((int)(Mathf.Clamp01(c.a) * 255f)).ToString("X2");
        }

        private static Material ResMat(string res, string shader, ref Material cache)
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

        private static void SetToonBase(Material m, Color tint, float spec, float rim, float ambient = 0.62f, float light = 0.95f)
        {
            if (m.HasProperty("_Color")) m.color = tint;
            if (m.HasProperty("_SpecStrength")) m.SetFloat("_SpecStrength", spec);
            if (m.HasProperty("_RimStrength")) m.SetFloat("_RimStrength", rim);
            if (m.HasProperty("_AmbientScale")) m.SetFloat("_AmbientScale", ambient);
            if (m.HasProperty("_LightScale")) m.SetFloat("_LightScale", light);
            if (m.HasProperty("_SpecPower")) m.SetFloat("_SpecPower", 30f);
            if (m.HasProperty("_RimPower")) m.SetFloat("_RimPower", 2.8f);
        }

        /// <summary>顶点色 toon 材质：KartFactory / WorldModels 合成的模型共用，一次 DrawCall。</summary>
        public static Material ToonVertexMat()
        {
            if (toonV != null) return toonV;
            toonV = new Material(ResMat("Toon", "MARSZM80/Toon", ref toonBase));
            if (toonV.HasProperty("_VertexColor")) toonV.SetFloat("_VertexColor", 1f);
            SetToonBase(toonV, Color.white, 0.5f, 0.26f);
            return toonV;
        }

        private static Material toonDriver;
        /// <summary>车手专用顶点色 toon 材质：压低高光强度（避免黑发 / 皮鞋上出现突兀的白色高光斑），保留柔和高光与边缘光。</summary>
        public static Material ToonDriverMat()
        {
            if (toonDriver != null) return toonDriver;
            toonDriver = new Material(ResMat("Toon", "MARSZM80/Toon", ref toonBase));
            if (toonDriver.HasProperty("_VertexColor")) toonDriver.SetFloat("_VertexColor", 1f);
            SetToonBase(toonDriver, Color.white, 0.14f, 0.30f, 0.66f, 0.95f);
            return toonDriver;
        }

        /// <summary>顶点色无光照材质：发光部件（灯球、霓虹招牌、星星、冰晶）。</summary>
        public static Material GlowVertexMat()
        {
            if (glowV != null) return glowV;
            glowV = new Material(ResMat("UnlitV", "MARSZM80/UnlitVertex", ref unlitVBase));
            if (glowV.HasProperty("_VertexColor")) glowV.SetFloat("_VertexColor", 1f);
            if (glowV.HasProperty("_Color")) glowV.color = Color.white;
            return glowV;
        }

        public static Material ToonMaterial(Color c, float spec = 0.45f, float rim = 0.25f)
        {
            string key = "tm:" + ColorKey(c) + ":" + spec.ToString("F2") + ":" + rim.ToString("F2");
            if (MatCache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(ResMat("Toon", "MARSZM80/Toon", ref toonBase));
            if (m.HasProperty("_VertexColor")) m.SetFloat("_VertexColor", 0f);
            SetToonBase(m, c, spec, rim);
            MatCache[key] = m;
            return m;
        }

        public static Material ToonTexture(Texture2D tex, Color tint, string key, float spec = 0.1f, float rim = 0.15f)
        {
            string k = "tt:" + key + ":" + ColorKey(tint) + ":" + spec.ToString("F2") + ":" + rim.ToString("F2");
            if (MatCache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(ResMat("Toon", "MARSZM80/Toon", ref toonBase));
            m.mainTexture = tex;
            if (m.HasProperty("_VertexColor")) m.SetFloat("_VertexColor", 0f);
            SetToonBase(m, tint, spec, rim, 0.7f, 0.9f);
            MatCache[k] = m;
            return m;
        }

        /// <summary>无光照纯色（尾焰、加速带箭头、格纹等）。</summary>
        public static Material GlowMaterial(Color c)
        {
            string key = "glow:" + ColorKey(c);
            if (MatCache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(ResMat("UnlitColor", "Unlit/Color", ref unlitColorBase));
            if (m.HasProperty("_Color")) m.color = c;
            MatCache[key] = m;
            return m;
        }

        public static Material FlatMaterial()
        {
            const string key = "__flat";
            if (MatCache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(ResMat("Sprite", "Sprites/Default", ref spriteBase));
            MatCache[key] = m;
            return m;
        }

        public static Material UnlitTexture(Texture2D tex, Color tint)
        {
            string k = "ut:" + TexId(tex) + ":" + ColorKey(tint);
            if (MatCache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(ResMat("UnlitTex", "Unlit/Texture", ref unlitTexBase));
            m.mainTexture = tex;
            if (m.HasProperty("_Color")) m.color = tint;
            MatCache[k] = m;
            return m;
        }

        public static Material SpriteMaterial(Texture2D tex, Color tint)
        {
            string k = "sp:" + TexId(tex) + ":" + ColorKey(tint);
            if (MatCache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(ResMat("Sprite", "Sprites/Default", ref spriteBase));
            m.mainTexture = tex;
            if (m.HasProperty("_Color")) m.color = tint;
            MatCache[k] = m;
            return m;
        }

        // ==================== 网格辅助 ====================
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

        public static Texture2D RoadTexture(Color road, Color edge, Color dash)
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

        public static Texture2D GroundTexture(GameData.TrackDef def)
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

        public static Texture2D FacadeTexture(Color wall, Color winA, Color winB, Color trim)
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
            // 穹顶经度 v：0=脚下 -30°，0.25=地平线，1=天顶
            const int W = 64, HH = 256;
            const float VH = 0.25f;
            var t = NewTex(W, HH, false);
            t.wrapModeU = TextureWrapMode.Repeat;
            t.wrapModeV = TextureWrapMode.Clamp;
            var px = new Color[W * HH];
            bool aurora = def.id == "aurora";
            bool lantern = def.id == "lantern";
            Color horizon = Color.Lerp(def.skyGround, def.skyTint, 0.72f);
            Color top = Color.Lerp(def.sky, def.skyTint, aurora ? 0.12f : 0.3f);
            Color glow = Color.Lerp(def.accent, def.accent3, 0.5f);
            bool stars = def.atmosphere > 1.1f;
            for (int y = 0; y < HH; y++)
            {
                float v = y / (float)(HH - 1);
                Color c;
                float up = Mathf.Clamp01((v - VH) / (1f - VH));
                if (v < VH)
                    c = Color.Lerp(Color.Lerp(def.skyGround, horizon, 0.4f), horizon, Mathf.SmoothStep(0f, 1f, v / VH));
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
                    if (lantern)
                    {
                        // 一轮暖色圆月 + 月晕
                        float u = x / (float)W;
                        float mu = Mathf.Repeat(u - 0.72f + 0.5f, 1f) - 0.5f;
                        float mv = up - 0.3f;
                        float md = Mathf.Sqrt(mu * mu * 3.2f + mv * mv);
                        if (md < 0.115f) cc = Color.Lerp(cc, new Color(1f, 0.94f, 0.72f), Mathf.SmoothStep(0.115f, 0.095f, md));
                        cc = Color.Lerp(cc, new Color(1f, 0.86f, 0.55f), Mathf.Exp(-Mathf.Pow(md * 7.5f, 2f)) * 0.28f);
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
            BuildPads(def, parent);
            BuildCoins(def, parent);
            WorldModels.BuildGantry(this, parent);
            WorldModels.BuildRacingDressing(this, parent);
            BuildProps(def, parent);
            WorldModels.BuildCuteBackdrop(this, parent);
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

        public Vector3 Pos(float s, float xNorm, float h) => PosAt(s, xNorm, h);
        public Vector3 At(int i, float lateral) => points[i] + rights[i] * lateral;
        public float R(int i, int salt) => H(i * 13 + salt * 7 + 3, i * 5 + salt * 11 + 1);
        private Vector3 Off(int i, float lateral, float up) => points[i] + rights[i] * lateral + Vector3.up * up;

        // ==================== 路面 / 地面 / 路肩 / 起跑格 ====================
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

        private void BuildTrackMeshes(GameData.TrackDef def, Transform parent)
        {
            var road = new MeshBuf();
            var ground = new MeshBuf();
            var curbA = new MeshBuf();
            var curbB = new MeshBuf();
            var white = new MeshBuf();
            var dark = new MeshBuf();
            const float halfW = GameData.RoadHalfWidth;
            const float curbW = 3.3f;
            const float roadTile = 9.2f, groundTile = 24f;
            const float groundOuter = halfW + 96f;
            for (int i = 0; i < Count; i++)
            {
                int j = (i + 1) % Count;
                float s0 = i * spacing, s1 = (i + 1) * spacing;
                float v0 = s0 / roadTile, v1 = s1 / roadTile;
                QuadUpUV(road, Off(i, -halfW, 0f), Off(j, -halfW, 0f), Off(j, halfW, 0f), Off(i, halfW, 0f),
                    new Vector2(0f, v0), new Vector2(0f, v1), new Vector2(1f, v1), new Vector2(1f, v0));
                float g0 = s0 / groundTile, g1 = s1 / groundTile;
                float uLin = (halfW + curbW) / groundTile, uLout = groundOuter / groundTile;
                QuadUpUV(ground, Off(i, -groundOuter, -0.08f), Off(j, -groundOuter, -0.08f), Off(j, -halfW - curbW, -0.08f), Off(i, -halfW - curbW, -0.08f),
                    new Vector2(-uLout, g0), new Vector2(-uLout, g1), new Vector2(-uLin, g1), new Vector2(-uLin, g0));
                QuadUpUV(ground, Off(i, halfW + curbW, -0.08f), Off(j, halfW + curbW, -0.08f), Off(j, groundOuter, -0.08f), Off(i, groundOuter, -0.08f),
                    new Vector2(uLin, g0), new Vector2(uLin, g1), new Vector2(uLout, g1), new Vector2(uLout, g0));
                var curb = ((i / 3) % 2 == 0) ? curbA : curbB;
                QuadUp(curb, Off(i, -halfW - curbW, 0.02f), Off(j, -halfW - curbW, 0.02f), Off(j, -halfW, 0.02f), Off(i, -halfW, 0.02f), Color.white);
                QuadUp(curb, Off(i, halfW, 0.02f), Off(j, halfW, 0.02f), Off(j, halfW + curbW, 0.02f), Off(i, halfW + curbW, 0.02f), Color.white);
                if (i < 3)
                {
                    const int cols = 12;
                    for (int c = 0; c < cols; c++)
                    {
                        float x0 = Mathf.Lerp(-halfW, halfW, c / (float)cols), x1 = Mathf.Lerp(-halfW, halfW, (c + 1) / (float)cols);
                        var buf = ((c + i) % 2 == 0) ? white : dark;
                        QuadUp(buf, Off(i, x0, 0.035f), Off(j, x0, 0.035f), Off(j, x1, 0.035f), Off(i, x1, 0.035f), Color.white);
                    }
                }
            }
            var roadTex = RoadTexture(def.road, Color.Lerp(def.curbB, Color.white, 0.35f), Color.Lerp(def.curbB, Color.white, 0.2f));
            road.ToMesh("Road", parent, ToonTexture(roadTex, Color.white, "road_" + def.id, 0.02f, 0.0f));
            ground.ToMesh("Ground", parent, ToonTexture(GroundTexture(def), Color.white, "ground_" + def.id, 0.0f, 0.0f));
            curbA.ToMesh("CurbA", parent, ToonMaterial(def.curbA, 0.3f, 0.12f));
            curbB.ToMesh("CurbB", parent, ToonMaterial(def.curbB, 0.3f, 0.12f));
            white.ToMesh("StartWhite", parent, GlowMaterial(new Color(0.97f, 0.96f, 1f)));
            dark.ToMesh("StartDark", parent, GlowMaterial(new Color(0.10f, 0.08f, 0.2f)));
        }

        // ==================== 圆管护栏 + 圆球立柱 ====================
        private void BuildRails(GameData.TrackDef def, Transform parent)
        {
            const float halfW = GameData.RoadHalfWidth;
            float lat = halfW + 3.55f;
            var mb = new MeshBuilder();
            Color railCol = Color.Lerp(def.railColor, Color.white, 0.22f);
            Color capCol = Color.Lerp(def.railColor, Color.white, 0.68f);
            var post = MeshKit.Lathe("railpost", new[] { new Vector2(0.001f, 0f), new Vector2(0.24f, 0f), new Vector2(0.26f, 0.14f), new Vector2(0.16f, 0.3f), new Vector2(0.14f, 1.14f) }, 12, 2);
            var ball = MeshKit.Egg();
            for (int side = -1; side <= 1; side += 2)
            {
                var pts = new Vector3[Count + 1];
                var pts2 = new Vector3[Count + 1];
                for (int i = 0; i <= Count; i++)
                {
                    pts[i] = Off(i % Count, side * lat, 1.04f);
                    pts2[i] = Off(i % Count, side * lat, 0.55f);
                }
                mb.AddTube(pts, new[] { 0.17f }, 10, railCol, true);
                mb.AddTube(pts2, new[] { 0.085f }, 8, capCol, true);
                int n = 0;
                for (int i = 0; i < Count; i += 5)
                {
                    Vector3 bp = Off(i, side * lat, 0f);
                    var m = Matrix4x4.TRS(bp, Quaternion.identity, Vector3.one);
                    mb.AddRaw(post, m, n % 2 == 0 ? Color.Lerp(def.accent, Color.white, 0.1f) : Color.Lerp(def.accent2, Color.white, 0.1f));
                    mb.AddRaw(ball, Matrix4x4.TRS(bp + Vector3.up * 1.32f, Quaternion.identity, new Vector3(0.46f, 0.46f, 0.46f)), Color.Lerp(def.curbB, Color.white, 0.2f));
                    n++;
                }
            }
            var go = new GameObject("Rails");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.Build("Rails");
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ToonVertexMat();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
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
                    QuadUp(glowBuf, Pos(sA + 0.55f, 0f, 0.058f), Pos(sA + 0.15f, 0f, 0.058f), Pos(sA - 0.85f, -0.36f, 0.058f), Pos(sA - 0.45f, -0.36f, 0.058f), Color.white);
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

        // ==================== 星糖金币 ====================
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
            var coinMesh = WorldModels.BuildStarCoin();
            var coinMat = ToonVertexMat();
            float[] lanes = { -0.42f, 0.02f, 0.42f };
            int run = 0;
            for (int i = 6; i < Count - 5; i += 14)
            {
                float x = lanes[(run * 2 + run / 3) % lanes.Length];
                for (int k = 0; k < 2; k++)
                {
                    float s = i * spacing + 2.3f + k * 2.7f;
                    if (NearPadOrStart(s)) continue;
                    Vector3 bp = Pos(s, x, 1.2f);
                    var cgo = new GameObject("Coin");
                    cgo.transform.SetParent(root, false);
                    cgo.transform.position = bp;
                    cgo.transform.localScale = Vector3.one * 1.15f;
                    cgo.AddComponent<MeshFilter>().sharedMesh = coinMesh;
                    var cr = cgo.AddComponent<MeshRenderer>();
                    cr.sharedMaterial = coinMat;
                    cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    cr.receiveShadows = false;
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

        // ==================== 主题布景 ====================
        private void BuildProps(GameData.TrackDef def, Transform parent)
        {
            switch (def.id)
            {
                case "candy": WorldModels.BuildCandy(this, parent); break;
                case "lantern": WorldModels.BuildLantern(this, parent); break;
                case "aurora": WorldModels.BuildAurora(this, parent); break;
                default: WorldModels.BuildNeon(this, parent); break;
            }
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

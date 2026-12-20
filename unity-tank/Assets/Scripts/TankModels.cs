using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.SteelVanguard
{
    public class TankMeshPair
    {
        public Mesh hull, turret;
        public Vector3 muzzleLocal; // 炮口在坦克根节点局部坐标
        public float radiusScale = 1f;
    }

    public class BuiltLevel
    {
        public GameObject root;
        public TankData.Obstacle[] obstacles;
        public float[] heights;
        public MeshRenderer toonRenderer, unlitRenderer, glowRenderer;
    }

    /// <summary>
    /// 程序化 3D 模型工坊（复用 MeshKit）：等轴 3D 竞技场海岛、四类坦克（车体 + 炮塔 + 炮管）、掩体、装饰、补给与特效网格。
    /// 全部按顶点色合并为少量网格（Toon / Unlit / Glow 三种材质）。
    /// </summary>
    public static class TankModels
    {
        public static Material MatToon, MatUnlit, MatGlow;
        static readonly Dictionary<string, TankMeshPair> TankCache = new Dictionary<string, TankMeshPair>();
        static Mesh discMesh, ringMesh, softMesh, sphereMesh, starMesh, gemMesh, shardMesh;

        static readonly Color White = Color.white;
        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);
        static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, t);
        static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        static Color A(Color c, float a) { c.a = a; return c; }

        public static void EnsureMaterials()
        {
            if (MatToon != null) return;
            MatToon = Object.Instantiate(Resources.Load<Material>("Mats/Toon"));
            MatUnlit = Object.Instantiate(Resources.Load<Material>("Mats/UnlitV"));
            MatGlow = Object.Instantiate(Resources.Load<Material>("Mats/Glow"));
            MatToon.SetFloat("_VertexColor", 1f);
            MatToon.SetColor("_Color", Color.white);
            MatToon.SetFloat("_AmbientScale", 0.62f);
            MatToon.SetFloat("_LightScale", 0.72f);
            MatToon.SetFloat("_RampLow", 0.52f);
            MatToon.SetFloat("_RampSoft", 0.09f);
            MatToon.SetFloat("_Terminator", 0.1f);
            MatToon.SetFloat("_SpecStrength", 0.22f);
            MatToon.SetFloat("_SpecPower", 24f);
            MatToon.SetColor("_M80SpecColor", Color.white);
            MatToon.SetFloat("_RimStrength", 0.18f);
            MatToon.SetFloat("_RimPower", 2.6f);
            MatToon.SetColor("_RimColor", Mix(C(0.82f, 0.92f, 1f), Color.white, 0.4f));
            MatUnlit.SetFloat("_VertexColor", 1f);
            MatUnlit.SetColor("_Color", Color.white);
            MatGlow.SetColor("_Color", Color.white);
        }

        public static void ApplyLighting(TankData.LevelDef lv, Camera cam, Light sun)
        {
            EnsureMaterials();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = lv.ambient;
            RenderSettings.fog = false;
            Shader.SetGlobalColor("_M80Ambient", lv.ambient);
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = lv.backdrop;
            }
            if (sun != null)
            {
                sun.color = lv.lightColor;
                sun.intensity = lv.lightIntensity;
                sun.transform.rotation = Quaternion.Euler(lv.lightEuler);
            }
            MatToon.SetColor("_RimColor", Mix(lv.lightColor, Color.white, 0.5f));
            MatToon.SetColor("_M80SpecColor", Mix(lv.lightColor, Color.white, 0.6f));
        }

        // ==================== 网格与矩阵工具 ====================
        static Matrix4x4 M(float x, float y, float z, float rx, float ry, float rz, float sx, float sy, float sz)
        {
            return Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz), new Vector3(sx, sy, sz));
        }
        static void P(MeshBuilder mb, Mesh mesh, float x, float y, float z, float sx, float sy, float sz, Color c)
        {
            mb.AddRaw(mesh, M(x, y, z, 0, 0, 0, sx, sy, sz), c);
        }
        static void P(MeshBuilder mb, Mesh mesh, float x, float y, float z, float rx, float ry, float rz, float sx, float sy, float sz, Color c)
        {
            mb.AddRaw(mesh, M(x, y, z, rx, ry, rz, sx, sy, sz), c);
        }

        static Mesh Colored(string name, Mesh src)
        {
            var mb = new MeshBuilder();
            mb.AddRaw(src, Matrix4x4.identity, White);
            return mb.Build(name);
        }
        static Mesh discSrc, ringSrc, softSrc, sphereSrc, starSrc, gemSrc, shardSrc;

        // 独立网格统一带顶点色（白），供 Glow / Unlit 材质直接渲染
        public static Mesh Disc { get { if (discMesh == null) { if (discSrc == null) discSrc = MeshKit.Lathe("md_disc", new[] { new Vector2(0.0006f, 0f), new Vector2(1f, 0f) }, 28, 1); discMesh = Colored("md_disc_w", discSrc); } return discMesh; } }
        public static Mesh Ring { get { if (ringMesh == null) { if (ringSrc == null) ringSrc = MeshKit.Lathe("md_ring2", new[] { new Vector2(0.74f, 0f), new Vector2(0.9f, 0f), new Vector2(0.96f, 0.03f), new Vector2(1f, 0f) }, 36, 1); ringMesh = Colored("md_ring2_w", ringSrc); } return ringMesh; } }
        // 立柱：半径 1、高 1（y 从 0 到 1）
        static Mesh CylMesh { get { return MeshKit.Lathe("md_cyl3", new[] { new Vector2(0.0006f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0.94f), new Vector2(0.9f, 1f), new Vector2(0.0006f, 1f) }, 20, 1); } }
        public static Mesh SoftMesh { get { if (softMesh == null) { if (softSrc == null) softSrc = MeshKit.SoftBox(18); softMesh = Colored("md_soft_w", softSrc); } return softMesh; } }
        public static Mesh SphereMesh { get { if (sphereMesh == null) { if (sphereSrc == null) sphereSrc = MeshKit.Sphere(16, 10); sphereMesh = Colored("md_sphere_w", sphereSrc); } return sphereMesh; } }
        public static Mesh StarMesh { get { if (starMesh == null) { if (starSrc == null) starSrc = MeshKit.Extrude("md_star", MeshKit.StarPts(5, 0.95f, 0.44f, 3), 0.22f); starMesh = Colored("md_star_w", starSrc); } return starMesh; } }
        public static Mesh GemMesh { get { if (gemMesh == null) { if (gemSrc == null) gemSrc = MeshKit.Gem(6, 1.0f, 0.35f); gemMesh = Colored("md_gem_w", gemSrc); } return gemMesh; } }
        public static Mesh ShardMesh { get { if (shardMesh == null) { if (shardSrc == null) shardSrc = MeshKit.SoftBox(8); shardMesh = Colored("md_shard_w", shardSrc); } return shardMesh; } }

        static MeshRenderer AddRenderer(GameObject go, Mesh mesh, Material mat)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        public static float ObstacleHeight(int kind)
        {
            switch (kind)
            {
                case 0: return 1.55f;
                case 1: return 1.85f;
                case 2: return 1.70f;
                case 3: return 2.70f;
                case 4: return 2.45f;
                case 5: return 2.40f;
                case 6: return 1.35f;
                case 7: return 1.15f;
                default: return 1.5f;
            }
        }

        // ==================== 竞技场 ====================
        public static BuiltLevel BuildLevel(TankData.LevelDef lv, Transform parent, int lvIndex)
        {
            EnsureMaterials();
            var root = new GameObject("Arena_" + lv.valKey);
            root.transform.SetParent(parent, false);
            var toon = new MeshBuilder();
            var unlit = new MeshBuilder();
            var glow = new MeshBuilder();

            Color rim = lv.rim, side = lv.side;

            // 海岛平台：底座 / 边沿 / 地面
            P(toon, SoftMesh, 0, -1.25f, 0, 53.2f, 2.1f, 38.4f, side);
            P(toon, SoftMesh, 0, -1.78f, 0, 51.4f, 0.5f, 36.6f, Shade(side, 0.8f));
            P(toon, SoftMesh, 0, -0.22f, 0, 51.8f, 0.42f, 37.0f, rim);
            P(toon, SoftMesh, 0, -0.09f, 0, 47.6f, 0.22f, 32.6f, lv.floorA);

            // 地面色块：大块柔边色斑
            AddFloorPatch(toon, -11f, -5.5f, 13f, 8.5f, 0.02f, lv.floorB, 1, 12f);
            AddFloorPatch(toon, 11f, 5.5f, 13f, 8.5f, 0.02f, lv.floorB, 2, -14f);
            AddFloorPatch(toon, -10f, 7f, 9f, 5.5f, 0.028f, Mix(lv.floorA, lv.floorB, 0.5f), 3, 22f);
            AddFloorPatch(toon, 12f, -7f, 9.5f, 5.5f, 0.028f, Mix(lv.floorA, lv.floorB, 0.5f), 4, -20f);
            // 中央广场
            if (lvIndex == 2)
            {
                // 月面：环形山 + 中央停机坪
                AddFloorPatch(toon, 0f, 0f, 10.5f, 7.6f, 0.03f, Shade(lv.floorB, 1.12f), 5, 0f);
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 0.9f + 0.3f, r = 4.2f + (i % 3) * 1.6f;
                    float cx = Mathf.Cos(a) * r, cz = Mathf.Sin(a) * r * 0.68f;
                    P(toon, Disc, cx, 0.035f, cz, 0, i * 23f, 0, 1.5f + (i % 3) * 0.5f, 1f, 1.2f + (i % 2) * 0.4f, lv.floorPatch);
                    P(toon, Disc, cx, 0.03f, cz, 0, 0, 0, 1.95f + (i % 3) * 0.55f, 1f, 1.55f + (i % 2) * 0.45f, Mix(lv.floorPatch, lv.rim, 0.55f));
                    P(toon, Disc, cx, 0.04f, cz, 0, 0, 0, 1.5f + (i % 3) * 0.5f, 1f, 1.2f + (i % 2) * 0.4f, lv.floorPatch);
                }
                // 中央停机坪圆盘 + 发光边
                P(toon, Disc, 0, 0.032f, 0, 0, 0, 0, 5.1f, 1f, 5.1f, Mix(lv.floorB, lv.propA, 0.35f));
                glow.AddRaw(Ring, M(0, 0.045f, 0, 0, 0, 0, 4.2f, 1f, 4.2f), A(lv.propB, 0.55f));
                glow.AddRaw(Ring, M(0, 0.045f, 0, 0, 0, 0, 2.2f, 1f, 2.2f), A(lv.propB, 0.35f));
            }
            else if (lvIndex == 1)
            {
                // 黄沙：石砖广场 + 沙丘波纹
                P(toon, Disc, 0, 0.032f, 0, 0, 0, 0, 6.6f, 1f, 5.3f, lv.floorPatch);
                P(toon, Disc, 0, 0.036f, 0, 0, 0, 0, 5.9f, 1f, 4.75f, Mix(lv.floorPatch, lv.floorA, 0.35f));
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 1.05f + 0.2f; float cx = Mathf.Cos(a) * 15.6f, cz = Mathf.Sin(a) * 10.2f;
                    P(toon, MeshKit.Blob(12), cx, 0.03f, cz, 0, i * 31f, 0, 4.2f + (i % 2) * 1.4f, 0.14f, 2.2f + (i % 3) * 0.5f, Mix(lv.floorA, lv.floorPatch, 0.55f));
                }
                // 中央方尖碑底座纹
                glow.AddRaw(Ring, M(0, 0.04f, 0, 0, 0, 0, 4.4f, 1f, 3.5f), A(C(1f, 0.86f, 0.55f), 0.35f));
            }
            else
            {
                P(toon, Disc, 0, 0.032f, 0, 0, 0, 0, 6.2f, 1f, 5.0f, lv.floorPatch);
                P(toon, Disc, 0, 0.036f, 0, 0, 0, 0, 5.5f, 1f, 4.4f, Mix(lv.floorPatch, lv.floorB, 0.4f));
                glow.AddRaw(Ring, M(0, 0.042f, 0, 0, 0, 0, 4.6f, 1f, 3.7f), A(C(1f, 0.88f, 0.5f), 0.3f));
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 0.8f + 0.4f; float cx = Mathf.Cos(a) * 16.2f, cz = Mathf.Sin(a) * 11.2f;
                    P(toon, MeshKit.Blob(12), cx, 0.03f, cz, 0, i * 27f, 0, 4.4f + (i % 2) * 1.2f, 0.16f, 2.4f + (i % 3) * 0.5f, Mix(lv.floorA, lv.floorB, 0.5f));
                }
            }

            // 四周护栏（可行驶边界之外）
            Color curb = Mix(rim, lv.lightColor, 0.22f);
            Color curbTop = Mix(curb, White, 0.25f);
            float bx = TankData.HalfX + 0.9f, bz = TankData.HalfZ + 0.9f;
            for (int s = -1; s <= 1; s += 2)
            {
                P(toon, SoftMesh, s * bx, 0.3f, 0, 1.1f, 0.62f, (bz + 0.5f) * 2f, curb);
                P(toon, SoftMesh, s * bx, 0.63f, 0, 1.25f, 0.14f, (bz + 0.5f) * 2f + 0.15f, curbTop);
                P(toon, SoftMesh, 0, 0.3f, s * bz, (bx + 0.5f) * 2f, 0.62f, 1.1f, curb);
                P(toon, SoftMesh, 0, 0.63f, s * bz, (bx + 0.5f) * 2f + 0.15f, 0.14f, 1.25f, curbTop);
                // 四角装饰柱
                P(toon, CapsuleMesh(0.72f, 0.8f), s * (bx + 0.25f), 0.85f, s * (bz + 0.25f), 0, 0, 0, 1f, 1f, 1f, lv.propA);
                P(toon, SphereMesh, s * (bx + 0.25f), 1.75f, s * (bz + 0.25f), 0, 0, 0, 1.1f, 1.1f, 1.1f, Mix(lv.propA, White, 0.3f));
                glow.AddRaw(Ring, M(s * (bx + 0.25f), 0.06f, s * (bz + 0.25f), 0, 0, 0, 1.8f, 1f, 1.8f), A(lv.propA, 0.35f));
            }

            // 掩体
            var obs = lv.obstacles;
            var heights = new float[obs.Length];
            for (int i = 0; i < obs.Length; i++)
            {
                heights[i] = ObstacleHeight(obs[i].kind);
                AddObstacle(toon, glow, unlit, lv, lvIndex, obs[i], i);
            }

            // 场外装饰
            AddDecor(toon, glow, unlit, lv, lvIndex);

            var built = new BuiltLevel { root = root, obstacles = obs, heights = heights };
            var goT = new GameObject("ToonMesh"); goT.transform.SetParent(root.transform, false);
            built.toonRenderer = AddRenderer(goT, toon.Build("arena_toon"), MatToon);
            var goU = new GameObject("UnlitMesh"); goU.transform.SetParent(root.transform, false);
            built.unlitRenderer = AddRenderer(goU, unlit.Build("arena_unlit"), MatUnlit);
            var goG = new GameObject("GlowMesh"); goG.transform.SetParent(root.transform, false);
            built.glowRenderer = AddRenderer(goG, glow.Build("arena_glow"), MatGlow);
            return built;
        }

        static readonly Dictionary<string, Mesh> capCache = new Dictionary<string, Mesh>();
        static Mesh CapsuleMesh(float radius, float straight)
        {
            string k = radius.ToString("F2") + "_" + straight.ToString("F2");
            if (!capCache.TryGetValue(k, out var m)) { m = MeshKit.Capsule(radius, straight); capCache[k] = m; }
            return m;
        }

        static void AddFloorPatch(MeshBuilder mb, float x, float z, float sx, float sz, float y, Color c, int seed, float rotY)
        {
            mb.AddRaw(MeshKit.Blob(14), M(x, y, z, 0, rotY, 0, sx, 0.07f, sz), c);
        }

        // ==================== 掩体建模 ====================
        static void AddObstacle(MeshBuilder mb, MeshBuilder mg, MeshBuilder mu, TankData.LevelDef lv, int lvIndex, TankData.Obstacle o, int idx)
        {
            float x = o.x, z = o.z;
            switch (o.kind)
            {
                case 0: // 木箱 / 金属补给箱
                    {
                        float hx = o.hx, hz = o.hz, h = 1.5f;
                        P(mb, SoftMesh, x, h * 0.5f + 0.02f, z, hx * 2f, h, hz * 2f, lv.propA);
                        P(mb, SoftMesh, x, h + 0.06f, z, hx * 1.9f, 0.18f, hz * 1.9f, Mix(lv.propA, White, 0.24f));
                        P(mb, SoftMesh, x, h * 0.5f + 0.04f, z, 0.3f, h + 0.08f, hz * 2f + 0.06f, lv.propC);
                        P(mb, SoftMesh, x, h * 0.5f + 0.04f, z, hx * 2f + 0.06f, h + 0.08f, 0.3f, lv.propC);
                        P(mb, SoftMesh, x, h + 0.02f, z, hx * 1.15f, 0.14f, hz * 1.15f, Mix(lv.propA, lv.propC, 0.35f));
                        break;
                    }
                case 1: // 石墙 / 金属掩体
                    {
                        float hx = o.hx, hz = o.hz, h = 1.78f;
                        P(mb, SoftMesh, x, h * 0.5f + 0.02f, z, hx * 2f, h, hz * 2f, lv.propB);
                        P(mb, SoftMesh, x, h + 0.06f, z, hx * 2f + 0.16f, 0.24f, hz * 2f + 0.16f, Mix(lv.propB, White, 0.28f));
                        P(mb, SoftMesh, x, 0.94f, z, hx * 2f + 0.05f, 0.2f, hz * 2f + 0.05f, lv.propC);
                        P(mb, SoftMesh, x, 0.2f, z, hx * 2f + 0.12f, 0.34f, hz * 2f + 0.12f, Shade(lv.propB, 0.86f));
                        if (lvIndex == 2) mg.AddRaw(SoftMesh, M(x, 1.45f, z, 0, 0, 0, Mathf.Max(o.hx, o.hz) * 0.8f, 0.06f, 0.34f), A(lv.propB, 0.85f));
                        break;
                    }
                case 2: // 岩石
                    {
                        float r = o.r;
                        Color rockCol = lvIndex == 1 ? Mix(lv.propA, lv.propB, 0.45f) : (lvIndex == 2 ? Mix(lv.propA, lv.propC, 0.35f) : Mix(lv.propA, lv.propB, 0.25f));
                        Color rockTop = Mix(rockCol, White, 0.2f);
                        mb.AddRaw(MeshKit.Blob(14), M(x, 0.62f, z, 0, idx * 37f, 0, r * 2.2f, 1.35f, r * 2.0f), rockCol);
                        mb.AddRaw(MeshKit.Blob(12), M(x + r * 0.25f, 1.1f, z - r * 0.18f, 0, idx * 53f, 0, r * 1.45f, 1.0f, r * 1.3f), rockTop);
                        mb.AddRaw(MeshKit.Blob(10), M(x - r * 0.55f, 0.45f, z + r * 0.4f, 0, idx * 71f, 0, r * 0.95f, 0.85f, r * 0.9f), Shade(rockCol, 0.9f));
                        break;
                    }
                case 3: // 石柱 / 遗迹柱 / 天线塔
                    {
                        float r = o.r, h = lvIndex == 2 ? 2.9f : 2.7f;
                        P(mb, SoftMesh, x, 0.18f, z, r * 2.6f, 0.34f, r * 2.6f, Mix(lv.propB, lv.propA, 0.4f));
                        P(mb, CylMesh, x, 0.02f, z, r * 1.15f, h, r * 1.15f, lv.propA);
                        P(mb, SoftMesh, x, h - 0.02f, z, r * 2.45f, 0.28f, r * 2.45f, Mix(lv.propA, White, 0.28f));
                        P(mb, SphereMesh, x, h + 0.3f, z, r * 1.15f, r * 1.15f, r * 1.15f, lv.propC);
                        if (lvIndex == 1)
                        {
                            // 残破柱顶
                            P(mb, SoftMesh, x + r * 0.5f, h + 0.28f, z, r * 1.0f, 0.5f, r * 1.0f, Shade(lv.propA, 0.92f));
                        }
                        if (lvIndex == 2)
                        {
                            mu.AddRaw(SphereMesh, M(x, h + 0.34f, z, 0, 0, 0, 0.42f, 0.42f, 0.42f), C(1f, 0.55f, 0.45f));
                            mg.AddRaw(Disc, M(x, 0.045f, z, 0, 0, 0, r * 3.2f, 1f, r * 3.2f), A(C(1f, 0.5f, 0.42f), 0.25f));
                        }
                        else
                        {
                            P(mb, SoftMesh, x, 0.98f, z, r * 1.3f, 0.16f, r * 1.3f, lv.propC);
                        }
                        break;
                    }
                case 4: // 树 / 仙人掌
                    {
                        float r = o.r;
                        if (lvIndex == 1)
                        {
                            // 仙人掌
                            Color gc = Mix(lv.propB, C(0.35f, 0.72f, 0.42f), 0.6f);
                            P(mb, CapsuleMesh(0.36f, r * 2.0f), x, 0.9f, z, 0, 0, 0, 1f, 1f, 1f, gc);
                            P(mb, CapsuleMesh(0.24f, r * 0.9f), x + 0.52f, 1.05f, z, 0, 0, 0, 1f, 1f, 1f, Mix(gc, White, 0.08f));
                            P(mb, CapsuleMesh(0.2f, r * 1.1f), x + 0.62f, 1.05f, z, 0, 0, 0, 1f, 1f, 1f, gc);
                            P(mb, CapsuleMesh(0.22f, r * 0.8f), x - 0.48f, 1.38f, z, 0, 0, 0, 1f, 1f, 1f, gc);
                            P(mb, SphereMesh, x, 1.98f + r * 0.2f, z, 0.46f, 0.46f, 0.46f, Mix(gc, White, 0.12f));
                            P(mb, SphereMesh, x + 0.06f, 2.26f + r * 0.2f, z, 0.24f, 0.2f, 0.24f, C(1f, 0.5f, 0.55f));
                        }
                        else
                        {
                            // 卡通树
                            Color trunk = C(0.52f, 0.36f, 0.22f);
                            Color leaf = lv.propB, leafTop = Mix(lv.propB, C(0.72f, 0.92f, 0.5f), 0.45f);
                            P(mb, CylMesh, x, 0f, z, 0.3f, 1.8f, 0.3f, trunk);
                            mb.AddRaw(MeshKit.Blob(14), M(x, 2.35f, z, 0, idx * 41f, 0, r * 2.25f, 1.8f, r * 2.25f), leaf);
                            mb.AddRaw(MeshKit.Blob(12), M(x + r * 0.35f, 2.95f, z - r * 0.25f, 0, idx * 67f, 0, r * 1.55f, 1.35f, r * 1.55f), leafTop);
                            mb.AddRaw(MeshKit.Blob(12), M(x - r * 0.5f, 2.7f, z + r * 0.15f, 0, idx * 29f, 0, r * 1.25f, 1.15f, r * 1.25f), leaf);
                            // 小果子
                            P(mb, SphereMesh, x - r * 0.5f, 2.4f, z + r * 0.95f, 0.2f, 0.2f, 0.2f, lv.propC);
                            P(mb, SphereMesh, x + r * 0.9f, 2.2f, z + r * 0.2f, 0.18f, 0.18f, 0.18f, lv.propC);
                        }
                        break;
                    }
                case 5: // 发光水晶簇
                    {
                        float r = o.r;
                        Color c0 = lv.propB, c1 = Mix(lv.propB, C(0.55f, 0.45f, 1f), 0.5f);
                        mb.AddRaw(MeshKit.Blob(12), M(x, 0.28f, z, 0, idx * 23f, 0, r * 2.1f, 0.6f, r * 2.1f), Mix(lv.propA, lv.rim, 0.4f));
                        P(mb, GemMesh, x, 1.55f, z, 6f, idx * 31f, 4f, r * 1.45f, 2.5f, r * 1.45f, c0);
                        P(mb, GemMesh, x + r * 0.55f, 1.08f, z - r * 0.25f, -12f, idx * 47f, 18f, r * 0.95f, 1.65f, r * 0.95f, c1);
                        P(mb, GemMesh, x - r * 0.5f, 0.95f, z + r * 0.3f, 14f, idx * 59f, -16f, r * 0.85f, 1.45f, r * 0.85f, Mix(c0, White, 0.22f));
                        mu.AddRaw(SphereMesh, M(x, 1.75f, z, 0, 0, 0, 0.34f, 0.34f, 0.34f), Mix(c0, White, 0.55f));
                        mg.AddRaw(Disc, M(x, 0.05f, z, 0, 0, 0, r * 3.3f, 1f, r * 3.3f), A(c0, 0.3f));
                        mg.AddRaw(Ring, M(x, 0.06f, z, 0, 0, 0, r * 2.6f, 1f, r * 2.6f), A(Mix(c0, White, 0.3f), 0.55f));
                        break;
                    }
                case 6: // 油桶
                    {
                        float r = o.r;
                        Color bc = lvIndex == 2 ? Mix(lv.propA, lv.propB, 0.45f) : lv.propC;
                        P(mb, CylMesh, x, 0.02f, z, r, 1.28f, r, bc);
                        P(mb, MeshKit.Torus(r * 1.02f, 0.075f, 18, 8), x, 0.38f, z, 0, 0, 0, 1f, 1f, 1f, Shade(bc, 0.72f));
                        P(mb, MeshKit.Torus(r * 1.02f, 0.075f, 18, 8), x, 0.96f, z, 0, 0, 0, 1f, 1f, 1f, Shade(bc, 0.72f));
                        P(mb, Disc, x, 1.31f, z, 0, 0, 0, r * 0.86f, 1f, r * 0.86f, Mix(bc, White, 0.3f));
                        P(mb, SphereMesh, x + r * 0.4f, 1.33f, z, 0.22f, 0.16f, 0.22f, Shade(bc, 0.7f));
                        break;
                    }
                case 7: // 树篱
                    {
                        float hx = o.hx, hz = o.hz;
                        Color hc = Mix(lv.propB, C(0.22f, 0.62f, 0.34f), 0.55f);
                        P(mb, SoftMesh, x, 0.56f, z, hx * 2f, 1.0f, hz * 2f, hc);
                        P(mb, SoftMesh, x, 1.02f, z, hx * 2f - 0.3f, 0.32f, hz * 2f - 0.3f, Mix(hc, White, 0.2f));
                        int n = 5;
                        for (int i = 0; i < n; i++)
                        {
                            float fx = x - hx + 0.55f + i * ((hx * 2f - 1.1f) / (n - 1));
                            P(mb, SphereMesh, fx, 1.2f + (i % 2) * 0.03f, z + ((i % 2 == 0) ? 0.22f : -0.24f), 0.2f, 0.2f, 0.2f, lv.propC);
                        }
                        break;
                    }
            }
        }

        // ==================== 场外装饰 ====================
        static void AddDecor(MeshBuilder mb, MeshBuilder mg, MeshBuilder mu, TankData.LevelDef lv, int lvIndex)
        {
            // 两侧与上下边沿的装饰
            float dx = 24.9f, dz = 17.25f;
            if (lvIndex == 0)
            {
                TreeProp(mb, -21.5f, -17.4f, 1.25f, lv, 1);
                TreeProp(mb, -14.0f, 17.5f, 1.1f, lv, 2);
                TreeProp(mb, 16.5f, -17.3f, 1.35f, lv, 3);
                TreeProp(mb, 21.8f, 17.4f, 1.2f, lv, 4);
                TreeProp(mb, -24.9f, 4.0f, 1.15f, lv, 5);
                TreeProp(mb, 24.8f, -3.5f, 1.25f, lv, 6);
                TreeProp(mb, -24.7f, -9.0f, 0.95f, lv, 7);
                TreeProp(mb, 24.9f, 9.5f, 1.05f, lv, 8);
                BushProp(mb, -9f, -17.35f, 1.15f, lv);
                BushProp(mb, 8.5f, 17.35f, 1.05f, lv);
                BushProp(mb, -24.8f, 11.5f, 0.95f, lv);
                BushProp(mb, 24.8f, -11.2f, 1.0f, lv);
                SmallRock(mb, 2.5f, -17.3f, 0.8f, Mix(lv.propC, lv.propA, 0.5f), 3);
                SmallRock(mb, -3.0f, 17.3f, 0.7f, Mix(lv.propC, lv.propA, 0.5f), 4);
                FlagProp(mb, -25.3f, -16.6f, lv.propC, 1.9f);
                FlagProp(mb, 25.3f, 16.6f, C(0.35f, 0.92f, 1f), 1.9f);
                FlowerDots(mu, -12f, -16.9f, 6, C(1f, 0.7f, 0.82f));
                FlowerDots(mu, 12.5f, 16.9f, 6, C(1f, 0.9f, 0.5f));
            }
            else if (lvIndex == 1)
            {
                CactusProp(mb, -20.5f, -17.4f, 1.1f, lv, 1);
                CactusProp(mb, 18.5f, 17.4f, 1.2f, lv, 2);
                CactusProp(mb, -24.8f, -3.0f, 1.0f, lv, 3);
                CactusProp(mb, 24.8f, 4.5f, 1.1f, lv, 4);
                CactusProp(mb, 11.0f, -17.35f, 0.95f, lv, 5);
                SmallRock(mb, -8.0f, 17.3f, 1.0f, Mix(lv.propB, lv.propA, 0.4f), 6);
                SmallRock(mb, -16.0f, -17.2f, 0.85f, Mix(lv.propB, lv.propA, 0.4f), 7);
                SmallRock(mb, 24.8f, -11f, 1.0f, Mix(lv.propB, lv.propA, 0.4f), 8);
                BrokenColumn(mb, -24.7f, 10.5f, 0.7f, lv);
                BrokenColumn(mb, 24.7f, -9.5f, 0.7f, lv);
                FlagProp(mb, -25.2f, 16.7f, C(1f, 0.82f, 0.4f), 1.9f);
                FlagProp(mb, 25.2f, -16.7f, C(0.9f, 0.45f, 0.35f), 1.9f);
            }
            else
            {
                CrystalProp(mb, mu, mg, lv, -20.5f, -17.4f, 1.3f, 1);
                CrystalProp(mb, mu, mg, lv, 19.5f, 17.4f, 1.4f, 2);
                CrystalProp(mb, mu, mg, lv, -24.8f, -2.5f, 1.15f, 3);
                CrystalProp(mb, mu, mg, lv, 24.8f, 3.8f, 1.25f, 4);
                CrystalProp(mb, mu, mg, lv, 9.0f, -17.35f, 1.0f, 5);
                CrystalProp(mb, mu, mg, lv, -9.5f, 17.35f, 1.05f, 6);
                AntennaProp(mb, mu, lv, -14.0f, 17.3f);
                AntennaProp(mb, mu, lv, 14.5f, -17.3f);
                SmallRock(mb, -24.8f, -11f, 0.9f, lv.propA, 9);
                SmallRock(mb, 24.8f, 11f, 0.85f, lv.propA, 10);
                P(mb, SoftMesh, -3f, 0.5f, -17.35f, 1.2f, 1.0f, 1.0f, lv.propA);
                P(mb, SoftMesh, 3.5f, 0.5f, 17.35f, 1.2f, 1.0f, 1.0f, lv.propA);
            }
        }

        static void TreeProp(MeshBuilder mb, float x, float z, float s, TankData.LevelDef lv, int seed)
        {
            Color trunk = C(0.52f, 0.36f, 0.22f);
            Color leaf = lv.propB, top = Mix(lv.propB, C(0.75f, 0.94f, 0.52f), 0.45f);
            P(mb, CylMesh, x, 0f, z, 0.34f * s, 2.0f * s, 0.34f * s, trunk);
            mb.AddRaw(MeshKit.Blob(14), M(x, 2.6f * s, z, 0, seed * 31f, 0, 2.7f * s, 2.1f * s, 2.7f * s), leaf);
            mb.AddRaw(MeshKit.Blob(12), M(x + 0.5f * s, 3.35f * s, z - 0.35f * s, 0, seed * 53f, 0, 1.9f * s, 1.6f * s, 1.9f * s), top);
            P(mb, SphereMesh, x - 1.0f * s, 2.8f * s, z + 1.2f * s, 0.28f * s, 0.28f * s, 0.28f * s, lv.propC);
            P(mb, SphereMesh, x + 1.2f * s, 2.4f * s, z + 0.9f * s, 0.24f * s, 0.24f * s, 0.24f * s, lv.propC);
        }

        static void CactusProp(MeshBuilder mb, float x, float z, float s, TankData.LevelDef lv, int seed)
        {
            Color gc = Mix(lv.propB, C(0.34f, 0.72f, 0.42f), 0.65f);
            P(mb, CapsuleMesh(0.4f, 1.6f), x, 1.0f * s, z, 0, 0, 0, s, s, s, gc);
            P(mb, CapsuleMesh(0.26f, 0.75f), x + 0.6f * s, 1.15f * s, z, 0, 0, 0, s, s, s, Mix(gc, White, 0.08f));
            P(mb, CapsuleMesh(0.22f, 0.95f), x + 0.72f * s, 1.2f * s, z, 0, 0, 0, s, s, s, gc);
            P(mb, CapsuleMesh(0.24f, 0.6f), x - 0.55f * s, 1.55f * s, z, 0, 0, 0, s, s, s, gc);
            P(mb, SphereMesh, x, 2.25f * s, z, 0.5f * s, 0.5f * s, 0.5f * s, Mix(gc, White, 0.12f));
            P(mb, SphereMesh, x + 0.05f, 2.62f * s, z, 0.26f * s, 0.22f * s, 0.26f * s, C(1f, 0.5f, 0.55f));
        }

        static void BushProp(MeshBuilder mb, float x, float z, float s, TankData.LevelDef lv)
        {
            Color c = Mix(lv.propB, C(0.24f, 0.6f, 0.36f), 0.5f);
            mb.AddRaw(MeshKit.Blob(12), M(x, 0.55f * s, z, 0, 0, 0, 2.0f * s, 1.15f * s, 1.7f * s), c);
            mb.AddRaw(MeshKit.Blob(12), M(x + 0.75f * s, 0.72f * s, z + 0.25f * s, 0, 0, 0, 1.35f * s, 0.95f * s, 1.25f * s), Mix(c, White, 0.12f));
            P(mb, SphereMesh, x - 0.4f * s, 1.02f * s, z + 0.45f * s, 0.22f * s, 0.22f * s, 0.22f * s, lv.propC);
            P(mb, SphereMesh, x + 0.55f * s, 0.98f * s, z - 0.4f * s, 0.2f * s, 0.2f * s, 0.2f * s, C(1f, 0.72f, 0.85f));
        }

        static void SmallRock(MeshBuilder mb, float x, float z, float s, Color c, int seed)
        {
            mb.AddRaw(MeshKit.Blob(10), M(x, 0.32f * s, z, 0, seed * 43f, 0, 1.5f * s, 0.9f * s, 1.25f * s), c);
            mb.AddRaw(MeshKit.Blob(10), M(x + 0.5f * s, 0.3f * s, z - 0.3f * s, 0, seed * 29f, 0, 0.9f * s, 0.6f * s, 0.8f * s), Mix(c, White, 0.15f));
        }

        static void FlagProp(MeshBuilder mb, float x, float z, Color flag, float h)
        {
            P(mb, CylMesh, x, 0f, z, 0.11f, h, 0.11f, C(0.86f, 0.86f, 0.88f));
            P(mb, SphereMesh, x, h + 0.08f, z, 0.22f, 0.22f, 0.22f, flag);
            P(mb, SoftMesh, x + 0.62f, h - 0.36f, z, 1.05f, 0.62f, 0.1f, flag);
            P(mb, SoftMesh, x + 0.42f, h - 0.36f, z, 0.45f, 0.72f, 0.1f, Mix(flag, White, 0.35f));
        }

        static void BrokenColumn(MeshBuilder mb, float x, float z, float r, TankData.LevelDef lv)
        {
            P(mb, SoftMesh, x, 0.16f, z, r * 2.8f, 0.32f, r * 2.8f, lv.propB);
            P(mb, CylMesh, x, 0f, z, r, 1.55f, r, lv.propA);
            P(mb, SoftMesh, x + 0.15f, 1.6f, z, r * 1.8f, 0.2f, r * 1.8f, Mix(lv.propA, White, 0.25f));
            P(mb, SoftMesh, x + r * 1.2f, 0.25f, z + r * 0.4f, r * 1.1f, 0.5f, r * 0.9f, lv.propA);
        }

        static void CrystalProp(MeshBuilder mb, MeshBuilder mu, MeshBuilder mg, TankData.LevelDef lv, float x, float z, float s, int seed)
        {
            Color c0 = lv.propB, c1 = Mix(lv.propB, C(0.58f, 0.46f, 1f), 0.5f);
            P(mb, GemMesh, x, 1.35f * s, z, 5f, seed * 31f, 3f, s * 1.4f, 2.6f * s, s * 1.4f, c0);
            P(mb, GemMesh, x + 0.7f * s, 0.85f * s, z - 0.25f * s, -12f, seed * 43f, 18f, s * 0.9f, 1.6f * s, s * 0.9f, c1);
            P(mb, GemMesh, x - 0.55f * s, 0.72f * s, z + 0.35f * s, 14f, seed * 59f, -16f, s * 0.8f, 1.4f * s, s * 0.8f, Mix(c0, White, 0.2f));
            mu.AddRaw(SphereMesh, M(x, 1.65f * s, z, 0, 0, 0, 0.34f * s, 0.34f * s, 0.34f * s), Mix(c0, White, 0.55f));
            mg.AddRaw(Disc, M(x, 0.05f, z, 0, 0, 0, 3.0f * s, 1f, 3.0f * s), A(c0, 0.3f));
        }

        static void AntennaProp(MeshBuilder mb, MeshBuilder mu, TankData.LevelDef lv, float x, float z)
        {
            P(mb, CylMesh, x, 0f, z, 0.18f, 3.2f, 0.18f, C(0.78f, 0.84f, 0.94f));
            P(mb, SoftMesh, x, 0.2f, z, 1.1f, 0.4f, 1.1f, lv.propA);
            P(mb, SphereMesh, x, 2.1f, z, 1.7f, 0.5f, 1.7f, C(0.86f, 0.9f, 0.98f));
            P(mb, SphereMesh, x, 2.32f, z, 0.38f, 0.38f, 0.38f, lv.propB);
            mu.AddRaw(SphereMesh, M(x, 3.32f, z, 0, 0, 0, 0.26f, 0.26f, 0.26f), C(1f, 0.5f, 0.42f));
        }

        static void FlowerDots(MeshBuilder mu, float x, float z, int n, Color c)
        {
            for (int i = 0; i < n; i++)
            {
                float fx = x + (i - n * 0.5f) * 0.95f + ((i % 2) * 0.3f);
                float fz = z + ((i % 3) - 1) * 0.45f;
                mu.AddRaw(SphereMesh, M(fx, 0.3f, fz, 0, 0, 0, 0.26f, 0.26f, 0.26f), c);
                mu.AddRaw(SphereMesh, M(fx + 0.22f, 0.26f, fz + 0.15f, 0, 0, 0, 0.2f, 0.2f, 0.2f), Mix(c, White, 0.45f));
            }
        }

        // ==================== 坦克建模 ====================
        /// <summary>livery：0 = 1P 原厂涂装，1 = 2P 青绿涂装，2 = 敌军暗色涂装。</summary>
        public static TankMeshPair GetTank(int classIdx, int livery)
        {
            EnsureMaterials();
            bool p2 = livery == 1;
            bool foe = livery == 2;
            string key = classIdx + "l" + livery;
            if (TankCache.TryGetValue(key, out var pair)) return pair;
            cls = TankData.Tanks[classIdx];
            var mb = new MeshBuilder();
            Color body = p2 ? TankData.P2Body : (foe ? Mix(cls.body, C(0.34f, 0.28f, 0.40f), 0.38f) : cls.body);
            Color dark = p2 ? TankData.P2BodyDark : (foe ? Mix(cls.bodyDark, C(0.17f, 0.14f, 0.22f), 0.42f) : cls.bodyDark);
            Color accent = p2 ? TankData.P2Accent : (foe ? Mix(cls.accent, C(1f, 0.44f, 0.38f), 0.55f) : cls.accent);
            Color track = p2 ? TankData.P2Track : (foe ? C(0.16f, 0.14f, 0.21f) : cls.track);
            Color metal = C(0.74f, 0.78f, 0.84f);
            Color headlight = C(1f, 0.95f, 0.72f);
            float heavy = classIdx == 2 ? 1.08f : 1f;
            float slim = classIdx == 0 ? 0.94f : 1f;

            // 履带与车体（朝 +Z）
            float tx = 1.08f * heavy, ty = 0.48f, tw = 0.58f, tl = 3.5f * slim;
            for (int s = -1; s <= 1; s += 2)
            {
                P(mb, SoftMesh, s * tx, ty, 0, tw, 0.62f, tl, track);
                P(mb, SoftMesh, s * tx, ty + 0.3f, 0.1f, tw * 0.9f, 0.16f, tl * 0.92f, Shade(track, 1.25f));
                // 轮毂
                for (int w = -1; w <= 1; w++)
                    P(mb, CapsuleMesh(0.29f, 0.34f), s * (tx + 0.31f), 0.46f, w * 1.02f * slim, 0, 0, 90f, 1f, 1f, 1f, w == 0 ? accent : Mix(metal, dark, 0.35f));
                // 挡泥板
                P(mb, SoftMesh, s * tx * 0.98f, 0.92f, 0, tw * 1.05f, 0.18f, tl * 1.02f, dark);
            }
            float bw = 2.05f * heavy, bl = 3.15f * slim;
            P(mb, MeshKit.Cushion(18), 0, 0.74f, 0, bw, 0.64f, bl, dark);
            P(mb, SoftMesh, 0, 1.02f, 0, bw * 0.88f, 0.42f, bl * 0.84f, body);
            P(mb, SoftMesh, 0, 1.12f, bl * 0.34f, bw * 0.68f, 0.18f, bl * 0.3f, accent);
            // 前保险杠 / 后保险杠
            P(mb, SoftMesh, 0, 0.86f, bl * 0.52f, bw * 0.86f, 0.2f, 0.26f, dark);
            P(mb, SoftMesh, 0, 0.86f, -bl * 0.52f, bw * 0.86f, 0.2f, 0.28f, dark);
            // 车灯
            for (int s = -1; s <= 1; s += 2)
                P(mb, SphereMesh, s * bw * 0.3f, 1.0f, bl * 0.5f + 0.05f, 0.22f, 0.2f, 0.18f, headlight);
            // 侧裙装甲条（按车种）
            Color skirt = classIdx == 2 ? dark : accent;
            for (int s = -1; s <= 1; s += 2)
            {
                P(mb, SoftMesh, s * (bw * 0.5f + 0.04f), 0.84f, 0, 0.14f, 0.24f, bl * 0.66f, skirt);
                if (classIdx == 0)
                    P(mb, SoftMesh, s * (bw * 0.34f), 1.2f, -bl * 0.38f, 0.14f, 0.34f, 0.8f, accent);
                if (classIdx == 2)
                    P(mb, SoftMesh, s * (bw * 0.5f + 0.1f), 0.66f, 0, 0.2f, 0.42f, bl * 0.52f, body);
            }
            // 尾部排气管 + 小天线旗帜
            for (int s = -1; s <= 1; s += 2)
            {
                P(mb, CapsuleMesh(0.15f, 0.34f), s * bw * 0.3f, 1.02f, -bl * 0.5f, 0, 0, 0, 1f, 1f, 1f, metal);
                if (classIdx == 3) P(mb, SphereMesh, s * bw * 0.3f, 1.02f, -bl * 0.5f - 0.16f, 0.16f, 0.16f, 0.16f, C(0.55f, 1f, 0.7f));
            }
            P(mb, CylMesh, -bw * 0.36f, 1.12f, -bl * 0.36f, 0.045f, 1.15f, 0.045f, metal);
            P(mb, SoftMesh, -bw * 0.36f + 0.26f, 2.12f, -bl * 0.36f, 0.46f, 0.28f, 0.06f, accent);

            Mesh hullMesh = mb.Build("tank_hull_" + key);

            // ---- 炮塔（局部原点在炮塔底部中心） ----
            var tb = new MeshBuilder();
            P(tb, MeshKit.Torus(0.66f * heavy, 0.14f, 22, 8), 0, 0.08f, 0, 0, 0, 0, 1f, 1f, 1f, dark);
            float tw2 = classIdx == 2 ? 1.28f : (classIdx == 0 ? 1.02f : 1.12f);
            float th2 = classIdx == 2 ? 0.86f : 0.74f;
            float td2 = classIdx == 2 ? 1.32f : (classIdx == 3 ? 1.24f : 1.12f);
            P(tb, MeshKit.SuperEllipsoid(0.72f, 0.8f, 20, 12), 0, 0.42f, -0.05f, tw2, th2, td2, body);
            P(tb, SoftMesh, 0, 0.52f, td2 * 0.3f, tw2 * 0.72f, 0.2f, td2 * 0.36f, accent);
            // 舱盖
            P(tb, CylMesh, -0.2f, 0.72f, -0.18f, 0.3f, 0.16f, 0.3f, dark);
            P(tb, SphereMesh, -0.2f, 0.9f, -0.18f, 0.22f, 0.14f, 0.22f, accent);
            P(tb, CylMesh, 0.36f, 0.7f, -0.26f, 0.2f, 0.12f, 0.2f, Mix(body, dark, 0.4f));
            // 炮管
            float br = classIdx == 2 ? 0.2f : (classIdx == 0 ? 0.13f : 0.16f);
            float bStart = td2 * 0.42f, bLen = classIdx == 3 ? 1.62f : (classIdx == 0 ? 1.48f : (classIdx == 2 ? 1.36f : 1.42f));
            P(tb, CapsuleMesh(br, bLen), 0, 0.48f, bStart + bLen * 0.5f + br, 90f, 0, 0, 1f, 1f, 1f, Mix(body, metal, 0.25f));
            P(tb, CapsuleMesh(br + 0.07f, 0.22f), 0, 0.48f, bStart + 0.35f, 90f, 0, 0, 1f, 1f, 1f, dark);
            float tipZ = bStart + bLen + br * 2f;
            P(tb, MeshKit.Torus(br + 0.14f, 0.09f, 16, 8), 0, 0.48f, tipZ - 0.1f, 0, 0, 0, 1f, 1f, 1f, dark);
            P(tb, SphereMesh, 0, 0.48f, tipZ + 0.02f, br * 1.5f, br * 1.5f, br * 0.8f, accent);
            if (classIdx == 2)
            {
                P(tb, SoftMesh, 0, 0.48f, tipZ - 0.35f, 0.72f, 0.42f, 0.3f, dark);
                P(tb, SoftMesh, 0, 0.86f, -td2 * 0.15f, tw2 * 0.86f, 0.14f, td2 * 0.62f, accent);
            }
            if (classIdx == 3)
            {
                P(tb, SoftMesh, 0, 0.78f, -0.3f, 0.2f, 0.28f, 0.8f, accent);
                P(tb, SphereMesh, 0, 1.02f, -0.3f, 0.22f, 0.22f, 0.22f, C(0.65f, 1f, 0.7f));
            }
            if (classIdx == 1)
            {
                P(tb, SoftMesh, 0, 0.66f, 0.42f, tw2 * 0.78f, 0.2f, 0.34f, dark);
                P(tb, MeshKit.Torus(0.5f * heavy, 0.12f, 20, 8), 0, 0.74f, -0.16f, 0, 0, 0, 1f, 1f, 1f, accent);
            }
            if (classIdx == 0)
            {
                P(tb, SoftMesh, 0, 0.62f, -0.14f, 0.24f, 0.3f, 0.7f, accent);
            }
            Mesh turretMesh = tb.Build("tank_turret_" + key);

            pair = new TankMeshPair
            {
                hull = hullMesh, turret = turretMesh,
                muzzleLocal = new Vector3(0f, 1.05f + 0.48f, 0.12f + tipZ + 0.08f)
            };
            TankCache[key] = pair;
            return pair;
        }
        static TankData.TankClassDef cls;

        // ==================== 补给模型 ====================
        public static GameObject BuildPickupObject(TankData.PowerType type)
        {
            EnsureMaterials();
            var root = new GameObject("Pickup_" + type);
            var icon = new GameObject("Icon");
            icon.transform.SetParent(root.transform, false);
            var mb = new MeshBuilder();
            Color c = TankData.Powers[(int)type].color;
            switch (type)
            {
                case TankData.PowerType.Heal:
                    P(mb, SoftMesh, 0, 1.35f, 0, 0.92f, 0.34f, 0.34f, c);
                    P(mb, SoftMesh, 0, 1.35f, 0, 0.34f, 0.92f, 0.36f, c);
                    P(mb, SoftMesh, 0, 1.35f, 0, 0.62f, 0.2f, 0.4f, Mix(c, White, 0.6f));
                    P(mb, SoftMesh, 0, 1.35f, 0, 0.2f, 0.62f, 0.42f, Mix(c, White, 0.6f));
                    break;
                case TankData.PowerType.Shield:
                    P(mb, MeshKit.Torus(0.42f, 0.12f, 20, 10), 0, 1.38f, 0, 90f, 0, 0, 1f, 1f, 1f, c);
                    P(mb, SphereMesh, 0, 1.38f, 0, 0.46f, 0.46f, 0.34f, Mix(c, White, 0.25f));
                    P(mb, SoftMesh, 0, 1.38f, 0, 0.22f, 0.5f, 0.46f, Mix(c, White, 0.6f));
                    break;
                case TankData.PowerType.Rapid:
                    P(mb, StarMesh, 0, 1.38f, 0, 0, 0, 0, 1.05f, 1.05f, 1.05f, c);
                    P(mb, StarMesh, 0, 1.38f, 0, 0, 0, 0, 0.62f, 0.62f, 1.3f, Mix(c, White, 0.55f));
                    break;
                default: // Speed：双箭头
                    P(mb, SoftMesh, 0.18f, 1.38f, 0, 0.58f, 0.2f, 0.3f, 0, 0, 38f, c);
                    P(mb, SoftMesh, 0.18f, 1.38f, 0, 0.58f, 0.2f, 0.3f, 0, 0, -38f, c);
                    P(mb, SoftMesh, -0.38f, 1.38f, 0, 0.5f, 0.18f, 0.26f, 0, 0, 38f, Mix(c, White, 0.45f));
                    P(mb, SoftMesh, -0.38f, 1.38f, 0, 0.5f, 0.18f, 0.26f, 0, 0, -38f, Mix(c, White, 0.45f));
                    break;
            }
            AddRenderer(icon, mb.Build("pickup_" + type), MatUnlit);

            var ring = new GameObject("Ring");
            ring.transform.SetParent(root.transform, false);
            var rr = AddRenderer(ring, Ring, MatGlow);
            SetGlowColor(rr, A(c, 0.65f));
            ring.transform.localPosition = new Vector3(0, 0.07f, 0);
            ring.transform.localScale = new Vector3(1.75f, 1f, 1.75f);
            var pool = new GameObject("GlowPool");
            pool.transform.SetParent(root.transform, false);
            var gr = AddRenderer(pool, Disc, MatGlow);
            SetGlowColor(gr, A(c, 0.28f));
            pool.transform.localPosition = new Vector3(0, 0.055f, 0);
            pool.transform.localScale = new Vector3(3.4f, 1f, 3.4f);
            return root;
        }

        public static void SetGlowColor(Renderer r, Color c)
        {
            if (r == null) return;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_Color", c);
            r.SetPropertyBlock(mpb);
        }
    }
}

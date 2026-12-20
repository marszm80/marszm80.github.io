using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>
    /// Q 版卡丁车与车手建模工厂：低矮宽体车身 + 外露大车轮 + 大头车手，全部由超椭球、旋转体、管道与挤出星形拼装，
    /// 再用顶点色合并为单个网格（一次 DrawCall）。
    /// </summary>
    public static class KartFactory
    {
        private static Color C(float r, float g, float b) => new Color(r, g, b, 1f);
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static void P(MeshBuilder mb, Mesh shape, float x, float y, float z, float sx, float sy, float sz, Color col, float rx = 0f, float ry = 0f, float rz = 0f)
        {
            mb.AddRaw(shape, Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz), new Vector3(sx, sy, sz)), col);
        }

        private static void T(MeshBuilder mb, Color col, float radius, int seg, params Vector3[] pts)
        {
            mb.AddTube(MeshKit.Curve(pts, 4), new[] { radius }, seg, col, true);
        }

        public struct VehicleDef { public string model; public string tex; public float length; public Color tintCol; public float tint; }

        private static Color VC(float r, float g, float b) => new Color(r, g, b, 1f);

        // 车手 → Kenney Toy Car Kit 车型 + 调色板变体（colormap / variation-a / variation-b），颜色与车手主色对应
        private static readonly VehicleDef[] Vehicles =
        {
            new VehicleDef { model = "vehicle-racer-low", tex = "colormap.png", length = 2.58f, tintCol = VC(1f, 0.5f, 0.32f), tint = 0.22f },     // 小焰：橙红赛车
            new VehicleDef { model = "vehicle-racer", tex = "colormap.png", length = 2.55f, tintCol = VC(0.2f, 0.85f, 0.68f), tint = 0.16f },       // 薄荷：青绿赛车
            new VehicleDef { model = "vehicle-vintage-racer", tex = "colormap.png", length = 2.55f, tintCol = VC(0.55f, 0.42f, 1f), tint = 0.14f }, // 星野：紫色复古赛车
            new VehicleDef { model = "vehicle-truck", tex = "variation-a.png", length = 2.55f, tintCol = VC(1f, 0.85f, 0.35f), tint = 0.18f },      // 团子：奶黄小货车
            new VehicleDef { model = "vehicle-speedster", tex = "variation-a.png", length = 2.55f, tintCol = VC(0.3f, 0.36f, 0.62f), tint = 0.22f }, // 黑酷：蓝紫跑车
            new VehicleDef { model = "vehicle-suv", tex = "variation-b.png", length = 2.55f, tintCol = VC(1f, 0.6f, 0.78f), tint = 0.78f },         // 蜜桃：粉红 SUV
        };

        public static VehicleDef VehicleAt(int id)
        {
            int n = Vehicles.Length;
            return Vehicles[((id % n) + n) % n];
        }

        /// <summary>Q 版车手（不含车身 / 车轮）：粉黑哥特洛丽塔羊角骑士，坐在玩具车驾驶位（造型见 DriverKit）。</summary>
        public static Mesh BuildDriver(Color team)
        {
            var mb = new MeshBuilder();
            DriverKit.Add(mb, team, true);
            return mb.Build("KartDriver");
        }

        /// <summary>车身 + 车手（不含车轮 / 尾焰）。局部坐标：+Z 前进，车轮着地面 y=0。</summary>
        public static Mesh BuildBody(Color team)
        {
            var mb = new MeshBuilder();
            Color cream = C(1f, 0.965f, 0.9f);
            Color dark = C(0.17f, 0.15f, 0.3f);
            Color light = Color.Lerp(team, Color.white, 0.55f);
            Color deep = Color.Lerp(team, C(0.18f, 0.13f, 0.4f), 0.5f);
            Color yellow = C(1f, 0.86f, 0.36f);
            Color chrome = C(0.84f, 0.88f, 0.98f);

            Mesh egg = MeshKit.Egg(), soft = MeshKit.SoftBox(), sph = MeshKit.Sphere(), cush = MeshKit.Cushion(), blob = MeshKit.Blob();
            Mesh star = MeshKit.Extrude("star", MeshKit.StarPts(5, 0.5f, 0.24f, 3), 0.26f, 0.07f);

            // ==================== 底盘与低矮宽体车壳 ====================
            P(mb, soft, 0f, 0.5f, 0f, 1.02f, 0.24f, 2.16f, dark);                 // 底盘
            P(mb, egg, 0f, 0.76f, 0.0f, 1.12f, 0.66f, 2.0f, team);               // 主车体
            P(mb, egg, 0f, 0.74f, 0.8f, 0.9f, 0.5f, 1.0f, team);                 // 前鼻
            P(mb, egg, 0f, 0.68f, 1.24f, 0.46f, 0.3f, 0.4f, cream);              // 鼻尖
            P(mb, soft, 0f, 1.03f, 0.72f, 0.3f, 0.09f, 0.92f, cream);            // 引擎盖拉花
            P(mb, star, 0f, 1.085f, 0.72f, 0.3f, 0.3f, 0.3f, yellow, -90f, 0f, 0f);
            // 前保险杠（圆管）
            T(mb, cream, 0.095f, 10, V(-0.62f, 0.4f, 1.0f), V(-0.4f, 0.37f, 1.26f), V(0f, 0.36f, 1.4f), V(0.4f, 0.37f, 1.26f), V(0.62f, 0.4f, 1.0f));
            // 后保险杠（左右两段圆管护角）
            T(mb, cream, 0.095f, 10, V(-0.62f, 0.5f, -1.0f), V(-0.52f, 0.48f, -1.22f), V(-0.32f, 0.48f, -1.36f));
            T(mb, cream, 0.095f, 10, V(0.62f, 0.5f, -1.0f), V(0.52f, 0.48f, -1.22f), V(0.32f, 0.48f, -1.36f));
            // 车尾徽章 + 尾灯
            P(mb, MeshKit.Egg(), 0f, 0.86f, -0.96f, 0.42f, 0.42f, 0.16f, cream);
            P(mb, star, 0f, 0.86f, -1.05f, 0.24f, 0.24f, 0.2f, yellow, 0f, 180f, 0f);
            P(mb, MeshKit.Egg(), -0.46f, 0.92f, -0.92f, 0.24f, 0.2f, 0.16f, C(1f, 0.55f, 0.42f), 0f, 28f, 0f);
            P(mb, MeshKit.Egg(), 0.46f, 0.92f, -0.92f, 0.24f, 0.2f, 0.16f, C(1f, 0.55f, 0.42f), 0f, -28f, 0f);
            // 侧箱（夹在前后轮之间，不遮车轮）
            P(mb, soft, -0.64f, 0.58f, -0.02f, 0.32f, 0.36f, 1.16f, deep);
            P(mb, soft, 0.64f, 0.58f, -0.02f, 0.32f, 0.36f, 1.16f, deep);
            P(mb, sph, -0.8f, 0.62f, 0.16f, 0.26f, 0.26f, 0.26f, cream);
            P(mb, sph, 0.8f, 0.62f, 0.16f, 0.26f, 0.26f, 0.26f, cream);
            P(mb, star, -0.82f, 0.62f, -0.26f, 0.32f, 0.32f, 0.32f, yellow, 0f, -90f, 0f);
            P(mb, star, 0.82f, 0.62f, -0.26f, 0.32f, 0.32f, 0.32f, yellow, 0f, 90f, 0f);
            // 四个小圆润轮拱（只盖住车轮顶部，车轮侧面与正面外露）
            P(mb, blob, -0.86f, 0.9f, 0.92f, 0.62f, 0.24f, 0.92f, light);
            P(mb, blob, 0.86f, 0.9f, 0.92f, 0.62f, 0.24f, 0.92f, light);
            P(mb, blob, -0.92f, 1.08f, -0.85f, 0.72f, 0.26f, 1.06f, light);
            P(mb, blob, 0.92f, 1.08f, -0.85f, 0.72f, 0.26f, 1.06f, light);
            // 车头大灯（带高光的圆润灯珠）
            P(mb, egg, -0.28f, 0.86f, 1.12f, 0.32f, 0.28f, 0.16f, C(1f, 0.95f, 0.72f), 0f, -12f, 0f);
            P(mb, egg, 0.28f, 0.86f, 1.12f, 0.32f, 0.28f, 0.16f, C(1f, 0.95f, 0.72f), 0f, 12f, 0f);
            P(mb, sph, -0.34f, 0.91f, 1.2f, 0.09f, 0.09f, 0.07f, Color.white);
            P(mb, sph, 0.22f, 0.91f, 1.2f, 0.09f, 0.09f, 0.07f, Color.white);

            // ==================== 座椅 / 方向盘 / 尾翼 / 排气 ====================
            P(mb, soft, 0f, 0.98f, -0.44f, 0.7f, 0.36f, 0.6f, dark);
            P(mb, egg, 0f, 1.24f, -0.78f, 0.78f, 0.7f, 0.34f, deep);
            P(mb, MeshKit.Torus(0.19f, 0.045f, 18, 8), 0f, 1.2f, 0.18f, 1f, 1f, 1f, dark, -52f, 0f, 0f);
            T(mb, dark, 0.05f, 8, V(0f, 1.02f, 0.08f), V(0f, 1.13f, 0.15f), V(0f, 1.2f, 0.19f));
            // 尾翼
            P(mb, soft, 0f, 1.6f, -1.02f, 1.44f, 0.14f, 0.42f, light, -6f, 0f, 0f);
            P(mb, soft, -0.71f, 1.58f, -1.02f, 0.13f, 0.3f, 0.46f, cream, -6f, 0f, 0f);
            P(mb, soft, 0.71f, 1.58f, -1.02f, 0.13f, 0.3f, 0.46f, cream, -6f, 0f, 0f);
            T(mb, deep, 0.065f, 8, V(-0.38f, 1.02f, -0.86f), V(-0.38f, 1.28f, -0.94f), V(-0.38f, 1.56f, -1.0f));
            T(mb, deep, 0.065f, 8, V(0.38f, 1.02f, -0.86f), V(0.38f, 1.28f, -0.94f), V(0.38f, 1.56f, -1.0f));
            // 排气管（双出，镀铬，略向外上方翘起）
            T(mb, chrome, 0.1f, 12, V(-0.34f, 1.0f, -0.96f), V(-0.35f, 1.05f, -1.15f), V(-0.38f, 1.1f, -1.32f));
            T(mb, chrome, 0.1f, 12, V(0.34f, 1.0f, -0.96f), V(0.35f, 1.05f, -1.15f), V(0.38f, 1.1f, -1.32f));
            P(mb, sph, -0.38f, 1.1f, -1.31f, 0.12f, 0.12f, 0.1f, cream);
            P(mb, sph, 0.38f, 1.1f, -1.31f, 0.12f, 0.12f, 0.1f, cream);

            // ==================== Q 版车手（与驾驶位车手同款：粉黑羊角骑士） ====================
            DriverKit.Add(mb, team, true);
            return mb.Build("KartBody");
        }

        /// <summary>大厅全身 Q 版角色：粉黑哥特洛丽塔羊角骑士（脚底 y=0，面向 +Z，造型见 DriverKit）。</summary>
        public static Mesh BuildChibi(Color team)
        {
            var mb = new MeshBuilder();
            DriverKit.Add(mb, team, false);
            return mb.Build("Chibi");
        }

        /// <summary>车轮网格：绕 Y 轴（放置时绕 Z 旋转 90° 使轮轴沿 X）。直径约 0.77，含轮胎 / 轮辋 / 轮毂 / 螺栓。</summary>
        public static Mesh BuildWheel(Color team)
        {
            var mb = new MeshBuilder();
            Color tire = C(0.14f, 0.13f, 0.22f);
            Color cream = C(1f, 0.965f, 0.9f);
            Color yellow = C(1f, 0.86f, 0.36f);
            var tireMesh = MeshKit.Lathe("tire", new[]
            {
                new Vector2(0.0006f, -0.17f), new Vector2(0.2f, -0.17f), new Vector2(0.32f, -0.14f), new Vector2(0.385f, -0.045f),
                new Vector2(0.385f, 0.045f), new Vector2(0.32f, 0.14f), new Vector2(0.2f, 0.17f), new Vector2(0.0006f, 0.17f)
            }, 20, 2);
            var rimMesh = MeshKit.Lathe("rim", new[]
            {
                new Vector2(0.0006f, -0.195f), new Vector2(0.12f, -0.195f), new Vector2(0.21f, -0.175f), new Vector2(0.245f, -0.11f),
                new Vector2(0.245f, 0.11f), new Vector2(0.21f, 0.175f), new Vector2(0.12f, 0.195f), new Vector2(0.0006f, 0.195f)
            }, 16, 2);
            mb.AddRaw(tireMesh, Matrix4x4.identity, tire);
            mb.AddRaw(rimMesh, Matrix4x4.identity, cream);
            mb.AddRaw(MeshKit.Egg(), Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.34f, 0.46f, 0.34f)), team);
            var bolt = MeshKit.Sphere(8, 6);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 5; i++)
                {
                    float a = i / 5f * Mathf.PI * 2f;
                    mb.AddRaw(bolt, Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * 0.17f, side * 0.19f, Mathf.Sin(a) * 0.17f), Quaternion.identity, Vector3.one * 0.075f), yellow);
                }
            return mb.Build("KartWheel");
        }

        public static Mesh BuildFlame()
        {
            return MeshKit.Flame(10);
        }
    }
}

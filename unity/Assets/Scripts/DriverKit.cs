using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>
    /// 粉黑哥特洛丽塔 × 羊角骑士 Q 版车手（大厅全身 / 驾驶位共用同一套造型）。
    /// 参考手绘设定：卷曲羊角 + 角根蝴蝶结、蓬松黑发与呆毛、蕾丝荷叶领 + 领结、胸前交叉束带、
    /// 铠甲腰封与裙甲、黑外粉里披风、百褶短裙 + 过膝袜 + 十字绑带玛丽珍鞋。
    /// 主色固定为粉黑 + 象牙白蕾丝 + 金色扣饰；车手主色只用于虹膜与少量点缀，保证整体是粉黑色调。
    /// 本地坐标：面向 +Z，站立时脚底 y=0；seated=true 时省去双腿并由驾驶位框架映射到原车手位置。
    /// </summary>
    public static class DriverKit
    {
        static Matrix4x4 F;
        static readonly Dictionary<string, Mesh> TorCache = new Dictionary<string, Mesh>();

        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static void P(MeshBuilder mb, Mesh shape, float x, float y, float z, float sx, float sy, float sz, Color col, float rx = 0f, float ry = 0f, float rz = 0f)
        {
            mb.AddRaw(shape, F * Matrix4x4.TRS(V(x, y, z), Quaternion.Euler(rx, ry, rz), V(sx, sy, sz)), col);
        }

        static void PR(MeshBuilder mb, Mesh shape, Vector3 pos, Quaternion rot, Vector3 scale, Color col)
        {
            mb.AddRaw(shape, F * Matrix4x4.TRS(pos, rot, scale), col);
        }

        static Mesh Tor(float R, float r, int seg = 18, int side = 8)
        {
            string k = R.ToString("F3") + "_" + r.ToString("F3") + "_" + seg + "_" + side;
            if (!TorCache.TryGetValue(k, out var m)) { m = MeshKit.Torus(R, r, seg, side); TorCache[k] = m; }
            return m;
        }

        /// <summary>沿控制点生成带粗细渐变的圆润管道（已应用当前角色框架）。</summary>
        static void Tube(MeshBuilder mb, Color col, int sides, Vector3[] ctrl, float[] ctrlRadii, int subdiv = 4)
        {
            var sm = MeshKit.Curve(ctrl, subdiv);
            var wp = new Vector3[sm.Length];
            for (int i = 0; i < sm.Length; i++) wp[i] = F.MultiplyPoint3x4(sm[i]);
            float[] rad = new float[sm.Length];
            int n = ctrl.Length;
            for (int i = 0; i < sm.Length; i++)
            {
                float u = i / (float)(sm.Length - 1) * (n - 1);
                int k = Mathf.Min(n - 2, Mathf.FloorToInt(u));
                rad[i] = Mathf.Lerp(ctrlRadii[k], ctrlRadii[k + 1], u - k);
            }
            mb.AddTube(wp, rad, sides, col, true);
        }

        static Vector3[] Mirror(float s, params Vector3[] pts)
        {
            var r = new Vector3[pts.Length];
            for (int i = 0; i < pts.Length; i++) r[i] = new Vector3(pts[i].x * s, pts[i].y, pts[i].z);
            return r;
        }

        public static void Add(MeshBuilder mb, Color team, bool seated)
        {
            F = seated
                ? Matrix4x4.TRS(new Vector3(0f, 0.44f, -0.42f), Quaternion.identity, Vector3.one * 0.95f)
                : Matrix4x4.identity;

            // ==================== 调色板：粉黑为主，象牙白蕾丝 + 金属铠饰 ====================
            Color ink = C(0.115f, 0.08f, 0.15f);       // 黑紫主色（服装 / 披风外层）
            Color ink2 = C(0.20f, 0.145f, 0.255f);     // 次级深色（褶裥 / 袖 / 袜）
            Color plum = C(0.33f, 0.235f, 0.41f);      // 发丝 / 衣料高光层次
            Color hairA = C(0.115f, 0.08f, 0.155f);    // 发色
            Color hairHi = C(0.31f, 0.215f, 0.39f);    // 发丝亮部
            Color hairHi2 = C(0.22f, 0.155f, 0.29f);   // 发丝中调
            Color hairLo = C(0.09f, 0.062f, 0.12f);    // 发丝暗部
            Color pink = C(1.00f, 0.43f, 0.68f);       // 主粉（蝴蝶结 / 饰边 / 丝带）
            Color pinkD = C(0.84f, 0.22f, 0.50f);      // 深粉（丝带尾部 / 阴影）
            Color pinkL = C(1.00f, 0.76f, 0.86f);      // 浅粉（高光 / 角尖）
            Color ivory = C(1.00f, 0.965f, 0.94f);     // 蕾丝 / 荷叶边 / 袖口
            Color steel = C(0.44f, 0.45f, 0.58f);      // 铠甲钢面
            Color silver = C(0.90f, 0.92f, 1.00f);     // 铠甲亮边
            Color gold = C(1.00f, 0.84f, 0.48f);       // 金扣 / 铆钉
            Color skin = C(1.00f, 0.905f, 0.855f);     // 肤色
            Color blushC = C(1.00f, 0.62f, 0.72f);     // 腮红
            Color hornC = C(0.975f, 0.885f, 0.925f);   // 羊角（玫瑰象牙）
            Color hornD = C(0.37f, 0.27f, 0.38f);      // 角环纹理
            Color eyeD = C(0.085f, 0.06f, 0.12f);      // 瞳色底
            Color lash = C(0.06f, 0.045f, 0.09f);      // 睫毛
            Color mouthD = C(0.60f, 0.20f, 0.31f);     // 口腔
            Color iris = Color.Lerp(Color.Lerp(team, pink, 0.18f), C(1f, 0.80f, 0.86f), 0.30f);
            Color accentC = Color.Lerp(team, pink, 0.25f);

            Mesh egg = MeshKit.Egg(), soft = MeshKit.SoftBox(), sph = MeshKit.Sphere(), blob = MeshKit.Blob(14);
            Mesh gem = MeshKit.Gem(6, 0.9f, 0.5f);

            // ==================== 双腿：过膝袜 + 十字绑带玛丽珍鞋 ====================
            if (!seated)
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    float lx = 0.155f * s;
                    // 鞋底 + 黑漆皮鞋面 + 鞋头高光
                    P(mb, soft, lx, 0.045f, 0.075f, 0.30f, 0.075f, 0.46f, ink);
                    P(mb, soft, lx, 0.06f, 0.075f, 0.325f, 0.045f, 0.48f, pinkD);
                    P(mb, egg, lx, 0.115f, 0.10f, 0.30f, 0.20f, 0.44f, ink);
                    P(mb, egg, lx, 0.135f, 0.225f, 0.265f, 0.15f, 0.20f, plum);
                    P(mb, egg, lx - 0.04f, 0.19f, 0.24f, 0.11f, 0.055f, 0.10f, C(0.52f, 0.42f, 0.60f));
                    // 十字绑带（粉）+ 外侧小蝴蝶结
                    P(mb, soft, lx, 0.20f, 0.145f, 0.255f, 0.045f, 0.05f, pink, 34f, 0f, 0f);
                    P(mb, soft, lx, 0.20f, 0.145f, 0.255f, 0.045f, 0.05f, pinkD, -34f, 0f, 0f);
                    P(mb, sph, lx + 0.015f * s, 0.215f, 0.19f, 0.075f, 0.07f, 0.06f, gold);
                    P(mb, egg, lx + 0.125f * s, 0.235f, 0.06f, 0.11f, 0.09f, 0.07f, pink, 0f, 0f, 28f * s);
                    P(mb, egg, lx + 0.125f * s, 0.235f, 0.06f, 0.11f, 0.09f, 0.07f, pinkD, 0f, 0f, -28f * s);
                    // 过膝袜（深色）+ 粉色袜口 + 蕾丝边
                    P(mb, MeshKit.Capsule(0.098f, 0.20f, 12), lx, 0.385f, 0.005f, 1f, 1f, 1f, ink2);
                    P(mb, egg, lx, 0.385f, 0.025f, 0.185f, 0.30f, 0.185f, ink2);
                    P(mb, Tor(0.102f, 0.030f, 16, 7), lx, 0.475f, 0.005f, 1f, 1f, 1f, pink);
                    P(mb, Tor(0.098f, 0.020f, 16, 6), lx, 0.505f, 0.005f, 1f, 1f, 1f, ivory);
                    P(mb, sph, lx + 0.095f * s, 0.475f, 0.05f, 0.085f, 0.07f, 0.05f, pinkL);
                    // 绝对领域（裙摆与袜口之间的一小段肤色）
                    P(mb, egg, lx, 0.545f, 0.0f, 0.175f, 0.13f, 0.175f, skin);
                }
            }

            // ==================== 百褶短裙（黑 + 粉边 + 象牙荷叶裙撑）====================
            if (skirtMesh == null)
            {
                skirtMesh = MeshKit.Lathe("gothicSkirt22", new[]
                {
                    new Vector2(0.0006f, 0.0f), new Vector2(0.44f, 0.0f), new Vector2(0.49f, 0.055f),
                    new Vector2(0.44f, 0.16f), new Vector2(0.345f, 0.27f), new Vector2(0.28f, 0.32f), new Vector2(0.0006f, 0.32f)
                }, 22, 3);
            }
            P(mb, skirtMesh, 0f, 0.50f, 0f, 1f, 1f, 0.94f, ink);
            for (int k = 0; k < 12; k++)
            {
                float a = k * 30f + 15f;
                float rad = a * Mathf.Deg2Rad;
                float rx = Mathf.Sin(rad) * 0.385f, rz = Mathf.Cos(rad) * 0.385f * 0.94f;
                Color pc = (k % 2 == 0) ? ink2 : plum;
                P(mb, soft, rx, 0.645f, rz, 0.10f, 0.30f, 0.055f, pc, -17f, a, 0f);
                P(mb, soft, rx * 1.05f, 0.56f, rz * 1.05f, 0.085f, 0.085f, 0.05f, (k % 3 == 0) ? pink : pinkD, -17f, a, 0f);
            }
            P(mb, Tor(0.455f, 0.036f, 28, 8), 0f, 0.532f, 0f, 1f, 1f, 0.94f, pink);
            P(mb, Tor(0.425f, 0.030f, 28, 8), 0f, 0.498f, 0f, 1f, 1f, 0.94f, ivory);
            P(mb, Tor(0.285f, 0.032f, 24, 8), 0f, 0.795f, 0f, 1f, 1f, 0.92f, pinkD);

            // ==================== 铠甲腰封 / 裙甲 / 中央宝石扣 ====================
            P(mb, soft, 0f, 0.835f, 0f, 0.60f, 0.15f, 0.50f, ink2);
            P(mb, soft, 0f, 0.845f, 0.232f, 0.27f, 0.185f, 0.09f, steel);
            P(mb, soft, 0f, 0.918f, 0.243f, 0.245f, 0.045f, 0.075f, silver);
            P(mb, soft, 0f, 0.768f, 0.247f, 0.25f, 0.04f, 0.065f, silver);
            P(mb, gem, 0f, 0.85f, 0.305f, 0.13f, 0.15f, 0.10f, pink);
            P(mb, gem, 0f, 0.85f, 0.325f, 0.06f, 0.07f, 0.075f, pinkL);
            P(mb, Tor(0.088f, 0.025f, 18, 7), 0f, 0.85f, 0.288f, 1f, 1f, 1f, gold, 90f, 0f, 0f);
            P(mb, soft, 0f, 0.83f, -0.255f, 0.30f, 0.15f, 0.06f, steel);
            foreach (float s in new[] { -1f, 1f })
            {
                P(mb, soft, 0.185f * s, 0.845f, 0.175f, 0.165f, 0.16f, 0.065f, steel, 0f, 40f * s, 0f);
                P(mb, soft, 0.19f * s, 0.90f, 0.18f, 0.15f, 0.038f, 0.06f, silver, 0f, 40f * s, 0f);
                P(mb, soft, 0.215f * s, 0.765f, 0.155f, 0.18f, 0.085f, 0.06f, steel, 0f, 40f * s, 0f);
                P(mb, soft, 0.218f * s, 0.812f, 0.16f, 0.175f, 0.03f, 0.055f, pink, 0f, 40f * s, 0f);
                P(mb, sph, 0.262f * s, 0.865f, 0.135f, 0.062f, 0.062f, 0.062f, gold);
                P(mb, sph, 0.30f * s, 0.80f, 0.09f, 0.05f, 0.05f, 0.05f, gold);
            }

            // ==================== 上身：黑胸衣 + 象牙衬衫褶边 + 交叉束带 + 领结 ====================
            P(mb, egg, 0f, 1.005f, 0f, 0.60f, 0.58f, 0.47f, ink);
            P(mb, egg, 0f, 1.015f, 0.105f, 0.36f, 0.33f, 0.255f, ivory);
            P(mb, soft, 0f, 1.0f, 0.238f, 0.105f, 0.31f, 0.05f, ivory);
            P(mb, soft, 0f, 1.0f, 0.252f, 0.065f, 0.29f, 0.048f, C(0.955f, 0.90f, 0.90f));
            foreach (float s in new[] { -1f, 1f })
            {
                P(mb, soft, 0f, 1.0f, 0.24f, 0.49f, 0.068f, 0.038f, ink2, 0f, 0f, 42f * s);
                P(mb, soft, 0f, 1.0f, 0.263f, 0.46f, 0.026f, 0.03f, pink, 0f, 0f, 42f * s);
                P(mb, sph, 0.228f * s, 1.148f, 0.14f, 0.072f, 0.072f, 0.064f, gold);
                P(mb, blob, 0.085f * s, 1.13f, 0.185f, 0.13f, 0.10f, 0.10f, ivory);
            }
            // 胸前蝴蝶结
            P(mb, sph, 0f, 1.07f, 0.285f, 0.105f, 0.10f, 0.095f, pink);
            foreach (float s in new[] { -1f, 1f })
            {
                P(mb, egg, 0.135f * s, 1.085f, 0.252f, 0.228f, 0.155f, 0.095f, pink, 0f, 0f, 20f * s);
                P(mb, egg, 0.13f * s, 1.083f, 0.275f, 0.122f, 0.082f, 0.08f, pinkD, 0f, 0f, 20f * s);
                P(mb, soft, 0.072f * s, 0.985f, 0.268f, 0.09f, 0.215f, 0.048f, pinkD, 4f, 0f, 15f * s);
                P(mb, soft, 0.084f * s, 0.885f, 0.275f, 0.068f, 0.085f, 0.042f, pink, 4f, 0f, 15f * s);
            }
            P(mb, gem, 0f, 1.07f, 0.33f, 0.068f, 0.078f, 0.05f, accentC);

            // ==================== 披风（黑外粉里 + 金色滚边 + 肩部披肩）====================
            P(mb, soft, 0f, 0.78f, -0.285f, 0.74f, 0.88f, 0.13f, ink, 8f, 0f, 0f);
            P(mb, soft, 0f, 0.34f, -0.365f, 0.62f, 0.075f, 0.105f, pink, 8f, 0f, 0f);
            P(mb, soft, 0f, 0.395f, -0.36f, 0.60f, 0.03f, 0.10f, gold, 8f, 0f, 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                // 侧披风片（向后外展）
                P(mb, soft, 0.345f * s, 0.77f, -0.15f, 0.44f, 0.86f, 0.115f, ink, 7f, 34f * s, 0f);
                // 前襟：黑外 + 粉里 + 金边
                P(mb, soft, 0.48f * s, 0.85f, -0.02f, 0.225f, 0.74f, 0.075f, ink, 4f, 58f * s, 0f);
                P(mb, soft, 0.462f * s, 0.85f, 0.024f, 0.145f, 0.72f, 0.05f, pinkD, 4f, 58f * s, 0f);
                P(mb, soft, 0.44f * s, 0.85f, 0.045f, 0.075f, 0.71f, 0.045f, pink, 4f, 58f * s, 0f);
                P(mb, soft, 0.414f * s, 0.85f, 0.066f, 0.026f, 0.72f, 0.035f, gold, 4f, 58f * s, 0f);
                // 肩部披肩 + 粉色滚边
                P(mb, soft, 0.37f * s, 1.155f, -0.03f, 0.25f, 0.105f, 0.30f, ink, 0f, 18f * s, -8f * s);
                P(mb, soft, 0.445f * s, 1.115f, -0.035f, 0.055f, 0.045f, 0.29f, pink, 0f, 18f * s, -8f * s);
                // 披风搭扣链
                P(mb, sph, 0.175f * s, 1.135f, 0.215f, 0.085f, 0.085f, 0.07f, gold);
                P(mb, sph, 0.105f * s, 1.155f, 0.235f, 0.05f, 0.05f, 0.045f, pinkL);
            }

            // ==================== 蕾丝荷叶领 + 颈饰 ====================
            P(mb, Tor(0.252f, 0.042f, 22, 8), 0f, 1.178f, 0.02f, 1f, 0.88f, 1f, ivory, 10f, 0f, 0f);
            for (int i = -3; i <= 3; i++)
            {
                float a = i * 25f;
                float rad = a * Mathf.Deg2Rad;
                float fx = Mathf.Sin(rad) * 0.262f, fz = Mathf.Cos(rad) * 0.262f + 0.02f;
                P(mb, blob, fx, 1.135f - Mathf.Abs(i) * 0.004f, fz, 0.118f, 0.098f, 0.105f, ivory);
                if ((i & 1) == 0) P(mb, sph, fx * 1.04f, 1.115f, fz + 0.02f, 0.048f, 0.048f, 0.045f, pinkL);
            }
            P(mb, Tor(0.22f, 0.03f, 22, 8), 0f, 1.228f, 0.03f, 1f, 0.95f, 1f, pink, 8f, 0f, 0f);
            P(mb, sph, 0f, 1.225f, 0.252f, 0.068f, 0.07f, 0.06f, gold);
            P(mb, gem, 0f, 1.225f, 0.276f, 0.044f, 0.05f, 0.04f, pink);

            // ==================== 泡泡袖 + 手臂 + 蕾丝袖口 ====================
            foreach (float s in new[] { -1f, 1f })
            {
                P(mb, egg, 0.305f * s, 1.085f, 0.0f, 0.29f, 0.28f, 0.31f, ink);
                P(mb, blob, 0.325f * s, 1.145f, 0.06f, 0.16f, 0.14f, 0.16f, ink2);
                if (!seated)
                {
                    Tube(mb, ink, 10,
                        new[] { V(0.31f * s, 1.05f, 0.0f), V(0.395f * s, 0.90f, 0.04f), V(0.44f * s, 0.755f, 0.10f) },
                        new[] { 0.098f, 0.086f, 0.078f });
                    P(mb, Tor(0.088f, 0.032f, 16, 8), 0.452f * s, 0.748f, 0.104f, 1f, 1f, 1f, pink, 0f, 0f, 16f * s);
                    P(mb, blob, 0.458f * s, 0.71f, 0.116f, 0.148f, 0.08f, 0.148f, ivory);
                    P(mb, sph, 0.468f * s, 0.642f, 0.13f, 0.172f, 0.172f, 0.172f, skin);
                    P(mb, sph, 0.425f * s, 0.668f, 0.17f, 0.078f, 0.078f, 0.064f, skin);
                }
                else
                {
                    // 驾驶姿势：双臂前伸握住方向盘
                    Tube(mb, ink, 10,
                        new[] { V(0.30f * s, 1.07f, 0.03f), V(0.36f * s, 0.96f, 0.30f), V(0.21f * s, 0.855f, 0.60f) },
                        new[] { 0.098f, 0.086f, 0.078f });
                    P(mb, Tor(0.094f, 0.034f, 16, 8), 0.275f * s, 0.895f, 0.475f, 1f, 1f, 1f, pink, 62f, 0f, 0f);
                    P(mb, blob, 0.25f * s, 0.878f, 0.525f, 0.17f, 0.10f, 0.17f, ivory);
                    P(mb, sph, 0.20f * s, 0.842f, 0.62f, 0.16f, 0.16f, 0.16f, skin);
                }
            }

            // ==================== 头部：脸 + 耳朵 ====================
            Vector3 head = new Vector3(0f, 1.58f, 0.06f);
            Color hairShadow = hairLo;
            P(mb, MeshKit.Egg(), head.x, head.y, head.z, 1.04f, 1.0f, 0.96f, skin);
            P(mb, egg, 0.50f, 1.525f, 0.01f, 0.17f, 0.21f, 0.17f, skin);
            P(mb, egg, -0.50f, 1.525f, 0.01f, 0.17f, 0.21f, 0.17f, skin);

            // ==================== 头发：黑紫蓬松卷发（带高光发丝层次）====================
            P(mb, MeshKit.Egg(), 0f, 1.675f, -0.055f, 1.17f, 1.09f, 1.07f, hairLo);
            P(mb, MeshKit.Egg(), 0f, 1.66f, -0.02f, 1.14f, 1.06f, 1.08f, hairA);
            // 两侧大团卷发（参考手绘的蓬松侧发）+ 高光
            foreach (float s in new[] { -1f, 1f })
            {
                P(mb, blob, 0.56f * s, 1.70f, -0.03f, 0.46f, 0.50f, 0.48f, hairA);
                P(mb, blob, 0.665f * s, 1.50f, -0.02f, 0.30f, 0.34f, 0.32f, hairA);
                P(mb, blob, 0.72f * s, 1.32f, -0.04f, 0.20f, 0.24f, 0.22f, hairHi2);
                P(mb, blob, 0.615f * s, 1.875f, 0.085f, 0.21f, 0.16f, 0.20f, hairHi, 0f, 0f, 22f * s);
                P(mb, blob, 0.795f * s, 1.64f, 0.055f, 0.15f, 0.19f, 0.15f, hairHi2, 0f, 0f, 14f * s);
                P(mb, blob, 0.62f * s, 1.55f, 0.12f, 0.11f, 0.15f, 0.11f, hairHi2);
            }
            // 后发垂落与发尾卷
            P(mb, blob, 0f, 1.42f, -0.35f, 1.04f, 0.88f, 0.56f, hairA);
            P(mb, blob, 0.34f, 1.14f, -0.29f, 0.40f, 0.38f, 0.38f, hairA);
            P(mb, blob, -0.34f, 1.14f, -0.29f, 0.40f, 0.38f, 0.38f, hairA);
            P(mb, blob, 0f, 1.09f, -0.37f, 0.46f, 0.36f, 0.34f, hairA);
            P(mb, blob, 0.42f, 1.01f, -0.24f, 0.21f, 0.23f, 0.21f, hairHi2);
            P(mb, blob, -0.42f, 1.01f, -0.24f, 0.21f, 0.23f, 0.21f, hairHi2);
            P(mb, blob, 0f, 0.94f, -0.33f, 0.24f, 0.20f, 0.20f, hairHi2);
            // 鬓发（垂在肩前的两束 + 粉色小发带）
            foreach (float s in new[] { -1f, 1f })
            {
                P(mb, egg, 0.475f * s, 1.33f, 0.235f, 0.235f, 0.42f, 0.25f, hairA, -6f, 0f, 8f * s);
                P(mb, egg, 0.505f * s, 1.11f, 0.225f, 0.195f, 0.30f, 0.21f, hairA, -4f, 0f, 4f * s);
                P(mb, blob, 0.495f * s, 0.955f, 0.235f, 0.155f, 0.17f, 0.15f, hairHi2);
                P(mb, blob, 0.52f * s, 1.30f, 0.33f, 0.075f, 0.21f, 0.075f, hairHi, 0f, 0f, 6f * s);
                P(mb, Tor(0.082f, 0.026f, 14, 7), 0.49f * s, 1.215f, 0.235f, 1f, 1f, 1f, pink, 80f, 0f, 0f);
                P(mb, egg, 0.575f * s, 1.205f, 0.275f, 0.10f, 0.08f, 0.06f, pink, 0f, 0f, 30f * s);
                P(mb, egg, 0.575f * s, 1.205f, 0.275f, 0.10f, 0.08f, 0.06f, pinkD, 0f, 0f, -30f * s);
            }
            // 刘海（中间长刘海 + 两侧层次 + 高光发丝 + 两缕粉色挑染）
            P(mb, egg, 0.015f, 1.885f, 0.43f, 0.225f, 0.40f, 0.155f, hairA, -12f, 0f, -3f);
            foreach (float s in new[] { -1f, 1f })
            {
                P(mb, egg, 0.205f * s, 1.89f, 0.41f, 0.20f, 0.375f, 0.15f, hairA, -12f, -6f * s, 9f * s);
                P(mb, egg, 0.405f * s, 1.82f, 0.325f, 0.20f, 0.42f, 0.165f, hairA, -8f, -25f * s, 11f * s);
                P(mb, egg, 0.298f * s, 1.862f, 0.448f, 0.052f, 0.28f, 0.095f, pink, -12f, -8f * s, 10f * s);
                P(mb, blob, 0.475f * s, 1.855f, 0.285f, 0.15f, 0.21f, 0.10f, hairHi, 0f, 0f, 10f * s);
                P(mb, blob, 0.175f * s, 1.955f, 0.40f, 0.13f, 0.11f, 0.10f, hairHi2, 0f, 0f, 10f * s);
            }
            P(mb, blob, 0.02f, 1.99f, 0.35f, 0.36f, 0.145f, 0.16f, hairHi, 0f, 0f, 4f);
            // 呆毛
            Tube(mb, hairA, 9, new[] { V(0.02f, 2.18f, -0.02f), V(0.09f, 2.44f, 0.0f), V(0.25f, 2.54f, 0.05f), V(0.32f, 2.40f, 0.10f) },
                new[] { 0.062f, 0.056f, 0.042f, 0.02f });
            P(mb, sph, 0.33f, 2.385f, 0.105f, 0.075f, 0.075f, 0.075f, pink);

            // ==================== 羊角（向外展开再向下回卷的公羊角）+ 角根蝴蝶结 + 细环纹 ====================
            foreach (float s in new[] { -1f, 1f })
            {
                var hp = Mirror(s,
                    V(0.38f, 2.02f, 0.04f), V(0.485f, 2.21f, 0.065f), V(0.64f, 2.335f, 0.095f),
                    V(0.80f, 2.315f, 0.12f), V(0.885f, 2.185f, 0.15f), V(0.865f, 2.045f, 0.17f), V(0.78f, 1.955f, 0.185f));
                Tube(mb, hornC, 12, hp, new[] { 0.125f, 0.146f, 0.142f, 0.122f, 0.098f, 0.064f, 0.028f }, 4);
                P(mb, sph, hp[6].x, hp[6].y, hp[6].z, 0.072f, 0.072f, 0.072f, pinkL);
                // 细角环（柔和紫粉，中段一枚金环）
                float[] ringR = { 0.143f, 0.138f, 0.120f, 0.096f };
                for (int k = 1; k <= 4; k++)
                {
                    Vector3 tan = k == 1 ? (hp[2] - hp[0]) : (hp[Mathf.Min(6, k + 1)] - hp[k - 1]);
                    tan.Normalize();
                    Quaternion rot = Quaternion.FromToRotation(Vector3.up, tan);
                    Color rc = k == 3 ? gold : C(0.74f, 0.52f, 0.64f);
                    PR(mb, Tor(ringR[k - 1], k == 3 ? 0.019f : 0.021f, 16, 7), hp[k], rot, Vector3.one, rc);
                }
                // 角根粉色蝴蝶结
                P(mb, sph, 0.455f * s, 2.065f, 0.135f, 0.102f, 0.098f, 0.092f, pink);
                P(mb, egg, 0.335f * s, 2.10f, 0.155f, 0.19f, 0.13f, 0.082f, pink, 0f, 12f * s, 24f * s);
                P(mb, egg, 0.575f * s, 2.10f, 0.155f, 0.19f, 0.13f, 0.082f, pink, 0f, -12f * s, -24f * s);
                P(mb, egg, 0.37f * s, 2.09f, 0.173f, 0.098f, 0.068f, 0.068f, pinkD, 0f, 0f, 24f * s);
                P(mb, egg, 0.54f * s, 2.09f, 0.173f, 0.098f, 0.068f, 0.068f, pinkD, 0f, 0f, -24f * s);
                P(mb, soft, 0.445f * s, 1.945f, 0.18f, 0.075f, 0.20f, 0.042f, pinkD, 8f, 0f, 12f * s);
                P(mb, sph, 0.455f * s, 2.065f, 0.186f, 0.06f, 0.06f, 0.058f, gold);
            }

            // ==================== 发饰：✖ 发夹 + 小花夹 ====================
            P(mb, soft, 0.435f, 1.905f, 0.335f, 0.20f, 0.046f, 0.046f, pink, 0f, 26f, 40f);
            P(mb, soft, 0.435f, 1.905f, 0.335f, 0.20f, 0.046f, 0.046f, pinkD, 0f, 26f, -40f);
            P(mb, sph, 0.44f, 1.905f, 0.378f, 0.068f, 0.068f, 0.058f, gold);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f;
                float rad = a * Mathf.Deg2Rad;
                P(mb, blob, -0.445f + Mathf.Cos(rad) * 0.078f, 1.855f + Mathf.Sin(rad) * 0.078f, 0.35f,
                    0.085f, 0.085f, 0.08f, i % 2 == 0 ? pinkL : ivory);
            }
            P(mb, sph, -0.445f, 1.855f, 0.39f, 0.068f, 0.068f, 0.055f, gold);

            // ==================== 五官：深色大眼 + 下缘虹膜微光 + 睫毛 + 腮红 + 浅笑 ====================
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 dir = new Vector3(s * 0.345f, 0.015f, 0.94f).normalized;
                Vector3 ep = head + dir * 0.488f;
                Quaternion er = Quaternion.LookRotation(dir);
                // 深色眼眶（黑紫亮面）
                mb.AddRaw(egg, F * Matrix4x4.TRS(ep, er, new Vector3(0.262f, 0.342f, 0.10f)), eyeD);
                // 虹膜：只在眼睛下半部透出车手色微光 + 深瞳孔 + 高光
                mb.AddRaw(egg, F * Matrix4x4.TRS(ep + er * new Vector3(0f, -0.048f, 0.040f), er, new Vector3(0.19f, 0.215f, 0.07f)), Color.Lerp(iris, eyeD, 0.30f));
                mb.AddRaw(egg, F * Matrix4x4.TRS(ep + er * new Vector3(0f, -0.060f, 0.052f), er, new Vector3(0.125f, 0.13f, 0.058f)), iris);
                mb.AddRaw(egg, F * Matrix4x4.TRS(ep + er * new Vector3(0f, -0.022f, 0.068f), er, new Vector3(0.088f, 0.145f, 0.05f)), eyeD);
                mb.AddRaw(sph, F * Matrix4x4.TRS(ep + er * new Vector3(s * -0.058f, 0.106f, 0.082f), er, Vector3.one * 0.105f), Color.white);
                mb.AddRaw(sph, F * Matrix4x4.TRS(ep + er * new Vector3(s * 0.068f, -0.074f, 0.080f), er, Vector3.one * 0.050f), Color.white);
                mb.AddRaw(sph, F * Matrix4x4.TRS(ep + er * new Vector3(s * 0.022f, 0.028f, 0.088f), er, Vector3.one * 0.026f), pinkL);
                // 上睫毛（粗眼线）+ 眼尾小挑
                mb.AddRaw(soft, F * Matrix4x4.TRS(ep + er * new Vector3(0f, 0.158f, 0.032f), er * Quaternion.Euler(0f, 0f, s * -9f), new Vector3(0.286f, 0.038f, 0.06f)), lash);
                mb.AddRaw(soft, F * Matrix4x4.TRS(ep + er * new Vector3(s * 0.145f, 0.135f, 0.028f), er * Quaternion.Euler(0f, 0f, s * -38f), new Vector3(0.082f, 0.03f, 0.05f)), lash);
                // 细眉（柔和莓棕）
                mb.AddRaw(soft, F * Matrix4x4.TRS(ep + er * new Vector3(0f, 0.262f, 0.02f), er * Quaternion.Euler(0f, 0f, s * -13f), new Vector3(0.172f, 0.032f, 0.044f)), C(0.44f, 0.29f, 0.37f));
                // 腮红 + 小斜线
                Vector3 bdir = new Vector3(s * 0.72f, -0.22f, 0.66f).normalized;
                mb.AddRaw(egg, F * Matrix4x4.TRS(head + bdir * 0.458f, Quaternion.LookRotation(bdir), new Vector3(0.205f, 0.105f, 0.058f)), blushC);
                mb.AddRaw(soft, F * Matrix4x4.TRS(head + bdir * 0.472f + new Vector3(s * 0.038f, 0.008f, 0f), Quaternion.LookRotation(bdir) * Quaternion.Euler(0f, 0f, 24f), new Vector3(0.06f, 0.019f, 0.028f)), C(1f, 0.82f, 0.88f));
            }
            // 浅笑（小开口 + 小虎牙）
            {
                Vector3 mdir = new Vector3(0f, -0.25f, 0.968f).normalized;
                Quaternion mr = Quaternion.LookRotation(mdir);
                mb.AddRaw(egg, F * Matrix4x4.TRS(head + mdir * 0.468f, mr, new Vector3(0.132f, 0.08f, 0.05f)), mouthD);
                mb.AddRaw(egg, F * Matrix4x4.TRS(head + mdir * 0.480f + mr * new Vector3(0f, -0.023f, 0f), mr, new Vector3(0.072f, 0.04f, 0.04f)), C(1f, 0.60f, 0.66f));
                mb.AddRaw(egg, F * Matrix4x4.TRS(head + mdir * 0.484f + mr * new Vector3(0.042f, 0.02f, 0f), mr, new Vector3(0.028f, 0.034f, 0.028f)), ivory);
            }
        }

        static Mesh skirtMesh;
    }
}

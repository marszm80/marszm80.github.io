using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.SteelVanguard
{
    /// <summary>程序化像素美术：运行时绘制全部 32px 精灵与场景贴图（Point 过滤，无外部图片素材）。</summary>
    public class TankArt
    {
        public readonly TankData.ThemeDef th;
        public Texture2D Ground, Steel, Trees, Ice, Eagle, EagleBroken;
        public Texture2D BulletP, BulletE, Muzzle, Glow, Vignette, Scan;
        public Texture2D[] Brick = new Texture2D[16];
        public Texture2D[] Water = new Texture2D[3];
        public Texture2D[] ExplodeBig = new Texture2D[6];
        public Texture2D[] ExplodeSmall = new Texture2D[4];
        public Texture2D[] Sparkle = new Texture2D[4];
        public Texture2D[] Powers = new Texture2D[6];

        static readonly Color32 White = new Color32(255, 255, 255, 255);
        static readonly Color32 FireWhite = new Color32(0xFF, 0xF8, 0xDC, 255);
        static readonly Color32 FireYellow = new Color32(0xFF, 0xE0, 0x66, 255);
        static readonly Color32 FireOrange = new Color32(0xFF, 0x9A, 0x2E, 255);
        static readonly Color32 FireRed = new Color32(0xF2, 0x4E, 0x2E, 255);
        static readonly Color32 Smoke = new Color32(0x5A, 0x62, 0x70, 255);
        static readonly Color32 SmokeDark = new Color32(0x2E, 0x33, 0x3D, 255);
        public static readonly TankData.Pal HotPal = new TankData.Pal(0xFFF6CF, 0xFFFFFF, 0xFFC83D, 0xFF6B5E, 0x9A4A10);

        readonly Dictionary<string, Texture2D> tankCache = new Dictionary<string, Texture2D>();
        readonly Dictionary<int, Texture2D> shieldCache = new Dictionary<int, Texture2D>();

        // ==================== 像素画布 ====================
        class Px
        {
            public int W, H; public Color32[] P;
            public Px(int w, int h) { W = w; H = h; P = new Color32[w * h]; }
            public void Set(int x, int y, Color32 c)
            {
                if (x < 0 || y < 0 || x >= W || y >= H) return;
                P[y * W + x] = c;
            }
            public Color32 Get(int x, int y)
            {
                if (x < 0 || y < 0 || x >= W || y >= H) return default;
                return P[y * W + x];
            }
            public void Rect(int x, int y, int w, int h, Color32 c)
            {
                for (int j = y; j < y + h; j++)
                    for (int i = x; i < x + w; i++) Set(i, j, c);
            }
            public void Clear(int x, int y, int w, int h) { Rect(x, y, w, h, default); }
            public Texture2D ToTex(string name, bool repeat = false)
            {
                var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
                var flip = new Color32[W * H];
                for (int y = 0; y < H; y++)
                {
                    int row = (H - 1 - y) * W;
                    int src = y * W;
                    for (int x = 0; x < W; x++) flip[row + x] = P[src + x];
                }
                t.SetPixels32(flip);
                t.Apply(false, false);
                t.filterMode = FilterMode.Point;
                t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                t.name = name;
                return t;
            }
        }

        static Color32 Mix(Color32 a, Color32 b, float t)
        {
            return new Color32(
                (byte)Mathf.RoundToInt(a.r + (b.r - a.r) * t),
                (byte)Mathf.RoundToInt(a.g + (b.g - a.g) * t),
                (byte)Mathf.RoundToInt(a.b + (b.b - a.b) * t),
                (byte)Mathf.RoundToInt(a.a + (b.a - a.a) * t));
        }
        static Color32 A(Color32 c, byte a) { c.a = a; return c; }
        static float Hash(int x, int y, int seed = 17)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695040);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777215f;
        }

        public TankArt(TankData.ThemeDef theme)
        {
            th = theme;
            Ground = BuildGround();
            for (int i = 0; i < 16; i++) Brick[i] = BuildBrick(i);
            Steel = BuildSteel();
            for (int i = 0; i < 3; i++) Water[i] = BuildWater(i);
            Trees = BuildTrees();
            Ice = BuildIce();
            Eagle = BuildEagle(false);
            EagleBroken = BuildEagle(true);
            BulletP = BuildBullet(true);
            BulletE = BuildBullet(false);
            Muzzle = BuildMuzzle();
            Glow = BuildGlow();
            Vignette = BuildVignette();
            Scan = BuildScan();
            for (int i = 0; i < 4; i++) Sparkle[i] = BuildSparkle(i);
            for (int i = 0; i < 6; i++) ExplodeBig[i] = BuildExplosion(48, i / 5f, 100 + i);
            for (int i = 0; i < 4; i++) ExplodeSmall[i] = BuildExplosion(24, i / 3f, 200 + i);
            for (int i = 0; i < 6; i++) Powers[i] = BuildPower((TankData.PowerType)i);
        }

        // ==================== 地面 ====================
        Texture2D BuildGround()
        {
            var c = new Px(TankData.MapPx, TankData.MapPx);
            int mp = TankData.MapPx;
            for (int y = 0; y < mp; y++)
            {
                for (int x = 0; x < mp; x++)
                {
                    int cx = x / TankData.TilePx, cy = y / TankData.TilePx;
                    Color32 col = ((cx + cy) & 1) == 0 ? th.ground : th.groundAlt;
                    int lx = x % TankData.TilePx, ly = y % TankData.TilePx;
                    if (lx == 0 || ly == 0) col = Mix(col, th.gridLine, 0.55f);
                    float h = Hash(x / 2, y / 2, 31);
                    if (h > 0.965f) col = Mix(col, th.speck, 0.75f);
                    else if (h < 0.02f) col = Mix(col, th.gridLine, 0.8f);
                    c.Set(x, y, col);
                }
            }
            // 轻微暗角，中心更亮
            for (int y = 0; y < mp; y++)
                for (int x = 0; x < mp; x++)
                {
                    float dx = (x - mp * 0.5f) / (mp * 0.5f), dy = (y - mp * 0.5f) / (mp * 0.5f);
                    float d = Mathf.Clamp01((dx * dx + dy * dy - 0.55f) / 0.95f);
                    if (d > 0f) c.Set(x, y, Mix(c.Get(x, y), new Color32(4, 8, 16, 255), d * 0.34f));
                }
            return c.ToTex("ground_" + th.nameKey);
        }

        // ==================== 砖块（16 种四分之一掩码） ====================
        void DrawBrickQuarter(Px c, int ox, int oy)
        {
            Color32 dark = th.mortar;
            for (int ly = 0; ly < 16; ly++)
            {
                for (int lx = 0; lx < 16; lx++)
                {
                    int row = ly / 4; // 4 皮砖
                    bool hMortar = (ly % 4) == 0;
                    int off = (row & 1) == 0 ? 0 : 4;
                    bool vMortar = ((lx + off) % 8) == 0;
                    Color32 col;
                    if (hMortar || vMortar) col = dark;
                    else
                    {
                        float n = Hash(lx + ox, ly + oy, 7);
                        col = n > 0.78f ? Mix(th.brick, th.brickLight, 0.35f) : Mix(th.brick, th.brickDark, n * 0.22f);
                        if ((ly % 4) == 1) col = Mix(col, th.brickLight, 0.55f);       // 砖顶高光
                        else if ((ly % 4) == 3) col = Mix(col, th.brickDark, 0.65f);   // 砖底暗面
                    }
                    c.Set(ox + lx, oy + ly, col);
                }
            }
        }

        Texture2D BuildBrick(int mask)
        {
            var c = new Px(32, 32);
            for (int q = 0; q < 4; q++)
            {
                if ((mask & (1 << q)) == 0) continue;
                int qx = (q & 1) * 16, qy = (q >> 1) * 16;
                DrawBrickQuarter(c, qx, qy);
            }
            // 破损边缘：缺口相邻的实心边加暗色描边 + 砖红高光
            for (int q = 0; q < 4; q++)
            {
                if ((mask & (1 << q)) == 0) continue;
                int qx = (q & 1) * 16, qy = (q >> 1) * 16;
                bool up = (q & 2) == 0 ? true : (mask & (1 << (q - 2))) == 0 && qy > 0;
                bool down = (q & 2) != 0 ? true : (mask & (1 << (q + 2))) == 0 && qy + 16 < 32;
                bool left = (q & 1) == 0 ? true : (mask & (1 << (q - 1))) == 0 && qx > 0;
                bool right = (q & 1) != 0 ? true : (mask & (1 << (q + 1))) == 0 && qx + 16 < 32;
                if (up) { for (int i = 0; i < 16; i++) c.Set(qx + i, qy, A(th.mortar, 230)); for (int i = 0; i < 16; i++) c.Set(qx + i, qy + 1, Mix(th.brickLight, White, 0.15f)); }
                if (down) { for (int i = 0; i < 16; i++) c.Set(qx + i, qy + 15, A(th.mortar, 230)); }
                if (left) { for (int i = 0; i < 16; i++) c.Set(qx, qy + i, A(th.mortar, 230)); for (int i = 0; i < 16; i++) c.Set(qx + 1, qy + i, Mix(th.brickLight, White, 0.1f)); }
                if (right) { for (int i = 0; i < 16; i++) c.Set(qx + 15, qy + i, A(th.mortar, 230)); }
            }
            return c.ToTex("brick_" + th.nameKey + "_" + mask);
        }

        // ==================== 钢墙 / 水 / 树 / 冰 ====================
        Texture2D BuildSteel()
        {
            var c = new Px(32, 32);
            for (int plate = 0; plate < 4; plate++)
            {
                int ox = (plate & 1) * 16, oy = (plate >> 1) * 16;
                c.Rect(ox, oy, 16, 16, th.steelDark);
                c.Rect(ox + 1, oy + 1, 14, 14, th.steel);
                c.Rect(ox + 1, oy + 1, 14, 2, th.steelLight);
                c.Rect(ox + 1, oy + 1, 2, 14, Mix(th.steel, th.steelLight, 0.6f));
                c.Rect(ox + 1, oy + 13, 14, 2, th.steelDark);
                c.Rect(ox + 13, oy + 3, 2, 12, Mix(th.steel, th.steelDark, 0.55f));
                // 铆钉
                c.Set(ox + 4, oy + 4, th.steelLight); c.Set(ox + 5, oy + 5, th.steelDark);
                c.Set(ox + 11, oy + 4, th.steelLight); c.Set(ox + 10, oy + 5, th.steelDark);
                c.Set(ox + 4, oy + 11, th.steelLight); c.Set(ox + 5, oy + 10, th.steelDark);
                c.Set(ox + 11, oy + 11, th.steelLight); c.Set(ox + 10, oy + 10, th.steelDark);
                // 中心斜线亮纹
                for (int i = 4; i < 12; i++) c.Set(ox + i, oy + 15 - i, Mix(th.steel, th.steelLight, 0.45f));
            }
            return c.ToTex("steel_" + th.nameKey);
        }

        Texture2D BuildWater(int frame)
        {
            var c = new Px(32, 32);
            c.Rect(0, 0, 32, 32, th.water);
            for (int y = 0; y < 32; y++)
            {
                float phase = Mathf.Sin((y + frame * 3) * 0.55f) * 3.2f;
                for (int x = 0; x < 32; x++)
                {
                    float w1 = Mathf.Sin((x + phase) * 0.42f + y * 0.22f);
                    if (w1 > 0.62f) c.Set(x, y, Mix(th.water, th.waterLight, 0.65f));
                    else if (w1 > 0.38f) c.Set(x, y, Mix(th.water, th.waterLight, 0.3f));
                }
            }
            // 波纹亮斑与浪花
            for (int k = 0; k < 5; k++)
            {
                int sx = (k * 7 + frame * 5 + 3) % 28 + 2;
                int sy = (k * 9 + frame * 4 + 4) % 27 + 2;
                c.Rect(sx, sy, 4, 1, th.waterFoam);
                c.Set(sx + 4, sy + 1, th.waterLight);
            }
            // 四边暗压，水体成块
            for (int i = 0; i < 32; i++)
            {
                c.Set(i, 0, Mix(th.water, th.waterFoam, 0.22f));
                c.Set(i, 31, Mix(th.water, new Color32(0, 0, 0, 255), 0.35f));
                c.Set(0, i, Mix(th.water, new Color32(0, 0, 0, 255), 0.2f));
                c.Set(31, i, Mix(th.water, new Color32(0, 0, 0, 255), 0.2f));
            }
            return c.ToTex("water_" + th.nameKey + "_" + frame);
        }

        Texture2D BuildTrees()
        {
            var c = new Px(32, 32);
            // 三团相互叠压的树冠
            void Blob(int cx, int cy, int r, int seed)
            {
                for (int y = cy - r; y <= cy + r; y++)
                    for (int x = cx - r; x <= cx + r; x++)
                    {
                        int dx = x - cx, dy = y - cy;
                        if (dx * dx + dy * dy > r * r) continue;
                        float n = Hash(x / 2, y / 2, seed);
                        Color32 col = th.tree;
                        if (dx + dy < -r * 0.55f) col = Mix(th.tree, th.treeLight, 0.55f);
                        else if (dx + dy > r * 0.5f) col = Mix(th.tree, th.treeDark, 0.62f);
                        if (n > 0.8f) col = Mix(th.tree, th.treeLight, 0.75f);
                        else if (n < 0.16f) col = Mix(th.tree, th.treeDark, 0.8f);
                        c.Set(x, y, col);
                    }
            }
            Blob(9, 10, 8, 3); Blob(22, 10, 8, 5); Blob(16, 21, 9, 9); Blob(16, 13, 8, 13);
            // 叶隙透明孔，露出下方坦克的轮廓
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    if (Hash(x / 2, y / 2, 41) > 0.952f) c.Set(x, y, default);
                    else if (x == 0 || y == 0 || x == 31 || y == 31) c.Set(x, y, default);
                }
            // 亮叶高光
            for (int k = 0; k < 14; k++)
            {
                int x = (int)(Hash(k, 3, 51) * 26) + 3, y = (int)(Hash(k, 7, 53) * 24) + 3;
                if (c.Get(x, y).a > 0) { c.Set(x, y, th.treeLight); c.Set(x + 1, y, Mix(th.treeLight, White, 0.2f)); }
            }
            return c.ToTex("trees_" + th.nameKey);
        }

        Texture2D BuildIce()
        {
            var c = new Px(32, 32);
            c.Rect(0, 0, 32, 32, th.ice);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float d = x + y;
                    if (d % 13 < 2) c.Set(x, y, Mix(th.ice, th.iceLight, 0.65f));
                    else if ((x * 2 - y + 64) % 17 < 1) c.Set(x, y, Mix(th.ice, th.iceLight, 0.4f));
                }
            // 冰裂纹
            void Crack(int x, int y, int len, int dx, int dy)
            {
                for (int i = 0; i < len; i++)
                {
                    c.Set(x + dx * i, y + dy * i, th.iceCrack);
                    if (i % 3 == 0) c.Set(x + dx * i + dy, y + dy * i + dx, Mix(th.iceCrack, th.iceLight, 0.5f));
                }
            }
            Crack(4, 5, 11, 1, 1); Crack(18, 4, 8, 1, 1); Crack(9, 19, 9, -1, 1); Crack(23, 15, 7, 1, 1);
            // 边缘高光
            for (int i = 0; i < 32; i++) { c.Set(i, 0, Mix(th.ice, th.iceLight, 0.8f)); c.Set(0, i, Mix(th.ice, th.iceLight, 0.8f)); c.Set(i, 31, Mix(th.ice, th.iceCrack, 0.6f)); c.Set(31, i, Mix(th.ice, th.iceCrack, 0.6f)); }
            return c.ToTex("ice_" + th.nameKey);
        }

        // ==================== 基地雄鹰 ====================
        Texture2D BuildEagle(bool broken)
        {
            var c = new Px(32, 32);
            if (broken)
            {
                // 损毁：焦黑基座 + 碎片 + 余烬
                c.Rect(5, 24, 22, 5, new Color32(0x26, 0x25, 0x28, 255));
                c.Rect(7, 22, 18, 3, new Color32(0x45, 0x41, 0x3E, 255));
                for (int k = 0; k < 9; k++)
                {
                    int x = 5 + (int)(Hash(k, 2, 91) * 20), y = 15 + (int)(Hash(k, 5, 93) * 10);
                    int w = 2 + (int)(Hash(k, 8, 95) * 3);
                    c.Rect(x, y, w, 2, k % 3 == 0 ? th.baseDark : new Color32(0x6A, 0x64, 0x5E, 255));
                    if (k % 4 == 0) c.Set(x, y, FireOrange);
                }
                c.Rect(13, 10, 6, 5, new Color32(0x4A, 0x45, 0x42, 255));
                c.Rect(15, 8, 2, 3, th.baseGold);
                c.Set(10, 12, FireOrange); c.Set(21, 11, FireRed); c.Set(24, 18, FireOrange);
                return c.ToTex("eagle_broken_" + th.nameKey);
            }
            // 基座
            c.Rect(4, 25, 24, 5, th.baseDark);
            c.Rect(5, 24, 22, 2, th.baseGold);
            c.Rect(6, 28, 20, 1, new Color32(0, 0, 0, 60));
            // 盾形胸甲
            for (int y = 8; y <= 25; y++)
            {
                int half = y < 12 ? 7 : (y < 22 ? 9 : Mathf.Max(2, 9 - (y - 21) * 2));
                for (int x = 16 - half; x <= 15 + half; x++)
                    c.Set(x, y, (x == 16 - half || x == 15 + half || y == 8 || y == 25) ? th.baseDark : th.baseGold);
            }
            // 双翼（对称阶梯）
            for (int y = 7; y <= 19; y++)
            {
                int span = y <= 10 ? 4 + (y - 7) * 2 : (y <= 15 ? 10 + (y - 10) : 15 - (y - 15) * 2);
                for (int k = 2; k <= span; k++)
                {
                    Color32 col = ((y + k) % 3 == 0) ? th.baseLight : th.baseGold;
                    if (k == span) col = th.baseDark;
                    c.Set(16 - k, y, col);
                    c.Set(15 + k, y, col);
                }
            }
            // 头 / 喙 / 尾
            c.Rect(13, 5, 6, 6, th.baseGold);
            c.Rect(14, 4, 4, 2, th.baseLight);
            c.Rect(10, 7, 4, 2, th.baseLight);
            c.Set(9, 8, FireOrange);
            c.Set(14, 6, th.baseDark); c.Set(17, 6, th.baseDark);
            c.Rect(14, 21, 4, 4, th.baseLight);
            c.Rect(13, 24, 6, 2, th.baseGold);
            // 高光与描边
            c.Rect(12, 9, 1, 10, Mix(th.baseLight, White, 0.4f));
            c.Rect(19, 9, 1, 10, Mix(th.baseGold, th.baseDark, 0.4f));
            c.Rect(15, 13, 2, 5, th.baseLight);
            return c.ToTex("eagle_" + th.nameKey);
        }

        // ==================== 子弹 / 炮口焰 / 护盾 ====================
        Texture2D BuildBullet(bool player)
        {
            var c = new Px(8, 8);
            Color32 core = player ? FireWhite : new Color32(0xFF, 0xF0, 0xE0, 255);
            Color32 mid = player ? FireYellow : new Color32(0xFF, 0x9A, 0x6A, 255);
            Color32 edge = player ? FireOrange : FireRed;
            c.Rect(3, 0, 2, 8, edge);
            c.Rect(2, 1, 4, 6, mid);
            c.Rect(3, 1, 2, 5, core);
            c.Set(3, 0, mid); c.Set(4, 0, mid);
            c.Set(3, 6, mid); c.Set(4, 6, mid);
            c.Set(4, 1, White);
            return c.ToTex(player ? "bullet_p" : "bullet_e");
        }

        Texture2D BuildMuzzle()
        {
            var c = new Px(16, 16);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    int dx = Mathf.Abs(x - 8), dy = Mathf.Abs(y - 8);
                    if (dx + dy <= 8 && dx <= 2 || dy <= 2 && dx + dy <= 8)
                        c.Set(x, y, dx + dy < 3 ? White : (dx + dy < 6 ? FireYellow : FireOrange));
                }
            c.Rect(7, 7, 2, 2, White);
            return c.ToTex("muzzle");
        }

        public Texture2D ShieldFor(int rad)
        {
            if (shieldCache.TryGetValue(rad, out var t)) return t;
            int sz = rad * 2 + 8;
            var c = new Px(sz, sz);
            float cx = sz * 0.5f, cy = sz * 0.5f;
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    float ang = Mathf.Atan2(y - cy, x - cx);
                    if (d > rad - 2.2f && d < rad)
                    {
                        float seg = Mathf.Sin(ang * 6f);
                        if (seg > -0.25f) c.Set(x, y, seg > 0.55f ? new Color32(255, 255, 255, 235) : new Color32(0x7F, 0xEA, 0xFF, 205));
                    }
                    else if (d > rad && d < rad + 1.6f) c.Set(x, y, new Color32(0x4F, 0xC8, 0xF0, 70));
                    else if (d < rad - 3f && d > rad - 4.2f && Hash(x, y, 61) > 0.55f) c.Set(x, y, new Color32(0x9F, 0xF2, 0xFF, 90));
                }
            t = c.ToTex("shield_" + rad);
            shieldCache[rad] = t;
            return t;
        }

        // ==================== 光晕 / 暗角 / 扫描线 / 星屑 ====================
        Texture2D BuildGlow()
        {
            int n = 64;
            var c = new Px(n, n);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    byte a = (byte)Mathf.RoundToInt(d * d * 255f);
                    c.Set(x, y, new Color32(255, 255, 255, a));
                }
            return c.ToTex("glow");
        }

        Texture2D BuildVignette()
        {
            int n = 64;
            var c = new Px(n, n);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((d - 0.62f) / 0.62f);
                    c.Set(x, y, new Color32(2, 5, 12, (byte)Mathf.RoundToInt(a * a * 150f)));
                }
            return c.ToTex("vignette");
        }

        Texture2D BuildScan()
        {
            var c = new Px(4, 4);
            c.Rect(0, 0, 4, 1, new Color32(0, 0, 0, 0));
            c.Rect(0, 1, 4, 1, new Color32(0, 0, 0, 34));
            c.Rect(0, 2, 4, 1, new Color32(0, 0, 0, 0));
            c.Rect(0, 3, 4, 1, new Color32(0, 0, 0, 16));
            return c.ToTex("scan", true);
        }

        Texture2D BuildSparkle(int frame)
        {
            var c = new Px(32, 32);
            float cx = 16, cy = 16;
            // 中心亮核
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float d = Mathf.Sqrt((x - cx + 0.5f) * (x - cx + 0.5f) + (y - cy + 0.5f) * (y - cy + 0.5f));
                    if (d < 3f) c.Set(x, y, new Color32(255, 255, 255, 220));
                    else if (d < 6f) c.Set(x, y, new Color32(0x8F, 0xEA, 0xFF, (byte)(120 - d * 12)));
                }
            for (int k = 0; k < 4; k++)
            {
                float ang = frame * Mathf.PI * 0.25f + k * Mathf.PI * 0.5f;
                float rad = 9f + (k % 2) * 2f - frame * 1.5f;
                int sx = (int)(cx + Mathf.Cos(ang) * rad), sy = (int)(cy + Mathf.Sin(ang) * rad);
                c.Rect(sx - 1, sy, 3, 1, White); c.Rect(sx, sy - 1, 1, 3, White);
                c.Set(sx - 2, sy, new Color32(0x8F, 0xEA, 0xFF, 200)); c.Set(sx + 2, sy, new Color32(0x8F, 0xEA, 0xFF, 200));
                c.Set(sx, sy - 2, new Color32(0x8F, 0xEA, 0xFF, 200)); c.Set(sx, sy + 2, new Color32(0x8F, 0xEA, 0xFF, 200));
            }
            return c.ToTex("sparkle_" + frame);
        }

        // ==================== 爆炸帧 ====================
        Texture2D BuildExplosion(int size, float t, int seed)
        {
            var c = new Px(size, size);
            float cx = size * 0.5f, cy = size * 0.5f;
            float R = size * 0.48f;
            for (int y = 0; y < size; y += (size > 32 ? 1 : 1))
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    int bucket = Mathf.FloorToInt((ang + Mathf.PI) * 5f) + seed;
                    float n = Hash(bucket, seed, 79);
                    float outer = R * (0.38f + 0.68f * Mathf.Min(1f, t * 1.55f)) * (0.78f + n * 0.32f);
                    if (d > outer) continue;
                    float rel = d / Mathf.Max(0.001f, outer);
                    Color32 col;
                    if (t < 0.45f)
                    {
                        col = rel < 0.3f ? FireWhite : rel < 0.55f ? FireYellow : rel < 0.8f ? FireOrange : FireRed;
                    }
                    else if (t < 0.75f)
                    {
                        float core = 0.24f * (1f - (t - 0.45f) * 2f);
                        col = rel < core ? FireYellow : rel < 0.55f ? FireOrange : rel < 0.82f ? FireRed : Smoke;
                        if (Hash(x / 2, y / 2, seed + 3) > 0.86f) col = SmokeDark;
                    }
                    else
                    {
                        col = rel < 0.35f ? SmokeDark : rel < 0.72f ? Smoke : (Hash(x / 2, y / 2, seed) > 0.72f ? FireOrange : SmokeDark);
                        byte fade = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01((1f - t) * 3.2f + 0.25f));
                        col.a = fade;
                    }
                    if (t < 0.2f && rel > 0.86f && Hash(x / 2, y / 2, seed + 5) < 0.55f) continue; // 火球边缘碎口
                    c.Set(x, y, col);
                }
            return c.ToTex("explode_" + size + "_" + seed);
        }

        // ==================== 道具卡片 ====================
        Texture2D BuildPower(TankData.PowerType type)
        {
            var c = new Px(32, 32);
            Color32 accent = TankData.Powers[(int)type].color;
            // 深色圆角卡片 + 动态色描边
            for (int y = 2; y <= 29; y++)
                for (int x = 2; x <= 29; x++)
                {
                    bool corner = (x <= 6 && y <= 6 && (6 - x) + (6 - y) > 4) || (x >= 25 && y <= 6 && (x - 25) + (6 - y) > 4)
                               || (x <= 6 && y >= 25 && (6 - x) + (y - 25) > 4) || (x >= 25 && y >= 25 && (x - 25) + (y - 25) > 4);
                    if (corner) continue;
                    bool border = x <= 3 || x >= 28 || y <= 3 || y >= 28;
                    c.Set(x, y, border ? accent : new Color32(0x0D, 0x15, 0x26, 245));
                }
            // 卡片内部高光边
            for (int i = 5; i < 27; i++) { c.Set(i, 5, Mix(accent, White, 0.55f)); c.Set(5, i, Mix(accent, White, 0.55f)); }
            Color32 main = accent, hi = Mix(accent, White, 0.65f), dk = Mix(accent, new Color32(0, 0, 0, 255), 0.45f);
            switch (type)
            {
                case TankData.PowerType.Star:
                    for (int y = 7; y <= 25; y++)
                        for (int x = 7; x <= 25; x++)
                        {
                            float dx = x - 16f, dy = y - 15.5f;
                            float ang = Mathf.Atan2(dy, dx) - Mathf.PI * 0.5f;
                            float r = Mathf.Sqrt(dx * dx + dy * dy);
                            float k = Mathf.Cos(ang * 5f);
                            float edge2 = 9.5f * (0.42f + 0.58f * k);
                            if (r <= edge2) c.Set(x, y, dx + dy < -2f ? hi : main);
                        }
                    c.Rect(14, 13, 4, 4, FireWhite);
                    break;
                case TankData.PowerType.Helmet:
                    for (int y = 9; y <= 21; y++)
                        for (int x = 9; x <= 23; x++)
                        {
                            float dx = (x - 16f) / 7.2f, dy = (y - 19f) / 9.2f;
                            if (y <= 19 && dx * dx + dy * dy <= 1f) c.Set(x, y, (dx < -0.15f && dy < -0.25f) ? hi : main);
                        }
                    c.Rect(8, 19, 16, 3, main);
                    c.Rect(9, 22, 14, 2, dk);
                    c.Rect(11, 16, 10, 3, new Color32(0x0D, 0x15, 0x26, 240));
                    c.Rect(13, 15, 4, 1, hi);
                    break;
                case TankData.PowerType.Clock:
                    for (int y = 8; y <= 24; y++)
                        for (int x = 8; x <= 24; x++)
                        {
                            float d = Mathf.Sqrt((x - 16.5f) * (x - 16.5f) + (y - 16f) * (y - 16f));
                            if (d <= 8.2f && d >= 6.4f) c.Set(x, y, main);
                            else if (d < 6.4f) c.Set(x, y, new Color32(0x0D, 0x15, 0x26, 240));
                            if (d < 2f) c.Set(x, y, hi);
                        }
                    c.Rect(16, 10, 2, 6, hi); c.Rect(16, 16, 5, 2, hi);
                    c.Set(14, 24, main); c.Set(18, 24, main); c.Rect(15, 25, 3, 1, dk);
                    break;
                case TankData.PowerType.Shovel:
                    c.Rect(15, 7, 3, 11, main);
                    c.Rect(14, 7, 1, 10, hi);
                    c.Rect(11, 6, 11, 3, main);
                    c.Rect(11, 6, 11, 1, hi);
                    for (int y = 17; y <= 26; y++)
                    {
                        int half = y > 22 ? Mathf.Max(1, 7 - (y - 22) * 3) : 5 + (y - 17) / 2;
                        for (int x = 16 - half; x <= 16 + half; x++) c.Set(x, y, x < 16 - half + 2 ? hi : (x > 16 + half - 2 ? dk : main));
                    }
                    break;
                case TankData.PowerType.Grenade:
                    for (int y = 11; y <= 25; y++)
                        for (int x = 8; x <= 24; x++)
                        {
                            float dx = (x - 16f) / 7.2f, dy = (y - 18f) / 7.4f;
                            if (dx * dx + dy * dy <= 1f) c.Set(x, y, (dx + dy < -0.45f) ? hi : main);
                        }
                    for (int y = 6; y <= 11; y++) { c.Set(16, y, main); c.Set(17, y, main); c.Set(16, y, hi); }
                    c.Rect(13, 11, 6, 2, dk);
                    c.Rect(18, 6, 4, 1, hi); c.Set(22, 7, FireYellow);
                    break;
                case TankData.PowerType.Tank:
                    c.Rect(8, 10, 5, 14, main); c.Rect(19, 10, 5, 14, main);
                    for (int i = 0; i < 3; i++) { c.Rect(8, 12 + i * 4, 5, 2, hi); c.Rect(19, 12 + i * 4, 5, 2, hi); }
                    c.Rect(11, 13, 10, 9, main); c.Rect(12, 14, 8, 2, hi);
                    c.Rect(13, 10, 6, 5, main); c.Rect(14, 11, 4, 2, hi);
                    c.Rect(15, 6, 3, 6, main); c.Rect(15, 6, 1, 6, hi);
                    c.Rect(12, 20, 8, 1, dk);
                    break;
            }
            return c.ToTex("power_" + type + "_" + th.nameKey);
        }

        // ==================== 坦克（32x32，四方向 + 履带 2 帧） ====================
        public Texture2D Tank(TankData.TankKind kind, int hp, TankData.Dir dir, int frame, bool flash)
        {
            string key = (int)kind + "_" + hp + "_" + (int)dir + "_" + frame + (flash ? "f" : "");
            if (tankCache.TryGetValue(key, out var cached)) return cached;
            TankData.Pal pal;
            bool player = false;
            switch (kind)
            {
                case TankData.TankKind.Player1: pal = TankData.P1; player = true; break;
                case TankData.TankKind.Player2: pal = TankData.P2; player = true; break;
                case TankData.TankKind.Fast: pal = TankData.EnemyFast; break;
                case TankData.TankKind.Power: pal = TankData.EnemyPower; break;
                case TankData.TankKind.Armor: pal = TankData.ArmorHp[Mathf.Clamp(hp, 1, 4) - 1]; break;
                default: pal = TankData.EnemyBasic; break;
            }
            if (flash) pal = HotPal;

            var c = new Px(32, 32);
            int d = (int)dir;
            void Put(int u, int v, Color32 col)
            {
                int x, y;
                switch (d)
                {
                    case 0: x = u; y = v; break;
                    case 1: x = 31 - v; y = u; break;
                    case 2: x = 31 - u; y = 31 - v; break;
                    default: x = v; y = 31 - u; break;
                }
                c.Set(x, y, col);
            }
            void R(int u, int v, int w, int h, Color32 col)
            {
                for (int j = v; j < v + h; j++)
                    for (int i = u; i < u + w; i++) Put(i, j, col);
            }
            Color32 treadBase = Mix(th.steelDark, new Color32(20, 24, 34, 255), 0.45f);
            Color32 treadLug = Mix(th.steel, th.steelLight, 0.35f);
            Color32 treadDark = new Color32(22, 26, 36, 255);

            // ---- 履带（随帧滚动） ----
            bool fat = kind == TankData.TankKind.Armor || kind == TankData.TankKind.Power;
            int tw = fat ? 8 : 7;
            int lx = fat ? 1 : 3, rx = fat ? 23 : 22;
            R(lx, 3, tw, 27, treadDark);
            R(rx, 3, tw, 27, treadDark);
            R(lx + 1, 4, tw - 2, 25, treadBase);
            R(rx + 1, 4, tw - 2, 25, treadBase);
            for (int i = 0; i < 6; i++)
            {
                int ty = 5 + i * 4 + (frame == 1 ? 2 : 0);
                if (ty > 26) continue;
                R(lx + 1, ty, tw - 2, 2, treadLug);
                R(rx + 1, ty, tw - 2, 2, treadLug);
                if (frame == 0 && ty + 2 < 28) { R(lx + 1, ty + 2, tw - 2, 1, Mix(treadBase, treadDark, 0.5f)); R(rx + 1, ty + 2, tw - 2, 1, Mix(treadBase, treadDark, 0.5f)); }
            }
            // 履带高光边
            R(lx + 1, 4, 1, 25, Mix(treadLug, White, 0.2f));
            R(rx + 1, 4, 1, 25, Mix(treadLug, White, 0.2f));
            // 圆角履带端
            Put(lx, 3, default); Put(lx + tw - 1, 3, default); Put(lx, 29, default); Put(lx + tw - 1, 29, default);
            Put(rx, 3, default); Put(rx + tw - 1, 3, default); Put(rx, 29, default); Put(rx + tw - 1, 29, default);

            // ---- 车体 ----
            int hx = fat ? 8 : 8, hw = fat ? 16 : 16;
            R(hx, 8, hw, 19, pal.dark);            // 外轮廓
            R(hx + 1, 9, hw - 2, 17, pal.body);
            R(hx + 1, 9, hw - 2, 1, pal.light);    // 顶部高光
            R(hx + 1, 9, 1, 17, pal.light);
            R(hx + 1, 25, hw - 2, 1, pal.shade);   // 底部暗面
            R(hx + hw - 2, 9, 1, 17, pal.shade);
            // 圆角
            Put(hx, 8, default); Put(hx + hw - 1, 8, default); Put(hx, 26, default); Put(hx + hw - 1, 26, default);
            // 前装甲板
            R(hx + 2, 11, hw - 4, 3, pal.shade);
            R(hx + 2, 11, hw - 4, 1, pal.light);
            R(hx + 2, 13, hw - 4, 1, pal.dark);
            // 中央舱盖区
            R(hx + 4, 16, hw - 8, 8, pal.shade);
            R(hx + 4, 16, hw - 8, 1, pal.dark);
            R(hx + 4, 16, 1, 8, pal.dark);
            R(hx + 4, 23, hw - 8, 1, Mix(pal.shade, pal.dark, 0.4f));
            // 徽记
            if (player)
            {
                R(15, 19, 2, 2, pal.accent);
                R(14, 18, 4, 1, pal.accent);
                R(13, 21, 6, 1, pal.accent);
                R(15, 17, 2, 1, pal.accent);
            }
            else
            {
                R(13, 19, 6, 1, pal.accent);
                R(15, 17, 2, 5, pal.accent);
            }
            // 类型细节
            if (kind == TankData.TankKind.Fast)
            {
                R(hx + 2, 15, 1, 9, pal.accent);
                R(hx + hw - 3, 15, 1, 9, pal.accent);
            }
            else if (kind == TankData.TankKind.Power)
            {
                R(10, 15, 2, 10, pal.light);
                R(20, 15, 2, 10, pal.light);
                R(11, 13, 10, 1, pal.accent);
            }
            else if (kind == TankData.TankKind.Armor)
            {
                R(10, 15, 1, 9, pal.accent);
                R(21, 15, 1, 9, pal.accent);
                R(9, 11, 1, 4, pal.light);
                R(22, 11, 1, 4, pal.light);
                R(13, 22, 6, 2, pal.accent);
            }

            // ---- 炮塔 ----
            for (int y = 8; y <= 23; y++)
                for (int x = 8; x <= 23; x++)
                {
                    float dx = x - 15.5f, dy = y - 15.5f;
                    float d2 = dx * dx + dy * dy;
                    if (d2 <= 42f) Put(x, y, pal.dark);
                    if (d2 <= 33f) Put(x, y, pal.body);
                }
            for (int y = 9; y <= 22; y++)
                for (int x = 9; x <= 22; x++)
                {
                    float dx = x - 15.5f, dy = y - 15.5f;
                    float d2 = dx * dx + dy * dy;
                    if (d2 <= 33f && dx + dy < -4.2f) Put(x, y, pal.light);
                    else if (d2 <= 33f && dx + dy > 5.2f) Put(x, y, pal.shade);
                }
            R(14, 14, 4, 4, pal.shade);
            R(15, 15, 2, 2, pal.accent);

            // ---- 炮管 ----
            int barrelLen = kind == TankData.TankKind.Power ? 12 : 10;
            R(14, 1, 4, barrelLen, Mix(pal.body, pal.light, 0.5f));
            R(14, 1, 1, barrelLen, pal.light);
            R(18, 1, 1, barrelLen, pal.dark);
            R(13, 1, 1, barrelLen, pal.dark);
            // 炮口
            R(12, 0, 8, 3, pal.dark);
            R(13, 0, 6, 2, pal.accent);
            R(14, 2, 4, 1, pal.light);
            // 玩家炮管根部装饰环
            if (player) R(13, barrelLen - 2, 6, 1, pal.dark);

            var tex = c.ToTex("tank_" + key);
            tankCache[key] = tex;
            return tex;
        }
    }
}

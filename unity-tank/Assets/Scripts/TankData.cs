using UnityEngine;

namespace Marszm80.SteelVanguard
{
    /// <summary>《钢铁防线》核心数据：棋盘常量、6 张手工关卡、6 套战场主题调色板、敌军/道具/难度定义。</summary>
    public static class TankData
    {
        public const int Grid = 13;             // 13 x 13 格
        public const int TilePx = 32;           // 每格 32 像素（逻辑美术像素）
        public const int MapPx = Grid * TilePx; // 416 x 416

        public const float TankHalf = 0.40f;    // 坦克半宽（格单位，占 0.8 格）
        public const float BulletHalf = 0.085f;
        public const float PlayerSpeed = 3.15f; // 格/秒
        public const float PlayerBulletSpeed = 8.2f;
        public const float EnemyBulletSpeed = 5.4f;
        public const float SnapSpeed = 6.0f;    // 转向对齐辅助速度
        public const float BaseX = 6.5f, BaseY = 12.5f;

        public const int EnemiesPerStage = 18;
        public const int MaxActiveEnemies = 4;
        public const int PlayerLives = 3;

        public const int BaseCellX = 6, BaseCellY = 12;
        public static readonly int[][] EnemySpawns = { new[] { 0, 0 }, new[] { 6, 0 }, new[] { 12, 0 } };
        public static readonly float[][] PlayerSpawns = { new[] { 4.5f, 12.5f }, new[] { 8.5f, 12.5f } };
        // 基地砖墙（铲子道具替换为钢墙）相对坐标
        public static readonly int[][] FortCells = { new[] { 5, 11 }, new[] { 6, 11 }, new[] { 7, 11 }, new[] { 5, 12 }, new[] { 7, 12 } };

        public enum TileType : byte { Empty = 0, Brick = 1, Steel = 2, Water = 3, Trees = 4, Ice = 5, Base = 6 }
        public enum Dir { Up = 0, Right = 1, Down = 2, Left = 3 }
        public static readonly int[] Dx = { 0, 1, 0, -1 };
        public static readonly int[] Dy = { -1, 0, 1, 0 };
        public static readonly float[] DirX = { 0f, 1f, 0f, -1f };
        public static readonly float[] DirY = { -1f, 0f, 1f, 0f };
        public static Dir Opposite(Dir d) => (Dir)(((int)d + 2) & 3);

        public enum TankKind { Player1 = 0, Player2 = 1, Basic = 2, Fast = 3, Power = 4, Armor = 5 }
        public enum PowerType { Star = 0, Helmet = 1, Clock = 2, Shovel = 3, Grenade = 4, Tank = 5 }
        public enum Phase { Menu, Intro, Playing, Clear, GameOver }

        public static Color32 C(uint rgb, byte a = 255)
        {
            return new Color32((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF), a);
        }

        public struct Pal
        {
            public Color32 body, light, shade, accent, dark;
            public Pal(uint body, uint light, uint shade, uint accent, uint dark)
            {
                this.body = C(body); this.light = C(light); this.shade = C(shade); this.accent = C(accent); this.dark = C(dark);
            }
        }

        public class ThemeDef
        {
            public string nameKey;
            public Color32 ground, groundAlt, gridLine, speck;
            public Color32 brick, brickLight, brickDark, mortar;
            public Color32 steel, steelLight, steelDark;
            public Color32 water, waterLight, waterFoam;
            public Color32 tree, treeLight, treeDark;
            public Color32 ice, iceLight, iceCrack;
            public Color32 baseGold, baseLight, baseDark;
            public Color32 haze; // UI 主题点缀色
        }

        public class StageDef { public string nameKey; public string[] rows; public int theme; }

        // ==================== 全局阵营调色板 ====================
        public static readonly Pal P1 = new Pal(0xFFB52E, 0xFFE38A, 0xC27516, 0xFFF6D8, 0x5A3210);
        public static readonly Pal P2 = new Pal(0x35CFFF, 0xA9EEFF, 0x1B7FB8, 0xEEFBFF, 0x0C3B5C);
        public static readonly Pal EnemyBasic = new Pal(0xB9C6DA, 0xF2F8FF, 0x6C7B94, 0xFF6B5E, 0x2C3546);
        public static readonly Pal EnemyFast = new Pal(0xB96BFF, 0xE7C6FF, 0x7036B0, 0xFFE46B, 0x33174F);
        public static readonly Pal EnemyPower = new Pal(0xFF5470, 0xFFA8B8, 0xA6203C, 0xFFF3CF, 0x4A0D1D);
        public static readonly Pal[] ArmorHp =
        {
            new Pal(0x8CF06B, 0xD8FFC6, 0x3F9E2E, 0xFFF3CF, 0x1C4A18), // 1 HP (red-hot rage)
            new Pal(0xFF9A3D, 0xFFD0A0, 0xB25A14, 0xFFF3CF, 0x552808), // 2 HP
            new Pal(0xF3E35B, 0xFFF6B8, 0xA8962A, 0xFFF3CF, 0x4C4212), // 3 HP
            new Pal(0x7CE05A, 0xD2FFC2, 0x35912A, 0xFFF3CF, 0x173F14), // 4 HP
        };

        // ==================== 6 套战场主题 ====================
        public static readonly ThemeDef[] Themes =
        {
            new ThemeDef
            {
                nameKey = "map_0",
                ground = C(0x223A2C), groundAlt = C(0x274430), gridLine = C(0x1A2E23), speck = C(0x35583F),
                brick = C(0xC8632B), brickLight = C(0xF0A15A), brickDark = C(0x7E3A1C), mortar = C(0x3A2116),
                steel = C(0x93A2BC), steelLight = C(0xE6F0FF), steelDark = C(0x475672),
                water = C(0x1E5F9E), waterLight = C(0x58B7E8), waterFoam = C(0xD6F4FF),
                tree = C(0x1F6B3A), treeLight = C(0x52B862), treeDark = C(0x0E3C23),
                ice = C(0xBFE9F7), iceLight = C(0xF2FBFF), iceCrack = C(0x7FC4E0),
                baseGold = C(0xFFC83D), baseLight = C(0xFFF0A8), baseDark = C(0x9A6414), haze = C(0xFFB52E)
            },
            new ThemeDef
            {
                nameKey = "map_1",
                ground = C(0x6E522F), groundAlt = C(0x7A5C36), gridLine = C(0x5C4427), speck = C(0x8D6E44),
                brick = C(0xD07A3A), brickLight = C(0xF6B77C), brickDark = C(0x7C3E1D), mortar = C(0x3C2110),
                steel = C(0xA8A292), steelLight = C(0xF2EDDF), steelDark = C(0x565143),
                water = C(0x1F6E86), waterLight = C(0x62C4D4), waterFoam = C(0xE2FBFF),
                tree = C(0x3C6B2E), treeLight = C(0x83B85C), treeDark = C(0x1E3D18),
                ice = C(0xD7E6EA), iceLight = C(0xF7FDFF), iceCrack = C(0x9ABAC4),
                baseGold = C(0xFFD257), baseLight = C(0xFFF3C0), baseDark = C(0xA0691E), haze = C(0xFFBE4C)
            },
            new ThemeDef
            {
                nameKey = "map_2",
                ground = C(0x9DB8D0), groundAlt = C(0xABC6DC), gridLine = C(0x8AA5BF), speck = C(0xD7EAF8),
                brick = C(0xA85C4A), brickLight = C(0xE2A391), brickDark = C(0x5E2E25), mortar = C(0x2F1511),
                steel = C(0x8698B2), steelLight = C(0xEAF4FF), steelDark = C(0x41526B),
                water = C(0x2E6FA3), waterLight = C(0x7ACDF2), waterFoam = C(0xF2FCFF),
                tree = C(0x2E6B4C), treeLight = C(0x74BE93), treeDark = C(0x123826),
                ice = C(0xD9F3FF), iceLight = C(0xFFFFFF), iceCrack = C(0x86C6E4),
                baseGold = C(0xFFC83D), baseLight = C(0xFFF3C4), baseDark = C(0x8E5E16), haze = C(0x7FD8FF)
            },
            new ThemeDef
            {
                nameKey = "map_3",
                ground = C(0x131A2E), groundAlt = C(0x18223A), gridLine = C(0x0E1527), speck = C(0x28365E),
                brick = C(0xB23C8F), brickLight = C(0xFF8AD0), brickDark = C(0x5A1B48), mortar = C(0x2A0E23),
                steel = C(0x7D8BB5), steelLight = C(0xE2ECFF), steelDark = C(0x39446A),
                water = C(0x163E7A), waterLight = C(0x3BA6FF), waterFoam = C(0xB3F2FF),
                tree = C(0x1D5A6E), treeLight = C(0x45CDD0), treeDark = C(0x0C2C39),
                ice = C(0xBDEBFF), iceLight = C(0xF0FCFF), iceCrack = C(0x69B7E8),
                baseGold = C(0xFFD257), baseLight = C(0xFFF3C0), baseDark = C(0x8C5C12), haze = C(0xFF6BD0)
            },
            new ThemeDef
            {
                nameKey = "map_4",
                ground = C(0x2B2825), groundAlt = C(0x342F2A), gridLine = C(0x201D1A), speck = C(0x4A4137),
                brick = C(0xC25A2E), brickLight = C(0xF29E66), brickDark = C(0x6B2C15), mortar = C(0x2E140A),
                steel = C(0x8F8A86), steelLight = C(0xEAE3DC), steelDark = C(0x46413D),
                water = C(0x2F6F78), waterLight = C(0x72D8D2), waterFoam = C(0xE6FFFF),
                tree = C(0x4B5A2C), treeLight = C(0x93AE58), treeDark = C(0x232C15),
                ice = C(0xC7DFE6), iceLight = C(0xF4FDFF), iceCrack = C(0x86B2BE),
                baseGold = C(0xFFC83D), baseLight = C(0xFFF1B8), baseDark = C(0x8E5C14), haze = C(0xFF9A3D)
            },
            new ThemeDef
            {
                nameKey = "map_5",
                ground = C(0x1A2D43), groundAlt = C(0x20374F), gridLine = C(0x142335), speck = C(0x315577),
                brick = C(0x7A5CC4), brickLight = C(0xCBB7FF), brickDark = C(0x3B2A6B), mortar = C(0x1C1336),
                steel = C(0x8797B8), steelLight = C(0xE2EDFF), steelDark = C(0x3D4A69),
                water = C(0x1B4C7C), waterLight = C(0x4CB2F0), waterFoam = C(0xD0F6FF),
                tree = C(0x2B5D4B), treeLight = C(0x62CBA2), treeDark = C(0x113024),
                ice = C(0xA7E2F2), iceLight = C(0xE8FCFF), iceCrack = C(0x5FB6D6),
                baseGold = C(0xFFD257), baseLight = C(0xFFF3C0), baseDark = C(0x8C5C12), haze = C(0x5CEFB4)
            }
        };

        // ==================== 6 张手工关卡（13x13，字符：. 空 B 砖 S 钢 W 水 T 树 I 冰） ====================
        public static readonly StageDef[] Stages =
        {
            new StageDef { nameKey = "map_0", theme = 0, rows = new[]
            {
                ".............",
                "..B.B.B.B.B..",
                "..B.B.B.B.B..",
                "..B.B...B.B..",
                "..B.......B..",
                "..BBB.S.BBB..",
                "..B.......B..",
                "..B.BB.BB.B..",
                "..B.BB.BB.B..",
                "..B.......B..",
                ".............",
                ".....BBB.....",
                ".....BEB.....",
            }},
            new StageDef { nameKey = "map_1", theme = 1, rows = new[]
            {
                ".............",
                ".S..S...S..S.",
                ".S..S...S..S.",
                ".............",
                "..BBB.W.BBB..",
                "..BBB.W.BBB..",
                "......W......",
                "..S.......S..",
                "..S..BBB..S..",
                ".....BBB.....",
                ".............",
                "..B.B...B.B..",
                ".............",
            }},
            new StageDef { nameKey = "map_2", theme = 2, rows = new[]
            {
                ".............",
                "..II.....II..",
                "..II..T..II..",
                "....TTTTT....",
                ".BB.......BB.",
                ".BB.S...S.BB.",
                "....TTTTT....",
                "..II.....II..",
                "..II.BBB.II..",
                ".....BBB.....",
                "..T.......T..",
                "..B.B...B.B..",
                ".............",
            }},
            new StageDef { nameKey = "map_3", theme = 3, rows = new[]
            {
                ".............",
                ".WW..S.S..WW.",
                ".WW..S.S..WW.",
                ".WW.......WW.",
                ".....BBB.....",
                ".SBB.B.B.BBS.",
                ".SBB.B.B.BBS.",
                ".....BBB.....",
                ".WW.......WW.",
                ".WW..S.S..WW.",
                ".WW..S.S..WW.",
                "..B.B...B.B..",
                ".............",
            }},
            new StageDef { nameKey = "map_4", theme = 4, rows = new[]
            {
                ".............",
                ".S.S.S.S.S.S.",
                ".S.S.S.S.S.S.",
                ".............",
                "..BBBBBBBBB..",
                "..B.......B..",
                "..B.S.B.S.B..",
                "..B...B...B..",
                "..B.S.B.S.B..",
                "..B.......B..",
                "..BBBB.BBBB..",
                "..B.B...B.B..",
                ".............",
            }},
            new StageDef { nameKey = "map_5", theme = 5, rows = new[]
            {
                ".............",
                "..T..III..T..",
                "..T..III..T..",
                "..T.......T..",
                ".BBB.S.S.BBB.",
                ".....B.B.....",
                ".WW..B.B..WW.",
                ".WW.......WW.",
                ".BBB.S.S.BBB.",
                "..........T..",
                "..II..T..II..",
                "..B.B...B.B..",
                ".............",
            }},
        };

        // ==================== 敌军 / 道具 / 难度 ====================
        public struct EnemyStat
        {
            public TankKind kind; public float speed, fireCd, bulletSpeed, score; public int hp;
        }
        public static readonly EnemyStat[] EnemyStats =
        {
            new EnemyStat { kind = TankKind.Basic, speed = 1.38f, fireCd = 1.35f, bulletSpeed = 5.6f, score = 100, hp = 1 },
            new EnemyStat { kind = TankKind.Fast, speed = 2.42f, fireCd = 1.65f, bulletSpeed = 6.1f, score = 200, hp = 1 },
            new EnemyStat { kind = TankKind.Power, speed = 1.58f, fireCd = 0.78f, bulletSpeed = 7.8f, score = 300, hp = 1 },
            new EnemyStat { kind = TankKind.Armor, speed = 1.26f, fireCd = 1.18f, bulletSpeed = 5.9f, score = 400, hp = 4 },
        };
        public static EnemyStat StatOf(TankKind k)
        {
            if (k == TankKind.Basic) return EnemyStats[0];
            if (k == TankKind.Fast) return EnemyStats[1];
            if (k == TankKind.Power) return EnemyStats[2];
            return EnemyStats[3];
        }
        public static bool IsEnemy(TankKind k) => k >= TankKind.Basic;

        public struct DifficultyDef
        {
            public string valueKey; public float enemySpeed, fireCd, bulletSpeed, spawnGap; public int extraArmor; public int enemyCount;
        }
        public static readonly DifficultyDef[] Difficulties =
        {
            new DifficultyDef { valueKey = "val_level_0", enemySpeed = 0.86f, fireCd = 1.35f, bulletSpeed = 0.92f, spawnGap = 2.9f, extraArmor = 0, enemyCount = 16 },
            new DifficultyDef { valueKey = "val_level_1", enemySpeed = 1.00f, fireCd = 1.00f, bulletSpeed = 1.00f, spawnGap = 2.4f, extraArmor = 0, enemyCount = 18 },
            new DifficultyDef { valueKey = "val_level_2", enemySpeed = 1.14f, fireCd = 0.74f, bulletSpeed = 1.08f, spawnGap = 2.0f, extraArmor = 1, enemyCount = 20 },
        };

        public struct PowerDef
        {
            public PowerType type; public string labelKey; public Color32 color; public int weight;
        }
        public static readonly PowerDef[] Powers =
        {
            new PowerDef { type = PowerType.Star, labelKey = "pu_star", color = C(0xFFE46B), weight = 22 },
            new PowerDef { type = PowerType.Helmet, labelKey = "pu_helmet", color = C(0x8FEAFF), weight = 18 },
            new PowerDef { type = PowerType.Clock, labelKey = "pu_clock", color = C(0xB9A7FF), weight = 15 },
            new PowerDef { type = PowerType.Shovel, labelKey = "pu_shovel", color = C(0xFFC46B), weight = 15 },
            new PowerDef { type = PowerType.Grenade, labelKey = "pu_grenade", color = C(0xFF9A6B), weight = 15 },
            new PowerDef { type = PowerType.Tank, labelKey = "pu_tank", color = C(0x8DFFB0), weight = 15 },
        };

        public static readonly string[] MapNames = { "翠谷前线", "黄沙要塞", "霜原防线", "霓虹夜港", "熔炉工厂", "极光雪岭" };
        public static readonly string[] ModeNames = { "单人闯关", "双人合作" };

        public static int StageTheme(int stage) { return ((stage % Stages.Length) + Stages.Length) % Stages.Length; }
        public static StageDef StageAt(int stage) { return Stages[StageTheme(stage)]; }

        /// <summary>第 stage（0 起）关的 18 个敌军队列：保证难度曲线，每关 3 辆闪烁奖励坦克。</summary>
        public static TankKind[] BuildEnemyQueue(int stage, int difficulty, out bool[] bonus)
        {
            var diff = Difficulties[Mathf.Clamp(difficulty, 0, Difficulties.Length - 1)];
            int total = diff.enemyCount;
            int loop = stage / Stages.Length;
            int armor = Mathf.Min(7, 1 + stage / 2 + diff.extraArmor + loop);
            int power = Mathf.Min(6, 2 + (stage + 1) / 2 + (difficulty == 2 ? 1 : 0));
            int fast = Mathf.Min(6, 3 + stage / 3 + (difficulty == 2 ? 1 : 0));
            int basic = Mathf.Max(3, total - armor - power - fast);
            var list = new TankKind[total];
            int idx = 0;
            for (int i = 0; i < basic && idx < total; i++) list[idx++] = TankKind.Basic;
            for (int i = 0; i < fast && idx < total; i++) list[idx++] = TankKind.Fast;
            for (int i = 0; i < power && idx < total; i++) list[idx++] = TankKind.Power;
            for (int i = 0; i < armor && idx < total; i++) list[idx++] = TankKind.Armor;
            while (idx < total) list[idx++] = TankKind.Basic;
            // 确定性洗牌
            uint s = (uint)(stage * 7919 + difficulty * 104729 + 17);
            for (int i = total - 1; i > 0; i--)
            {
                s = s * 1664525u + 1013904223u;
                int j = (int)((s >> 8) % (uint)(i + 1));
                var tmp = list[i]; list[i] = list[j]; list[j] = tmp;
            }
            // 前 4 个位置不安排奖励坦克，奖励位均匀分布
            bonus = new bool[total];
            int[] marks = { 4, 10, total - 2 };
            foreach (int m in marks) if (m >= 0 && m < total) bonus[m] = true;
            return list;
        }

        public static PowerType RollPower(ref uint seed, int avoid = -1)
        {
            int total = 0;
            foreach (var p in Powers) total += p.weight;
            seed = seed * 1664525u + 1013904223u;
            int r = (int)((seed >> 8) % (uint)total);
            for (int attempt = 0; attempt < 2; attempt++)
            {
                int acc = 0;
                foreach (var p in Powers)
                {
                    acc += p.weight;
                    if (r < acc)
                    {
                        if ((int)p.type == avoid && attempt == 0) { r = (r + 7) % total; break; }
                        return p.type;
                    }
                }
            }
            return PowerType.Star;
        }
    }
}

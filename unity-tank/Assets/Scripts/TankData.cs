using UnityEngine;

namespace Marszm80.SteelVanguard
{
    /// <summary>《钢铁防线》3D 等轴坦克对战数据：4 种坦克、3 种编成、3 档 AI、3 张主题竞技场（含掩体布局）、4 种战场补给。</summary>
    public static class TankData
    {
        public const float HalfX = 22f, HalfZ = 15f;         // 可行驶矩形边界（中心在原点）
        public const float TankRadius = 1.02f;
        public const int RoundsToWin = 3;                     // 先取 3 回合胜利
        public const float ShellGravity = 11.5f;
        public const float ShellVy = 4.6f;
        public const float Gravity = 9.8f;

        public enum Phase { Menu, RoundIntro, Playing, RoundEnd, MatchEnd }
        public enum PowerType { Heal = 0, Shield = 1, Rapid = 2, Speed = 3 }

        public class TankClassDef
        {
            public string nameKey;      // 标签 key（val_tank_i）
            public string shortName;    // 中文短名（HUD 文本直接绘制）
            public string en;
            public float speed;         // 单位/秒
            public float turn;          // 度/秒
            public float damage;        // 中心最大伤害
            public float health;
            public float chargeTime;    // 满蓄力时间
            public float cooldown;      // 开火后摇
            public float blast;         // 爆炸半径
            public float minForce, maxForce; // 炮弹水平初速
            public Color body, bodyDark, accent, track;
        }

        public static readonly TankClassDef[] Tanks =
        {
            new TankClassDef
            {
                nameKey = "val_tank_0", shortName = "游隼", en = "FALCON",
                speed = 8.4f, turn = 168f, damage = 52f, health = 150f, chargeTime = 0.55f, cooldown = 0.82f, blast = 3.0f,
                minForce = 15f, maxForce = 27f,
                body = new Color(1.00f, 0.72f, 0.20f), bodyDark = new Color(0.72f, 0.42f, 0.10f), accent = new Color(0.35f, 0.92f, 1.00f), track = new Color(0.20f, 0.24f, 0.32f)
            },
            new TankClassDef
            {
                nameKey = "val_tank_1", shortName = "铁砧", en = "ANVIL",
                speed = 6.4f, turn = 132f, damage = 70f, health = 225f, chargeTime = 0.70f, cooldown = 0.95f, blast = 3.3f,
                minForce = 14f, maxForce = 25f,
                body = new Color(0.27f, 0.60f, 0.96f), bodyDark = new Color(0.12f, 0.32f, 0.62f), accent = new Color(1.00f, 0.93f, 0.76f), track = new Color(0.17f, 0.21f, 0.30f)
            },
            new TankClassDef
            {
                nameKey = "val_tank_2", shortName = "重锤", en = "HAMMER",
                speed = 4.6f, turn = 98f, damage = 100f, health = 300f, chargeTime = 0.95f, cooldown = 1.15f, blast = 3.8f,
                minForce = 12f, maxForce = 22f,
                body = new Color(0.90f, 0.33f, 0.27f), bodyDark = new Color(0.55f, 0.16f, 0.14f), accent = new Color(1.00f, 0.82f, 0.40f), track = new Color(0.18f, 0.18f, 0.24f)
            },
            new TankClassDef
            {
                nameKey = "val_tank_3", shortName = "蜂刺", en = "STING",
                speed = 6.0f, turn = 142f, damage = 86f, health = 175f, chargeTime = 0.50f, cooldown = 0.90f, blast = 3.1f,
                minForce = 17f, maxForce = 31f,
                body = new Color(0.64f, 0.44f, 1.00f), bodyDark = new Color(0.34f, 0.22f, 0.62f), accent = new Color(0.62f, 1.00f, 0.56f), track = new Color(0.17f, 0.19f, 0.30f)
            },
        };

        // 第二玩家同车不同涂装
        public static readonly Color P2Body = new Color(0.16f, 0.84f, 0.78f);
        public static readonly Color P2BodyDark = new Color(0.06f, 0.46f, 0.46f);
        public static readonly Color P2Accent = new Color(0.90f, 1.00f, 0.96f);
        public static readonly Color P2Track = new Color(0.12f, 0.22f, 0.30f);
        public static readonly Color TeamPlayerRing = new Color(0.36f, 0.92f, 1.00f);
        public static readonly Color TeamEnemyRing = new Color(1.00f, 0.42f, 0.34f);

        public class ModeDef
        {
            public string labelKey;      // val_mode_i
            public int humans;           // 1 or 2
            public int ais;
            public float aiHealthMul, aiDamageMul;
        }
        public static readonly ModeDef[] Modes =
        {
            new ModeDef { labelKey = "val_mode_0", humans = 1, ais = 1, aiHealthMul = 1.00f, aiDamageMul = 1.00f },
            new ModeDef { labelKey = "val_mode_1", humans = 1, ais = 3, aiHealthMul = 0.70f, aiDamageMul = 0.62f },
            new ModeDef { labelKey = "val_mode_2", humans = 2, ais = 2, aiHealthMul = 0.84f, aiDamageMul = 0.80f },
        };

        public class DifficultyDef
        {
            public string labelKey;      // val_diff_i
            public float aimErrorDeg, turnMul, chargeQuality, fireDelayMul, lead;
        }
        public static readonly DifficultyDef[] Difficulties =
        {
            new DifficultyDef { labelKey = "val_diff_0", aimErrorDeg = 8.0f, turnMul = 0.78f, chargeQuality = 0.66f, fireDelayMul = 1.50f, lead = 0.10f },
            new DifficultyDef { labelKey = "val_diff_1", aimErrorDeg = 4.6f, turnMul = 0.94f, chargeQuality = 0.84f, fireDelayMul = 1.08f, lead = 0.40f },
            new DifficultyDef { labelKey = "val_diff_2", aimErrorDeg = 2.2f, turnMul = 1.08f, chargeQuality = 0.97f, fireDelayMul = 0.80f, lead = 0.85f },
        };

        // ==================== 掩体与竞技场 ====================
        public class Obstacle
        {
            public int kind;       // 0 箱子 / 1 石墙或金属墙 / 2 岩石 / 3 立柱 / 4 树或仙人掌 / 5 水晶 / 6 油桶 / 7 树篱
            public float x, z;
            public float hx, hz, r;
            public bool circle;
        }

        public class LevelDef
        {
            public string nameKey, valKey, en, tag;
            public Obstacle[] obstacles;
            public Color floorA, floorB, floorPatch, rim, side, backdrop;
            public Color lightColor; public float lightIntensity; public Vector3 lightEuler;
            public Color ambient;
            public Color propA, propB, propC; // 主题道具主色
        }

        static Obstacle B(int kind, float x, float z, float hx, float hz) => new Obstacle { kind = kind, x = x, z = z, hx = hx, hz = hz, circle = false };
        static Obstacle C(int kind, float x, float z, float r) => new Obstacle { kind = kind, x = x, z = z, r = r, circle = true };

        static Obstacle[] Pair(params Obstacle[] half)
        {
            var list = new System.Collections.Generic.List<Obstacle>();
            foreach (var o in half)
            {
                list.Add(o);
                list.Add(new Obstacle { kind = o.kind, x = -o.x, z = -o.z, hx = o.hx, hz = o.hz, r = o.r, circle = o.circle });
            }
            return list.ToArray();
        }

        static Color RGB(float r, float g, float b) => new Color(r, g, b, 1f);

        public static readonly LevelDef[] Levels =
        {
            new LevelDef
            {
                nameKey = "val_level_0", valKey = "level_0", en = "VERDANT CAMP", tag = "翠谷营地 · 新兵训练场",
                floorA = RGB(0.29f, 0.57f, 0.34f), floorB = RGB(0.34f, 0.64f, 0.39f), floorPatch = RGB(0.62f, 0.52f, 0.36f),
                rim = RGB(0.22f, 0.45f, 0.30f), side = RGB(0.14f, 0.30f, 0.22f), backdrop = RGB(0.52f, 0.78f, 0.88f),
                lightColor = RGB(1.00f, 0.96f, 0.86f), lightIntensity = 1.05f, lightEuler = new Vector3(48f, -32f, 0f),
                ambient = RGB(0.50f, 0.60f, 0.66f),
                propA = RGB(0.72f, 0.48f, 0.28f), propB = RGB(0.24f, 0.60f, 0.36f), propC = RGB(0.85f, 0.82f, 0.74f),
                obstacles = Pair(
                    B(7, 8.5f, 0f, 3.0f, 0.85f),
                    B(0, 7.6f, -6.4f, 1.25f, 1.25f),
                    B(0, 7.6f, -5.1f, 1.25f, 1.25f),
                    C(6, 2.8f, 6.8f, 0.62f),
                    C(2, 14.2f, 2.6f, 1.40f),
                    C(2, 10.2f, 10.6f, 1.15f),
                    C(4, 3.8f, 10.4f, 1.05f),
                    C(4, 17.2f, 2.6f, 1.10f),
                    C(3, 5.4f, 2.4f, 0.82f)
                )
            },
            new LevelDef
            {
                nameKey = "val_level_1", valKey = "level_1", en = "DUNE RUINS", tag = "黄沙遗迹 · 残柱与沙墙",
                floorA = RGB(0.82f, 0.64f, 0.40f), floorB = RGB(0.76f, 0.58f, 0.35f), floorPatch = RGB(0.62f, 0.46f, 0.28f),
                rim = RGB(0.62f, 0.42f, 0.25f), side = RGB(0.42f, 0.27f, 0.17f), backdrop = RGB(0.55f, 0.47f, 0.70f),
                lightColor = RGB(1.00f, 0.86f, 0.68f), lightIntensity = 1.02f, lightEuler = new Vector3(44f, -24f, 0f),
                ambient = RGB(0.50f, 0.46f, 0.54f),
                propA = RGB(0.86f, 0.72f, 0.50f), propB = RGB(0.72f, 0.54f, 0.36f), propC = RGB(0.78f, 0.40f, 0.30f),
                obstacles = Pair(
                    C(3, 6.5f, 6.0f, 0.95f),
                    C(3, 6.5f, -6.0f, 0.95f),
                    B(1, 13.2f, 0f, 1.10f, 3.0f),
                    B(0, 1.9f, 5.4f, 1.20f, 1.20f),
                    B(0, 3.2f, 5.4f, 1.20f, 1.20f),
                    C(6, 9.6f, 8.4f, 0.62f),
                    C(2, 16.6f, 5.8f, 1.35f),
                    C(4, 4.2f, 10.8f, 0.95f),
                    C(4, 11.8f, 2.4f, 0.95f),
                    B(1, 9.8f, 0f, 1.00f, 2.2f)
                )
            },
            new LevelDef
            {
                nameKey = "val_level_2", valKey = "level_2", en = "LUNAR BASE", tag = "月面基地 · 幽蓝晶簇",
                floorA = RGB(0.24f, 0.30f, 0.44f), floorB = RGB(0.28f, 0.35f, 0.50f), floorPatch = RGB(0.17f, 0.22f, 0.34f),
                rim = RGB(0.16f, 0.21f, 0.34f), side = RGB(0.09f, 0.13f, 0.22f), backdrop = RGB(0.06f, 0.09f, 0.18f),
                lightColor = RGB(0.78f, 0.90f, 1.00f), lightIntensity = 0.98f, lightEuler = new Vector3(46f, -40f, 0f),
                ambient = RGB(0.34f, 0.42f, 0.58f),
                propA = RGB(0.36f, 0.52f, 0.72f), propB = RGB(0.30f, 0.86f, 0.98f), propC = RGB(0.70f, 0.86f, 1.0f),
                obstacles = Pair(
                    B(0, 7.4f, 5.8f, 1.25f, 1.25f),
                    B(0, 7.4f, 4.5f, 1.25f, 1.25f),
                    C(5, 5.2f, -4.8f, 1.05f),
                    C(5, 9.8f, -8.6f, 0.95f),
                    C(5, 2.6f, 9.6f, 0.90f),
                    B(1, 10.6f, -0.6f, 1.00f, 3.0f),
                    C(6, 2.0f, -6.8f, 0.62f),
                    C(2, 16.8f, -4.2f, 1.30f),
                    C(2, 10.2f, 10.8f, 1.10f),
                    C(3, 15.8f, 2.4f, 0.70f)
                )
            },
        };

        public class PowerDef { public PowerType type; public string labelKey; public Color color; }
        public static readonly PowerDef[] Powers =
        {
            new PowerDef { type = PowerType.Heal, labelKey = "pu_repair", color = new Color(0.49f, 1.00f, 0.61f) },
            new PowerDef { type = PowerType.Shield, labelKey = "pu_helmet", color = new Color(0.43f, 0.91f, 1.00f) },
            new PowerDef { type = PowerType.Rapid, labelKey = "pu_rapid", color = new Color(1.00f, 0.89f, 0.42f) },
            new PowerDef { type = PowerType.Speed, labelKey = "pu_speed", color = new Color(0.56f, 0.66f, 1.00f) },
        };

        public static readonly Vector2[] SpawnPoints =
        {
            new Vector2(-14.5f, -9.5f), new Vector2(14.5f, 9.5f), new Vector2(14.5f, -9.5f), new Vector2(-14.5f, 9.5f)
        };

        public static Vector2 TankRingCenter(int aiSlot, int humanIndex)
        {
            return Vector2.zero;
        }
    }
}

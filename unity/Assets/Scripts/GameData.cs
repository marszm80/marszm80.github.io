using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>星糖飞车 · Unity 版核心数据（道具/角色/赛道方块）。</summary>
    public static class GameData
    {
        public const float MaxSpeed = 42f;          // m/s（表显约 248 km/h）
        public const float DisplaySpeedScale = 5.9f;
        public const float RoadHalfWidth = 8f;
        public const float StepLength = 4.6f;
        public const float CurveRate = 0.0125f;     // 每步每单位弯度的转角（弧度）
        public const float HillRate = 0.035f;

        public static readonly string[] KartModels = { "kart-oobi", "kart-oodi", "kart-ooli", "kart-oopi", "kart-oozi", "race" };
        public static readonly string[] KartNames = { "YAN", "MINT", "HOSHI", "TUANZI", "KURO", "PEACH" };
        public static readonly Color[] KartColors =
        {
            new Color(1.00f, 0.37f, 0.23f), new Color(0.14f, 0.83f, 0.65f), new Color(0.49f, 0.36f, 1.00f),
            new Color(1.00f, 0.82f, 0.25f), new Color(0.27f, 0.29f, 0.48f), new Color(1.00f, 0.48f, 0.66f)
        };

        public struct Block
        {
            public int steps; public float curve; public float hill;
            public Block(int steps, float curve, float hill = 0f) { this.steps = steps; this.curve = curve; this.hill = hill; }
        }

        public class TrackDef
        {
            public string id; public string name; public Block[] blocks;
            public Color sky, road, roadAlt, ground, groundAlt, curbA, curbB, propA, propB;
            public Color accent, accent2, accent3, skyTint, skyGround, cloudColor, railColor;
            public float atmosphere = 1f, exposure = 1.15f;
            public string skyboxFallback = "neon";
        }

        public static readonly TrackDef[] Tracks =
        {
            new TrackDef
            {
                id = "neon", name = "NEON LOOP", accent = new Color(1f, 0.36f, 0.64f), accent2 = new Color(0.25f, 0.91f, 1f), accent3 = new Color(1f, 0.89f, 0.43f),
                skyTint = new Color(0.62f, 0.32f, 0.72f), skyGround = new Color(0.20f, 0.12f, 0.32f), cloudColor = new Color(1f, 0.74f, 0.88f), railColor = new Color(1f, 0.36f, 0.64f), atmosphere = 1.25f, exposure = 1.15f,
                sky = new Color(0.10f, 0.06f, 0.24f), road = new Color(0.14f, 0.11f, 0.28f), roadAlt = new Color(0.12f, 0.10f, 0.25f),
                ground = new Color(0.16f, 0.10f, 0.34f), groundAlt = new Color(0.19f, 0.12f, 0.40f),
                curbA = new Color(1.00f, 0.31f, 0.64f), curbB = new Color(1.00f, 0.95f, 0.98f),
                propA = new Color(1.00f, 0.37f, 0.63f), propB = new Color(0.25f, 0.91f, 1.00f),
                blocks = new[]
                {
                    new Block(34, 0f), new Block(30, 1.7f, 1.5f), new Block(14, -1.3f), new Block(20, 1.9f, -1.2f),
                    new Block(24, 2.6f), new Block(16, -1.5f, 1.2f), new Block(24, 2.3f), new Block(18, -2.0f),
                    new Block(26, 2.4f, -1.6f), new Block(16, 1.3f), new Block(22, -1.8f), new Block(20, 1.6f),
                    new Block(28, 2.2f, 1.2f), new Block(16, -1.2f), new Block(22, 1.9f)
                }
            },
            new TrackDef
            {
                id = "candy", name = "HONEYWOOD", accent = new Color(1f, 0.36f, 0.64f), accent2 = new Color(1f, 0.89f, 0.43f), accent3 = new Color(0.44f, 0.9f, 0.77f),
                skyTint = new Color(0.42f, 0.78f, 0.95f), skyGround = new Color(0.78f, 0.93f, 0.82f), cloudColor = new Color(1f, 0.98f, 0.94f), railColor = new Color(1f, 0.45f, 0.66f), atmosphere = 0.82f, exposure = 1.25f,
                sky = new Color(0.35f, 0.72f, 0.83f), road = new Color(0.39f, 0.31f, 0.49f), roadAlt = new Color(0.36f, 0.29f, 0.46f),
                ground = new Color(0.36f, 0.78f, 0.54f), groundAlt = new Color(0.31f, 0.72f, 0.48f),
                curbA = new Color(1.00f, 0.47f, 0.67f), curbB = new Color(1.00f, 0.95f, 0.89f),
                propA = new Color(1.00f, 0.56f, 0.72f), propB = new Color(1.00f, 0.82f, 0.40f),
                blocks = new[]
                {
                    new Block(34, 0f, 2f), new Block(26, 1.9f, 1.2f), new Block(22, -1.8f), new Block(14, 0f),
                    new Block(28, 2.4f, -1.5f), new Block(20, -2.0f), new Block(18, 0f, 1.2f), new Block(24, -1.6f, -1.2f),
                    new Block(24, 2.1f), new Block(16, 0f), new Block(20, 1.6f), new Block(20, -1.6f), new Block(18, 0f),
                    new Block(28, 2.6f, 1.6f), new Block(20, 0f), new Block(22, -2.1f), new Block(24, 1.8f, -1f), new Block(22, 0f)
                }
            },
            new TrackDef
            {
                id = "lantern", name = "LANTERN FAIR", accent = new Color(1f, 0.30f, 0.24f), accent2 = new Color(1f, 0.82f, 0.40f), accent3 = new Color(1f, 0.62f, 0.36f),
                skyTint = new Color(0.52f, 0.28f, 0.62f), skyGround = new Color(0.24f, 0.11f, 0.2f), cloudColor = new Color(1f, 0.58f, 0.46f), railColor = new Color(1f, 0.78f, 0.34f), atmosphere = 1.35f, exposure = 1.12f,
                sky = new Color(0.12f, 0.07f, 0.22f), road = new Color(0.22f, 0.18f, 0.34f), roadAlt = new Color(0.20f, 0.16f, 0.31f),
                ground = new Color(0.15f, 0.12f, 0.28f), groundAlt = new Color(0.18f, 0.14f, 0.32f),
                curbA = new Color(0.90f, 0.23f, 0.22f), curbB = new Color(1.00f, 0.84f, 0.43f),
                propA = new Color(1.00f, 0.31f, 0.25f), propB = new Color(1.00f, 0.72f, 0.30f),
                blocks = new[]
                {
                    new Block(32, 0f, 2.2f), new Block(24, 1.8f, 1.4f), new Block(22, 2.5f), new Block(14, 0f),
                    new Block(22, -2.0f), new Block(16, 1.7f), new Block(16, -1.7f), new Block(20, 0f),
                    new Block(26, 2.2f, 1.4f), new Block(22, -2.2f), new Block(18, 0f), new Block(22, 2.6f),
                    new Block(24, -1.8f), new Block(18, 0f), new Block(22, 1.8f), new Block(18, -2.0f), new Block(20, 0f, 1.2f),
                    new Block(22, 2.0f), new Block(22, -1.6f), new Block(22, 0f)
                }
            },
            new TrackDef
            {
                id = "aurora", name = "AURORA ICEWAY", accent = new Color(0.35f, 0.9f, 1f), accent2 = new Color(0.55f, 1f, 0.8f), accent3 = new Color(0.66f, 0.56f, 1f),
                skyTint = new Color(0.22f, 0.55f, 0.78f), skyGround = new Color(0.08f, 0.18f, 0.28f), cloudColor = new Color(0.72f, 0.92f, 1f), railColor = new Color(0.45f, 0.9f, 1f), atmosphere = 1.45f, exposure = 1.08f,
                sky = new Color(0.03f, 0.08f, 0.17f), road = new Color(0.22f, 0.33f, 0.46f), roadAlt = new Color(0.20f, 0.31f, 0.43f),
                ground = new Color(0.76f, 0.89f, 0.98f), groundAlt = new Color(0.60f, 0.77f, 0.90f),
                curbA = new Color(0.22f, 0.82f, 1.00f), curbB = new Color(0.94f, 0.99f, 1.00f),
                propA = new Color(0.45f, 0.90f, 1.00f), propB = new Color(0.36f, 0.55f, 0.78f),
                blocks = new[]
                {
                    new Block(36, 0f, 2.4f), new Block(26, 2.2f, 1.4f), new Block(16, 0f, 1.2f), new Block(24, -2.1f),
                    new Block(24, 2.1f), new Block(18, 0f), new Block(28, 2.6f, -1.4f), new Block(24, -2.2f),
                    new Block(14, 0f), new Block(20, 1.8f), new Block(20, -1.8f), new Block(16, 0f),
                    new Block(26, -1.9f, 1.4f), new Block(26, 2.2f, 1f), new Block(18, 0f, -1.2f), new Block(24, 2.4f),
                    new Block(20, -1.9f), new Block(18, 0f), new Block(24, 1.8f), new Block(22, -1.6f), new Block(22, 0f)
                }
            }
        };

        public static class Difficulty
        {
            public static readonly string[] Names = { "ROOKIE", "STANDARD", "ACE" };
            public static readonly float[] Skill = { 0.86f, 0.94f, 1.01f };
        }
    }
}

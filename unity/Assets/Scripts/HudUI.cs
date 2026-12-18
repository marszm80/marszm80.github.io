using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>即时模式 HUD / 菜单 / 触控按钮（英文界面，避免 WebGL 字体缺字问题）。</summary>
    public class HudUI : MonoBehaviour
    {
        private GameManager gm;
        private InputManager input;
        private float u = 1f;
        private float vw = 1280f;

        private static readonly Color Pink = new Color(1.00f, 0.37f, 0.64f);
        private static readonly Color Cyan = new Color(0.37f, 0.91f, 1.00f);
        private static readonly Color Yellow = new Color(1.00f, 0.89f, 0.43f);
        private static readonly Color Ink = new Color(1.00f, 0.97f, 0.93f);
        private static readonly Color Dim = new Color(0.72f, 0.69f, 0.86f);
        private static readonly Color Panel = new Color(0.04f, 0.03f, 0.11f, 0.82f);

        private void Awake()
        {
            gm = GetComponent<GameManager>();
            if (gm != null) input = gm.input;
        }

        private void Box(float x, float y, float w, float h, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(x * u, y * u, w * u, h * u), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void Label(float x, float y, float w, float h, string text, int size, Color c, FontStyle fs = FontStyle.Normal, TextAnchor anchor = TextAnchor.MiddleLeft, bool shadow = true)
        {
            var st = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Max(8, Mathf.RoundToInt(size * u)), fontStyle = fs, alignment = anchor,
                wordWrap = false, richText = false, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0)
            };
            var r = new Rect(x * u, y * u, w * u, h * u);
            if (shadow) { st.normal.textColor = new Color(0f, 0f, 0f, 0.55f); GUI.Label(new Rect(r.x + 2f * u, r.y + 2f * u, r.width, r.height), text, st); }
            st.normal.textColor = c;
            GUI.Label(r, text, st);
        }

        private bool Button(float x, float y, float w, float h, string text, Color bg, Color fg, int fontSize = 18)
        {
            var r = new Rect(x * u, y * u, w * u, h * u);
            var st = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.Max(9, Mathf.RoundToInt(fontSize * u)), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                border = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0), padding = new RectOffset(4, 4, 2, 2)
            };
            st.normal.background = MakeTex(bg);
            st.hover.background = MakeTex(bg * 1.12f + new Color(0.04f, 0.04f, 0.04f, 0f));
            st.active.background = MakeTex(bg * 0.86f);
            st.normal.textColor = fg; st.hover.textColor = fg; st.active.textColor = fg;
            return GUI.Button(r, text, st);
        }

        private static Texture2D MakeTex(Color c)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.SetPixels(new[] { c, c, c, c }); t.Apply();
            return t;
        }

        /// <summary>可按住不放的触控按钮（WebGL 中触摸会映射为鼠标按下）。</summary>
        private bool Hold(float x, float y, float size, string label, bool held, Color col)
        {
            Rect r = new Rect(x * u, y * u, size * u, size * u);
            Event e = Event.current;
            if (e.type == EventType.MouseDown && r.Contains(e.mousePosition)) { held = true; e.Use(); }
            if (held && !Input.GetMouseButton(0)) held = false;
            Box(x, y, size, size, held ? col * 1.25f + new Color(0.08f, 0.08f, 0.08f, 0f) : new Color(col.r, col.g, col.b, 0.55f));
            Box(x + 2f, y + 2f, size - 4f, 2f, new Color(1f, 1f, 1f, 0.22f));
            Label(x, y - 1f, size, size, label, Mathf.RoundToInt(size * 0.34f), Color.white, FontStyle.Bold, TextAnchor.MiddleCenter, true);
            return held;
        }

        private static Color WithA(Color c, float a) { c.a = a; return c; }

        private void OnGUI()
        {
            if (gm == null) { gm = GetComponent<GameManager>(); if (gm == null) return; input = gm.input; }
            if (input == null) input = gm.input;
            u = Mathf.Max(0.45f, Screen.height / 720f);
            vw = Screen.width / u;

            if (gm.phase == GameManager.Phase.Menu) { DrawMenu(); return; }
            DrawHud();
            if (gm.phase == GameManager.Phase.Countdown) DrawCountdown();
            if (gm.phase == GameManager.Phase.Finished) DrawResults();
            else DrawTouch();
        }

        private void DrawMenu()
        {
            float pw = Mathf.Min(590f, vw - 36f);
            float ph = Mathf.Min(600f, 720f / u - 30f);
            Box(22, 46, pw, ph, Panel);
            Box(22, 46, 5, ph, Pink);
            Label(52, 64, pw - 60, 24, "MARSZM80 GAMES  ·  UNITY WEBGL EDITION", 12, Cyan, FontStyle.Bold);
            Label(50, 88, pw - 50, 76, "STAR SUGAR RUSH", 58, Yellow, FontStyle.Bold);
            Label(52, 158, pw - 60, 30, "A cute arcade kart racer - drift, boost & tilt to win!", 17, Ink);
            Label(52, 188, pw - 60, 24, "4 worlds  /  6 karts  /  drift charge  /  N2O boost", 13, Dim);

            float y = 232f; float bw = pw - 76f; float bh = 44f; float gap = 10f;
            TrackBuilder tb = gm.trackBuilder;
            string trackName = tb != null ? GameData.Tracks[gm.trackIndex].name : "";
            string[] modeNames = { "QUICK RACE  (3 laps, 6 karts)", "TIME ATTACK  (3 laps, solo)", "GRAND PRIX  (2 laps, points rush)" };
            string[] charNames = { "YAN - Rocket Start", "MINT - Corner Queen", "HOSHI - Star Drift", "TUANZI - Lucky Sweet", "KURO - Night Cruise", "PEACH - Soda Pop" };
            if (Button(52, y, bw, bh, "TRACK   " + trackName + "   (Tab)", new Color(0.16f, 0.12f, 0.34f, 0.95f), Ink)) gm.CycleTrack(); y += bh + gap;
            if (Button(52, y, bw, bh, "MODE    " + modeNames[gm.mode], new Color(0.16f, 0.12f, 0.34f, 0.95f), Ink)) gm.CycleMode(); y += bh + gap;
            if (Button(52, y, bw, bh, "DRIVER  " + charNames[gm.selectedChar % charNames.Length], new Color(0.16f, 0.12f, 0.34f, 0.95f), Ink)) gm.CycleCharacter(); y += bh + gap;
            if (Button(52, y, bw, bh, "LEVEL   " + GameData.Difficulty.Names[gm.difficulty], new Color(0.16f, 0.12f, 0.34f, 0.95f), Ink)) gm.CycleDifficulty(); y += bh + 18f;
            if (Button(52, y, bw, 62f, "START RACE  ▶", Yellow, new Color(0.13f, 0.06f, 0.24f), 25)) gm.StartRace(); y += 76f;
            Label(52, y, pw - 70, 22, "W/↑ throttle · A D steer · Shift drift · Space nitro · R reset", 12, Dim);
            y += 24f;
            Label(52, y, pw - 70, 22, gm.gyroOn ? "GYRO ACTIVE: tilt your phone to steer (arrow keys hidden)" : "Small screens with a gyroscope switch to tilt steering automatically", 12, gm.gyroOn ? Cyan : Dim);
            Label(vw - 430, 26, 400, 22, "Kenney.nl CC0 art kit · procedural levels", 11, WithA(Ink, 0.55f), FontStyle.Normal, TextAnchor.MiddleRight);
        }

        private void DrawHud()
        {
            float margin = 22f;
            Box(margin, margin, 190, 78, Panel);
            Box(margin, margin, 5, 78, Yellow);
            Label(margin + 16, margin + 4, 60, 20, "POS", 11, Yellow, FontStyle.Bold);
            Label(margin + 14, margin + 20, 120, 52, gm.playerRank.ToString(), 48, Ink, FontStyle.Bold);
            Label(margin + 74, margin + 42, 100, 24, "/ " + gm.karts.Count, 16, Dim);

            Box(margin, margin + 88, 110, 44, Panel);
            Label(margin + 10, margin + 94, 90, 14, "LAP", 9, Dim, FontStyle.Bold);
            Label(margin + 10, margin + 106, 92, 24, Mathf.Min(gm.player.lap, gm.TotalLaps) + "/" + gm.TotalLaps, 17, Ink, FontStyle.Bold);
            Box(margin + 118, margin + 88, 150, 44, Panel);
            Label(margin + 128, margin + 94, 130, 14, "TIME", 9, Dim, FontStyle.Bold);
            Label(margin + 128, margin + 106, 134, 24, GameManager.FormatTime(gm.raceTime), 17, Ink, FontStyle.Bold);

            // 右上：速度 + 氮气
            float rw = 224f, rx = vw - rw - margin;
            Box(rx, margin, rw, 78, Panel);
            Label(rx + 14, margin + 6, rw - 20, 14, "SPEED  km/h", 9, Dim, FontStyle.Bold);
            Label(rx + 12, margin + 14, rw - 20, 54, Mathf.RoundToInt(gm.player.speed * GameData.DisplaySpeedScale).ToString(), 42, gm.player.boostTime > 0f ? Cyan : Ink, FontStyle.Bold, TextAnchor.MiddleRight);
            Box(rx, margin + 88, rw, 42, Panel);
            Label(rx + 14, margin + 92, 120, 14, "N2O  " + Mathf.RoundToInt(gm.player.energy) + "%", 10, Yellow, FontStyle.Bold);
            Box(rx + 14, margin + 112, rw - 28, 10, new Color(1f, 1f, 1f, 0.14f));
            Box(rx + 14, margin + 112, (rw - 28) * Mathf.Clamp01(gm.player.energy / 100f), 10, gm.player.energy >= 100f ? Yellow : Cyan);

            // 顶部中央提示
            if (!string.IsNullOrEmpty(gm.bannerText))
            {
                float bw = Mathf.Max(260f, gm.bannerText.Length * 15f + 60f);
                Box(vw * 0.5f - bw * 0.5f, 112, bw, 52, Panel);
                Box(vw * 0.5f - bw * 0.5f, 160, bw, 4, Pink);
                Label(vw * 0.5f - bw * 0.5f, 112, bw, 50, gm.bannerText, 27, Yellow, FontStyle.Bold, TextAnchor.MiddleCenter);
            }

            // 左下提示 / 体感状态
            if (gm.gyroOn)
            {
                Box(margin, 720 - 78, 300, 52, new Color(0.05f, 0.12f, 0.24f, 0.86f));
                Box(margin, 720 - 78, 5, 52, Cyan);
                Label(margin + 16, 720 - 74, 270, 20, "GYRO STEERING ACTIVE", 13, Cyan, FontStyle.Bold);
                float mid = margin + 16 + 135f;
                Box(margin + 16, 720 - 46, 270, 10, new Color(1f, 1f, 1f, 0.16f));
                float bar = Mathf.Clamp01(input.steer * 0.5f + 0.5f) * 270f;
                Box(margin + 16, 720 - 46, bar, 10, Cyan);
                Box(mid, 720 - 48, 2, 14, new Color(0.04f, 0.05f, 0.12f, 0.9f));
            }
            else
            {
                Box(margin, 720 - 60, 410, 36, Panel);
                Label(margin + 14, 720 - 56, 390, 28, gm.player.drifting ? "DRIFTING - release to mini boost!" : "Hold SHIFT + steer to drift & charge N2O", 13, gm.player.drifting ? Yellow : Dim);
            }

            // 小屏上显示体感校准提示
            if (gm.gyroOn)
            {
                Label(vw - 310, 720 - 44, 290, 22, "Tilt to steer · press C to re-center", 11, WithA(Cyan, 0.85f), FontStyle.Normal, TextAnchor.MiddleRight);
            }
        }

        private void DrawCountdown()
        {
            int n = Mathf.CeilToInt(gm.countdown);
            string t = n > 0 ? n.ToString() : "GO!";
            Box(vw * 0.5f - 120, 190, 240, 150, new Color(0.03f, 0.02f, 0.08f, 0.55f));
            Label(vw * 0.5f - 140, 190, 280, 150, t, 118, n > 0 ? Ink : Yellow, FontStyle.Bold, TextAnchor.MiddleCenter);
            Label(vw * 0.5f - 300, 350, 600, 26, gm.gyroOn ? "Tilt your phone to steer - hold DRIFT to charge" : (input.smallScreen ? "Auto throttle on - tap DRIFT / NITRO at the bottom right" : "Hold W / Up during countdown for a PERFECT START"), 15, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private void DrawResults()
        {
            float w = Mathf.Min(700f, vw - 40f);
            float x = (vw - w) * 0.5f, y = 110f, h = 500f;
            Box(0, 0, vw, 720, new Color(0.02f, 0.015f, 0.06f, 0.72f));
            Box(x, y, w, h, new Color(0.05f, 0.035f, 0.14f, 0.96f));
            Box(x, y, w, 6, Pink);
            Label(x + 34, y + 24, w - 68, 24, "RACE COMPLETE", 13, Yellow, FontStyle.Bold);
            string title = gm.playerRank == 1 ? "CHAMPION!" : gm.playerRank <= 3 ? "ON THE PODIUM!" : "GOOD RUN!";
            Label(x + 32, y + 46, w - 60, 60, title, 46, Ink, FontStyle.Bold);
            Label(x + 36, y + 108, w - 70, 24, "You finished P" + gm.playerRank + "  ·  Best lap " + (gm.bestLap > 0f ? GameManager.FormatTime(gm.bestLap) : "--:--"), 15, Cyan);
            float ry = y + 148f;
            if (gm.results != null)
            {
                for (int i = 0; i < gm.results.Length; i++)
                {
                    bool me = gm.results[i].Contains("(YOU)");
                    Box(x + 30, ry - 2, w - 60, 36, me ? new Color(1f, 0.37f, 0.64f, 0.24f) : new Color(1f, 1f, 1f, 0.045f));
                    Label(x + 44, ry, w - 90, 32, gm.results[i], 16, me ? Yellow : Ink, me ? FontStyle.Bold : FontStyle.Normal);
                    ry += 42f;
                }
            }
            if (Button(x + 34, y + h - 74, 270, 46, "RACE AGAIN  (Enter)", Yellow, new Color(0.13f, 0.06f, 0.24f), 18)) gm.StartRace();
            if (Button(x + 320, y + h - 74, 250, 46, "BACK TO MENU  (Esc)", new Color(0.18f, 0.14f, 0.36f, 0.95f), Ink, 18)) gm.BackToMenu();
        }

        private void DrawTouch()
        {
            if (!input.smallScreen) return;
            // 右下：氮气 / 漂移 / 刹车
            float baseY = 720f - 128f;
            if (!gm.gyroOn)
            {
                // 只有没有陀螺仪时才显示左右方向键
                input.btnLeft = Hold(24, baseY, 104, "<", input.btnLeft, new Color(0.12f, 0.09f, 0.28f));
                input.btnRight = Hold(140, baseY, 104, ">", input.btnRight, new Color(0.12f, 0.09f, 0.28f));
            }
            input.btnNitro = Hold(vw - 300, baseY + 14, 88, "N2O", input.btnNitro, new Color(0.18f, 0.32f, 0.52f));
            input.btnBrake = Hold(vw - 204, baseY + 26, 74, "BRK", input.btnBrake, new Color(0.16f, 0.14f, 0.30f));
            input.btnDrift = Hold(vw - 120, baseY, 104, "DRIFT", input.btnDrift, new Color(0.62f, 0.22f, 0.46f));
        }
    }
}

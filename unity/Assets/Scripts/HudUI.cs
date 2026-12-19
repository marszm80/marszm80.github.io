using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>
    /// 跑跑卡丁车：漂移 风格的 Q 版即时 HUD：
    /// 深蓝半透明圆角卡片 + 青蓝渐变主按钮 + 白色粗体中文标签 + 斜体数字图集（速度 / 计时 / 名次）。
    /// </summary>
    public class HudUI : MonoBehaviour
    {
        private GameManager gm;
        private InputManager input;
        private float u = 1f;
        private float vw = 1280f, vh = 720f;
        private float styledU = -1f;

        private const string GLYPHS = "0123456789:.%/x-+";
        private Font fontWide, fontNarrow;
        private GUIStyle cardSt, glassSt, ctaSt, darkSt, yellowSt;
        private GUIStyle cardStS, glassStS, ctaStS, darkStS, yellowStS;
        private readonly Dictionary<string, GUIStyle> textStyles = new Dictionary<string, GUIStyle>();
        private readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        private bool stylesReady;

        private static readonly Color Ink = new Color(1f, 1f, 1f);
        private static readonly Color Cyan = new Color(0.42f, 0.9f, 1f);
        private static readonly Color Yellow = new Color(1f, 0.86f, 0.35f);
        private static readonly Color Muted = new Color(0.76f, 0.84f, 1f, 0.82f);
        private static readonly Color Pink = new Color(1f, 0.52f, 0.68f);

        private void Awake()
        {
            gm = GetComponent<GameManager>();
            if (gm != null) input = gm.input;
        }

        // ==================== 资源与样式 ====================
        private Texture2D Tex(string path)
        {
            if (texCache.TryGetValue(path, out var t)) return t;
            t = Resources.Load<Texture2D>(path);
            texCache[path] = t;
            return t;
        }

        private GUIStyle MakeNine(Texture2D tex, int border)
        {
            var st = new GUIStyle
            {
                border = new RectOffset(border, border, border, border),
                padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0),
                stretchWidth = true, stretchHeight = true
            };
            st.normal.background = tex;
            return st;
        }

        private void EnsureStyles()
        {
            if (stylesReady) return;
            stylesReady = true;
            fontWide = Resources.Load<Font>("Fonts/KenneyFuture");
            fontNarrow = Resources.Load<Font>("Fonts/KenneyFutureNarrow");
            if (fontWide == null) fontWide = GUI.skin.font;
            if (fontNarrow == null) fontNarrow = fontWide;
            var cardT = Tex("UI/ui_card") ?? Texture2D.whiteTexture;
            var glassT = Tex("UI/ui_glass") ?? Texture2D.whiteTexture;
            var ctaT = Tex("UI/ui_cta") ?? Texture2D.whiteTexture;
            var darkT = Tex("UI/ui_btn_dark") ?? Texture2D.whiteTexture;
            var yellowT = Tex("UI/ui_btn_yellow") ?? Texture2D.whiteTexture;
            cardSt = MakeNine(cardT, 25); glassSt = MakeNine(glassT, 25); ctaSt = MakeNine(ctaT, 25);
            darkSt = MakeNine(darkT, 25); yellowSt = MakeNine(yellowT, 25);
            cardStS = MakeNine(cardT, 13); glassStS = MakeNine(glassT, 13); ctaStS = MakeNine(ctaT, 13);
            darkStS = MakeNine(darkT, 13); yellowStS = MakeNine(yellowT, 13);
        }

        private GUIStyle TextSt(int size, TextAnchor anchor, bool narrow, bool bold)
        {
            string key = size + "|" + (int)anchor + "|" + (narrow ? 1 : 0) + "|" + (bold ? 1 : 0);
            if (textStyles.TryGetValue(key, out var st)) return st;
            st = new GUIStyle(GUI.skin.label)
            {
                font = narrow ? fontNarrow : fontWide,
                fontSize = Mathf.Max(8, Mathf.RoundToInt(size * u)),
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = anchor, wordWrap = false, richText = false, clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0)
            };
            textStyles[key] = st;
            return st;
        }

        // ==================== 绘制基础 ====================
        private void Box(float x, float y, float w, float h, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(x * u, y * u, w * u, h * u), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void DrawTex(string path, float x, float y, float w, float h, Color? tint = null)
        {
            var t = Tex(path);
            if (t == null) return;
            var old = GUI.color; GUI.color = tint ?? Color.white;
            GUI.DrawTexture(new Rect(x * u, y * u, w * u, h * u), t, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        /// <summary>按原始宽高比绘制中文 PNG（对齐：0 左 1 中 2 右），垂直方向在 [y, y+maxH] 内居中。</summary>
        private void Sprite(string path, float x, float y, float maxW, float maxH, Color tint, int align = 0, float alpha = 1f)
        {
            var t = Tex(path);
            if (t == null) return;
            float aspect = t.width / (float)t.height;
            float w = maxW, h = w / aspect;
            if (h > maxH) { h = maxH; w = h * aspect; }
            float px = align == 1 ? x - w * 0.5f : align == 2 ? x - w : x;
            float py = y + (maxH - h) * 0.5f;
            var old = GUI.color; var c = tint; c.a = alpha; GUI.color = c;
            GUI.DrawTexture(new Rect(px * u, py * u, w * u, h * u), t, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        private void LabelSprite(string key, float x, float y, float maxW, float maxH, int align = 0, float alpha = 1f, Color? tint = null)
        {
            Sprite("UI/Labels/" + key, x, y, maxW, maxH, tint ?? Color.white, align, alpha);
        }

        private void B9(float x, float y, float w, float h, GUIStyle st, Color? tint = null)
        {
            var old = GUI.backgroundColor; GUI.backgroundColor = tint ?? Color.white;
            GUI.Box(new Rect(x * u, y * u, w * u, h * u), GUIContent.none, st);
            GUI.backgroundColor = old;
        }

        private void Card(float x, float y, float w, float h, Color? tint = null) => B9(x, y, w, h, Mathf.Min(w, h) < 52f ? cardStS : cardSt, tint);
        private void Glass(float x, float y, float w, float h, Color? tint = null) => B9(x, y, w, h, Mathf.Min(w, h) < 52f ? glassStS : glassSt, tint);
        private void Cta(float x, float y, float w, float h, Color? tint = null) => B9(x, y, w, h, Mathf.Min(w, h) < 53f ? ctaStS : ctaSt, tint);
        private void DarkBtn(float x, float y, float w, float h, Color? tint = null) => B9(x, y, w, h, Mathf.Min(w, h) < 53f ? darkStS : darkSt, tint);
        private void YellowBtn(float x, float y, float w, float h, Color? tint = null) => B9(x, y, w, h, Mathf.Min(w, h) < 53f ? yellowStS : yellowSt, tint);

        private static bool Pressed(Rect r)
        {
            Event e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition)) { e.Use(); return true; }
            return false;
        }

        private static float GlyphFactor(char ch)
        {
            if (ch == ' ' || ch == '.') return 0.36f;
            if (ch == ':') return 0.44f;
            if (ch == '/') return 0.62f;
            if (ch == '%') return 1.02f;
            return 0.92f;
        }

        private float NumWidth(string text, float h)
        {
            var t = Tex("UI/digits");
            if (t == null) return text.Length * h * 0.6f;
            float cw = (t.width / (float)GLYPHS.Length) * (h / t.height);
            float total = 0f;
            foreach (char ch in text) total += cw * GlyphFactor(ch);
            return total;
        }

        /// <summary>用数字图集绘制斜体白字（align：0 左 1 中 2 右），带柔和投影。</summary>
        private void Num(float x, float y, float h, string text, Color color, int align = 0, bool shadow = true)
        {
            var t = Tex("UI/digits");
            if (t == null || string.IsNullOrEmpty(text))
            {
                Text(x, y, 240f, h, text, Mathf.RoundToInt(h * 0.72f), color,
                    align == 1 ? TextAnchor.MiddleCenter : (align == 2 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft), false, true);
                return;
            }
            float cwPx = (t.width / (float)GLYPHS.Length) * (h * u / t.height);
            float cw = cwPx / u;
            float total = 0f;
            foreach (char ch in text) total += cw * GlyphFactor(ch);
            float px = align == 1 ? x - total * 0.5f : (align == 2 ? x - total : x);
            var old = GUI.color;
            int passes = shadow ? 2 : 1;
            for (int pass = 0; pass < passes; pass++)
            {
                bool sh = shadow && pass == 0;
                float ox = sh ? 0.055f * h : 0f, oy = sh ? 0.07f * h : 0f;
                GUI.color = sh ? new Color(0.02f, 0.04f, 0.12f, 0.55f * color.a) : color;
                float cx = px;
                foreach (char ch in text)
                {
                    int gi = GLYPHS.IndexOf(ch);
                    if (gi < 0) { cx += cw * GlyphFactor(ch); continue; }
                    // 按格宽绘制（保留字形比例），按字距推进，窄字符靠透明边距重叠
                    GUI.DrawTextureWithTexCoords(new Rect((cx + ox) * u, (y + oy) * u, cwPx, h * u), t, new Rect(gi / (float)GLYPHS.Length, 0f, 1f / GLYPHS.Length, 1f), true);
                    cx += cw * GlyphFactor(ch);
                }
            }
            GUI.color = old;
        }

        private void Text(float x, float y, float w, float h, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool narrow = false, bool bold = false, bool shadow = true)
        {
            var st = TextSt(size, anchor, narrow, bold);
            var r = new Rect(x * u, y * u, w * u, h * u);
            if (shadow)
            {
                Color sc = new Color(0.03f, 0.05f, 0.14f, 0.65f * color.a);
                st.normal.textColor = sc;
                GUI.Label(new Rect(r.x + 2f * u, r.y + 2.5f * u, r.width, r.height), text, st);
            }
            st.normal.textColor = color;
            GUI.Label(r, text, st);
        }

        private void DrawSegment(Vector2 a, Vector2 b, float thicknessPx, Color c)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.5f) return;
            Vector2 mid = (a + b) * 0.5f;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var m = GUI.matrix; var old = GUI.color;
            GUIUtility.RotateAroundPivot(ang, mid);
            GUI.color = c;
            GUI.DrawTexture(new Rect(mid.x - len * 0.5f, mid.y - thicknessPx * 0.5f, len, thicknessPx), Texture2D.whiteTexture);
            GUI.color = old;
            GUI.matrix = m;
        }

        // ==================== 主入口 ====================
        private void OnGUI()
        {
            if (gm == null) { gm = GetComponent<GameManager>(); if (gm == null) return; input = gm.input; }
            if (input == null) input = gm.input;
            u = Mathf.Max(0.45f, Screen.height / 720f);
            vw = Screen.width / u;
            vh = Screen.height / u;
            if (!Mathf.Approximately(styledU, u))
            {
                styledU = u;
                textStyles.Clear();
            }
            EnsureStyles();

            if (gm.phase == GameManager.Phase.Menu) { DrawMenu(); return; }
            DrawHud();
            if (gm.phase == GameManager.Phase.Countdown) DrawCountdown();
            if (gm.phase == GameManager.Phase.Finished) DrawResults();
            else DrawTouch();
        }

        // ==================== 大厅菜单（跑跑卡丁车：漂移 风格） ====================
        private int SelectedDriver => gm.selectedChar % GameData.KartNames.Length;

        private void DrawMenu()
        {
            int drv = SelectedDriver;
            // ---- 顶部左：品牌卡 + 副标题 ----
            Card(18f, 16f, 338f, 86f);
            Sprite("UI/logo", 18f + 22f, 16f + 14f, 294f, 58f, Color.white, 0);
            Card(18f, 110f, 436f, 44f, new Color(1.05f, 1.12f, 1.25f, 1f));
            LabelSprite("menu_sub", 18f + 16f, 110f + 11f, 404f, 23f, 0, 0.96f);

            // ---- 顶部右：信息胶囊（圈数 / 车手数） ----
            float chipW = 148f, chipX = vw - 18f - chipW;
            Card(chipX, 16f, chipW, 46f, new Color(1.1f, 1.18f, 1.35f, 1f));
            LabelSprite("lap", chipX + 14f, 29f, 36f, 18f);
            Num(chipX + 56f, 26f, 22f, gm.TotalLaps.ToString(), Ink, 0);
            LabelSprite("driver", chipX + 82f, 29f, 36f, 18f);
            Num(chipX + 122f, 26f, 22f, (gm.mode == 1 ? 1 : 6).ToString(), Ink, 0);

            // ---- 右下：选择器面板（车手 + 4 行 + 模式摘要 + 青蓝主按钮） ----
            float rw = Mathf.Min(412f, vw - 24f);
            float rx = vw - rw - 14f;
            float rowH = 56f, gap = 8f, ctaH = 84f;
            float stackH = 448f;
            float sy = vh - 14f - stackH;

            // 当前车手
            Card(rx, sy, rw, 48f, new Color(1.28f, 1.42f, 1.72f, 1f));
            LabelSprite("driver", rx + 14f, sy + 14f, 46f, 20f);
            LabelSprite("name_" + drv, rx + 70f, sy + 10f, 110f, 28f);
            Sprite("UI/glow_dot", rx + rw - 44f, sy + 15f, 18f, 18f, GameData.KartColors[drv % GameData.KartColors.Length]);

            // 四行选择器
            float ry = sy + 56f;
            DrawMenuRow(rx, ry, rw, rowH, "track", "val_track_" + gm.trackIndex, () => gm.CycleTrack(-1), () => gm.CycleTrack(1)); ry += rowH + gap;
            DrawMenuRow(rx, ry, rw, rowH, "mode", "val_mode_" + gm.mode, () => gm.CycleMode(-1), () => gm.CycleMode(1)); ry += rowH + gap;
            DrawMenuRow(rx, ry, rw, rowH, "driver", "val_driver_" + drv, () => gm.CycleCharacter(-1), () => gm.CycleCharacter(1)); ry += rowH + gap;
            DrawMenuRow(rx, ry, rw, rowH, "level", "val_level_" + gm.difficulty, () => gm.CycleDifficulty(-1), () => gm.CycleDifficulty(1)); ry += rowH + 8f;

            // 模式摘要条
            Card(rx, ry, rw, 44f, new Color(1.18f, 1.28f, 1.5f, 1f));
            LabelSprite("val_mode_" + gm.mode, rx + rw * 0.5f, ry + 11f, rw - 26f, 22f, 1, 0.95f);
            ry += 52f;

            // 开始按钮（青蓝渐变）
            Rect ctaRect = new Rect(rx * u, ry * u, rw * u, ctaH * u);
            bool ctaHover = ctaRect.Contains(Event.current.mousePosition);
            Cta(rx, ry, rw, ctaH, ctaHover ? new Color(1.08f, 1.08f, 1.08f, 1f) : Color.white);
            LabelSprite("start", rx + rw * 0.5f, ry + (ctaH - 52f) * 0.5f, 264f, 52f, 1);
            if (Pressed(ctaRect)) gm.StartRace();

            // ---- 左下：操作提示卡 ----
            bool touch = input != null && input.smallScreen;
            float hw = Mathf.Min(520f, vw - 30f - rw - 26f);
            if (hw > 240f)
            {
                string lineKey = touch ? "hint_touch" : "hint_keys";
                string gyroKey = gm.gyroOn ? "hint_gyro_on" : "hint_gyro_off";
                Card(18f, vh - 14f - 74f, hw, 74f);
                LabelSprite(lineKey, 18f + 16f, vh - 14f - 74f + 12f, hw - 32f, 22f, 0, 0.95f);
                LabelSprite(gyroKey, 18f + 16f, vh - 14f - 74f + 42f, hw - 32f, 20f, 0, gm.gyroOn ? 1f : 0.8f);
            }

        }

        private void ArrowIcon(float cx, float cy, float size, bool left, Color tint)
        {
            DrawTex("UI/btn_round_dark", cx - size * 0.5f, cy - size * 0.5f, size, size, tint);
            LabelSprite(left ? "arrow_l" : "arrow_r", cx, cy - size * 0.26f, size * 0.52f, size * 0.52f, 1);
        }

        /// <summary>选择器行：中文标签 + 白色中文当前值 + 圆形箭头（点箭头左右切换，点整行向后切换）。</summary>
        private void DrawMenuRow(float x, float y, float w, float h, string labelKey, string valueKey, System.Action onPrev, System.Action onNext)
        {
            Rect r = new Rect(x * u, y * u, w * u, h * u);
            Rect zoneL = new Rect((x + w - 120f) * u, r.y, 58f * u, r.height);
            Rect zoneR = new Rect((x + w - 62f) * u, r.y, 62f * u, r.height);
            Vector2 mp = Event.current.mousePosition;
            bool hover = r.Contains(mp);
            bool hl = zoneL.Contains(mp), hr = zoneR.Contains(mp);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && r.Contains(mp))
            {
                if (zoneL.Contains(mp)) onPrev(); else onNext();
                Event.current.Use();
            }
            if (hover) Card(x, y, w, h, new Color(1.85f, 2.05f, 2.55f, 1f)); else Card(x, y, w, h);
            LabelSprite(labelKey, x + 16f, y + (h - 24f) * 0.5f, 48f, 24f);
            float valMax = Mathf.Max(120f, w - 70f - 126f);
            LabelSprite(valueKey, x + 70f, y + (h - 26f) * 0.5f, valMax, 26f);
            float cy = y + h * 0.5f;
            Color c1 = hl ? new Color(0.55f, 0.86f, 1f, 1f) : new Color(1f, 1f, 1f, 0.95f);
            Color c2 = hr ? new Color(0.55f, 0.86f, 1f, 1f) : new Color(1f, 1f, 1f, 0.95f);
            ArrowIcon(x + w - 91f, cy, 42f, true, c1);
            ArrowIcon(x + w - 41f, cy, 42f, false, c2);
        }

        // ==================== 比赛 HUD ====================
        private void DrawHud()
        {
            var p = gm.player;
            if (p == null) return;

            // ---- 左上：名次卡 ----
            Card(16f, 16f, 146f, 70f);
            LabelSprite("pos", 28f, 24f, 44f, 18f);
            string rankStr = gm.playerRank.ToString();
            float rnH = 40f;
            Num(28f, 42f, rnH, rankStr, Ink, 0);
            float rw2 = NumWidth(rankStr, rnH);
            Num(28f + rw2 + 6f, 56f, 20f, "/" + (gm.mode == 1 ? 1 : gm.karts.Count), Muted, 0, true);

            // ---- 左上：实时排名列表 ----
            var order = new List<Kart>();
            foreach (var k in gm.karts) if (k != null && k.gameObject.activeSelf) order.Add(k);
            order.Sort((a, b) =>
            {
                if (a.finished && b.finished) return a.finishTime.CompareTo(b.finishTime);
                if (a.finished) return -1;
                if (b.finished) return 1;
                return b.s.CompareTo(a.s);
            });
            float lbY = 94f;
            float lbH = 0f;
            if (order.Count > 1)
            {
                float rowH2 = 26f;
                lbH = 12f + order.Count * rowH2;
                Card(16f, lbY, 172f, lbH);
                for (int i = 0; i < order.Count; i++)
                {
                    var k = order[i];
                    float ry2 = lbY + 6f + i * rowH2;
                    bool me = k == p;
                    if (me) Glass(22f, ry2, 160f, rowH2 - 1f, new Color(1.1f, 1.15f, 1.25f, 1f));
                    Num(30f, ry2 + 6f, 15f, (i + 1).ToString(), me ? Yellow : Muted, 0, false);
                    Sprite("UI/glow_dot", 48f, ry2 + 6f, 13f, 13f, k.color);
                    LabelSprite("name_" + (k.id % GameData.KartNames.Length), 66f, ry2 + 4f, 58f, 19f, 0, 1f, me ? Color.white : new Color(1f, 1f, 1f, 0.86f));
                    if (k.finished) LabelSprite("you", 150f, ry2 + 6f, 30f, 15f, 2, 0.9f);
                }
            }

            // ---- 左上：小地图 ----
            DrawMinimap(16f, lbY + lbH + 8f, 150f, 108f);

            // ---- 右上：圈数 + 计时 + 退出按钮 ----
            float rightEdge = vw - 16f - 46f;
            float lapX = rightEdge - 150f;
            Card(lapX, 16f, 150f, 62f);
            LabelSprite("lap", lapX + 12f, 26f, 36f, 18f);
            Num(lapX + 54f, 24f, 30f, Mathf.Min(p.lap, gm.TotalLaps) + "/" + gm.TotalLaps, Ink, 0);

            // 退出本局（返回大厅，与 Esc 等价）
            Rect exR = new Rect((vw - 16f - 38f) * u, 18f * u, 38f * u, 38f * u);
            bool exHover = exR.Contains(Event.current.mousePosition);
            DrawTex("UI/btn_round_dark", vw - 16f - 38f, 18f, 38f, 38f, exHover ? new Color(0.72f, 0.9f, 1f, 1f) : Color.white);
            LabelSprite("exit", vw - 16f - 19f, 18f + 11f, 26f, 17f, 1);
            if (Pressed(exR)) gm.BackToMenu();

            float tmX = rightEdge - 198f;
            Card(tmX, 86f, 198f, 86f);
            LabelSprite("time_used", tmX + 12f, 97f, 52f, 16f);
            Num(tmX + 182f, 94f, 22f, GameManager.FormatTime(gm.raceTime), Ink, 2);
            LabelSprite("best_lap", tmX + 12f, 136f, 52f, 16f);
            Num(tmX + 182f, 133f, 22f, gm.bestLap > 0f ? GameManager.FormatTime(gm.bestLap) : "--:--", Yellow, 2);

            // ---- 底部中央：氮气槽 + 大码表 ----
            float bw = 300f, bx = vw * 0.5f - bw * 0.5f;
            float gy = vh - 128f;
            LabelSprite("n2o", bx, gy - 24f, 34f, 15f);
            Num(bx + bw, gy - 26f, 17f, Mathf.RoundToInt(p.energy) + "%", p.energy >= 100f ? Yellow : Cyan, 2);
            DrawSpeedArc(bx, gy, bw, Mathf.Clamp01(p.energy / 100f), p.energy >= 100f);
            int kmh = Mathf.RoundToInt(p.speed * GameData.DisplaySpeedScale);
            string spStr = kmh.ToString();
            float spH = 54f;
            float spW = NumWidth(spStr, spH);
            float unitW = 46f;
            float startX = vw * 0.5f - (spW + 8f + unitW) * 0.5f;
            Color spCol = p.boostTime > 0f ? new Color(0.62f, 0.95f, 1f) : Ink;
            Num(startX, vh - 114f, spH, spStr, spCol, 0);
            LabelSprite("kmh", startX + spW + 8f, vh - 76f, unitW, 18f);

            // 桌面提示（底部中央下方）
            if (!input.smallScreen && !gm.gyroOn)
            {
                if (p.drifting) LabelSprite("drift_tip2", vw * 0.5f, vh - 48f, 220f, 22f, 1);
                else LabelSprite("drift_tip", vw * 0.5f, vh - 46f, 260f, 19f, 1, 0.9f);
            }

            // ---- 左下：体感条 / 左右触控键 ----
            if (!gm.gyroOn)
            {
                if (input.smallScreen)
                {
                    float baseY = vh - 74f;
                    input.btnLeft = HoldCircle(78f, baseY, 112f, "left", ref input.btnLeft, new Color(0.86f, 0.92f, 1f, 0.94f));
                    input.btnRight = HoldCircle(206f, baseY, 112f, "right", ref input.btnRight, new Color(0.86f, 0.92f, 1f, 0.94f));
                }
            }
            else
            {
                float gx = 16f, gy2 = vh - 104f;
                Card(gx, gy2, 300f, 88f);
                LabelSprite("gyro_tip", gx + 16f, gy2 + 10f, 104f, 22f);
                float bx0 = gx + 16f, bwid = 268f, by2 = gy2 + 44f;
                Box(bx0, by2, bwid, 10f, new Color(1f, 1f, 1f, 0.18f));
                float bar = Mathf.Clamp01(input.steer * 0.5f + 0.5f) * bwid;
                Box(bx0, by2, bar, 10f, Cyan);
                Box(bx0 + bwid * 0.5f - 1f, by2 - 3f, 2f, 16f, new Color(0.04f, 0.06f, 0.14f, 0.95f));
                LabelSprite("gyro_tip2", gx + 16f, gy2 + 60f, 268f, 18f, 0, 0.9f);
            }

            // ---- 顶部中央横幅 ----
            if (!string.IsNullOrEmpty(gm.bannerText))
            {
                if (!string.IsNullOrEmpty(gm.bannerKey))
                {
                    LabelSprite(gm.bannerKey, vw * 0.5f, 84f, 520f, 106f, 1);
                    Box(vw * 0.5f - 64f, 196f, 128f, 4f, new Color(0.4f, 0.9f, 1f, 0.9f));
                }
                else
                {
                    float bw2 = Mathf.Max(210f, gm.bannerText.Length * 20f + 56f);
                    Card(vw * 0.5f - bw2 * 0.5f, 100f, bw2, 52f);
                    Text(vw * 0.5f - bw2 * 0.5f, 100f, bw2, 52f, gm.bannerText, 22, Ink, TextAnchor.MiddleCenter, false, true);
                }
            }
        }

        /// <summary>底部氮气 / 集气槽（分段亮条）。</summary>
        private void DrawSpeedArc(float x, float y, float w, float pct, bool full)
        {
            const int segs = 24;
            float gap = 3f;
            float sw = (w - gap * (segs - 1)) / segs;
            float lit = pct * segs;
            float pulse = full ? 0.82f + 0.18f * Mathf.Sin(Time.unscaledTime * 9f) : 1f;
            for (int i = 0; i < segs; i++)
            {
                float sx = x + i * (sw + gap);
                bool on = i < Mathf.CeilToInt(lit);
                Color c = on
                    ? (full ? new Color(1f, 0.88f, 0.42f, pulse) : (pct > 0.6f ? new Color(0.55f, 0.95f, 1f, 0.98f) : new Color(0.34f, 0.8f, 1f, 0.95f)))
                    : new Color(1f, 1f, 1f, 0.26f);
                Box(sx, y, sw, 10f, c);
            }
            if (full)
            {
                Box(x - 4f, y - 3f, w + 8f, 16f, new Color(1f, 0.86f, 0.4f, 0.14f * pulse));
            }
        }

        private void DrawMinimap(float x, float y, float w, float h)
        {
            var tb = gm.trackBuilder;
            if (tb == null || tb.minimap == null || tb.minimap.Length < 2) return;
            Card(x, y, w, h);
            float pad = 13f;
            float iw = w - pad * 2f, ih = h - pad * 2f;
            var pts = tb.minimap;
            Color roadCol = new Color(0.55f, 0.9f, 1f, 0.7f);
            for (int i = 0; i < pts.Length; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % pts.Length];
                Vector2 pa = new Vector2(x + pad + a.x * iw, y + pad + a.y * ih) * u;
                Vector2 pb = new Vector2(x + pad + b.x * iw, y + pad + b.y * ih) * u;
                DrawSegment(pa, pb, 3.2f * u, roadCol);
            }
            for (int i = 0; i < gm.karts.Count; i++)
            {
                var k = gm.karts[i];
                if (k == null || !k.gameObject.activeSelf) continue;
                Vector2 mp = tb.MinimapPos(k.s);
                float px = x + pad + mp.x * iw, py = y + pad + mp.y * ih;
                float r = k == gm.player ? 6.5f : 4f;
                Sprite("UI/glow_dot", px - r, py - r, r * 2f, r * 2f, k == gm.player ? Yellow : k.color);
            }
        }

        private void DrawCountdown()
        {
            int n = Mathf.CeilToInt(gm.countdown);
            if (n > 0)
            {
                string t = n.ToString();
                float pop = 1f + Mathf.Clamp01((gm.countdown - (n - 1)) - 0.72f) * 0.35f;
                float hgt = 150f * pop;
                Num(vw * 0.5f, 168f, hgt, t, Ink, 1);
                Box(vw * 0.5f - 46f, 338f, 92f, 5f, new Color(0.42f, 0.9f, 1f, 0.9f));
            }
            else
            {
                LabelSprite("go", vw * 0.5f, 160f, 320f, 144f, 1);
                Box(vw * 0.5f - 60f, 322f, 120f, 5f, new Color(0.42f, 0.9f, 1f, 0.9f));
            }
            string hintKey = gm.gyroOn ? "gyro_count" : (input.smallScreen ? "touch_hint" : "perfect_hint");
            float hw = Mathf.Min(620f, vw - 30f);
            LabelSprite(hintKey, vw * 0.5f, 362f, Mathf.Min(460f, hw), 32f, 1);
        }

        // ==================== 结算 ====================
        private void DrawResults()
        {
            float w = Mathf.Min(700f, vw - 24f);
            float h = Mathf.Min(560f, vh - 20f);
            float x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            Box(0f, 0f, vw, vh, new Color(0.03f, 0.06f, 0.14f, 0.62f));
            Card(x, y, w, h, new Color(0.92f, 0.94f, 1f, 1f));
            Box(x + 28f, y + 20f, 4f, 24f, new Color(0.32f, 0.84f, 1f, 0.95f));
            LabelSprite("result_title", x + 42f, y + 22f, 120f, 22f);

            string titleKey = gm.mode == 1 ? "goodrun" : (gm.playerRank == 1 ? "champion" : (gm.playerRank <= 3 ? "podium" : "goodrun"));
            LabelSprite(titleKey, x + 34f, y + 50f, 420f, 88f);

            float sy = y + 148f;
            Glass(x + 30f, sy, w - 60f, 46f);
            LabelSprite("final_rank", x + 46f, sy + 14f, 76f, 18f);
            Num(x + 132f, sy + 9f, 26f, gm.playerRank + "/" + (gm.mode == 1 ? 1 : gm.karts.Count), Ink, 0);
            LabelSprite("best_lap", x + 236f, sy + 14f, 60f, 18f);
            Num(x + 306f, sy + 9f, 26f, gm.bestLap > 0f ? GameManager.FormatTime(gm.bestLap) : "--:--", Yellow, 0);
            LabelSprite("coin", x + w - 150f, sy + 14f, 40f, 18f);
            Num(x + w - 60f, sy + 9f, 26f, "x" + gm.player.coinCount, Yellow, 2);

            float ry = y + 210f;
            if (gm.resultRows != null)
            {
                for (int i = 0; i < gm.resultRows.Length; i++)
                {
                    var row = gm.resultRows[i];
                    bool me = row.player;
                    if (me) Glass(x + 28f, ry, w - 56f, 38f);
                    else Box(x + 28f, ry, w - 56f, 38f, new Color(1f, 1f, 1f, 0.06f));
                    Num(x + 58f, ry + 10f, 20f, (i + 1).ToString(), me ? Yellow : Muted, 1, me);
                    Sprite("UI/glow_dot", x + 78f, ry + 13f, 13f, 13f, GameData.KartColors[row.driver % GameData.KartColors.Length]);
                    LabelSprite("name_" + row.driver, x + 100f, ry + 8f, 76f, 24f, 0, 1f, me ? Color.white : new Color(1f, 1f, 1f, 0.9f));
                    if (me) LabelSprite("you", x + 180f, ry + 10f, 44f, 20f);
                    Num(x + w - 48f, ry + 10f, 22f, GameManager.FormatTime(row.time), me ? Color.white : Muted, 2);
                    ry += 42f;
                }
            }
            float by = y + h - 78f;
            Rect r1 = new Rect((x + 34f) * u, by * u, 300f * u, 54f * u);
            Cta(x + 34f, by, 300f, 54f, r1.Contains(Event.current.mousePosition) ? new Color(1.08f, 1.08f, 1.08f, 1f) : Color.white);
            LabelSprite("again", x + 34f + 150f, by + 14f, 160f, 30f, 1);
            if (Pressed(r1)) gm.StartRace();
            Rect r2 = new Rect((x + 356f) * u, by * u, 300f * u, 54f * u);
            DarkBtn(x + 356f, by, 300f, 54f, r2.Contains(Event.current.mousePosition) ? new Color(1.15f, 1.15f, 1.2f, 1f) : Color.white);
            LabelSprite("menu", x + 356f + 150f, by + 14f, 160f, 30f, 1);
            if (Pressed(r2)) gm.BackToMenu();
        }

        // ==================== 触控按钮 ====================
        private bool HoldCircle(float cx, float cy, float size, string labelKey, ref bool held, Color tint, bool pulse = false)
        {
            float half = size * 0.5f;
            Rect r = new Rect((cx - half) * u, (cy - half) * u, size * u, size * u);
            Event e = Event.current;
            if (e.type == EventType.MouseDown && r.Contains(e.mousePosition)) { held = true; e.Use(); }
            if (held && !Input.GetMouseButton(0)) held = false;

            if (pulse)
            {
                var og = GUI.color;
                float gs = size * (1.36f + 0.08f * Mathf.Sin(Time.unscaledTime * 9f));
                GUI.color = new Color(1f, 0.9f, 0.5f, 0.55f);
                var gt = Tex("UI/glow_dot");
                if (gt != null) GUI.DrawTexture(new Rect((cx - gs * 0.5f) * u, (cy - gs * 0.5f) * u, gs * u, gs * u), gt, ScaleMode.StretchToFill, true);
                GUI.color = og;
            }
            float press = held ? 2.5f : 0f;
            var tex = Tex("UI/btn_round");
            var old = GUI.color;
            GUI.color = held ? new Color(1f, 1f, 1f, 0.98f) : tint;
            if (tex != null) GUI.DrawTexture(new Rect(r.x, r.y + press * u, r.width, r.height), tex, ScaleMode.StretchToFill, true);
            else
            {
                GUI.color = new Color(tint.r, tint.g, tint.b, 0.72f);
                GUI.DrawTexture(new Rect(r.x, r.y + press * u, r.width, r.height), Texture2D.whiteTexture);
            }
            GUI.color = old;
            float lw = size * 0.6f, lh = size * 0.34f;
            LabelSprite(labelKey, cx, cy - lh * 0.5f + press, lw, lh, 1);
            return held;
        }

        private void DrawTouch()
        {
            if (input == null || !input.smallScreen) return;
            bool ready = gm.player != null && gm.player.energy >= 100f;
            input.btnBrake = HoldCircle(vw - 290f, vh - 70f, 82f, "brake", ref input.btnBrake, new Color(0.84f, 0.9f, 1f, 0.95f));
            input.btnNitro = HoldCircle(vw - 196f, vh - 112f, 98f, "nitro", ref input.btnNitro, new Color(0.7f, 0.92f, 1f, 0.95f), ready);
            input.btnDrift = HoldCircle(vw - 86f, vh - 76f, 124f, "drift", ref input.btnDrift, new Color(1f, 0.8f, 0.88f, 0.95f));
        }
    }
}

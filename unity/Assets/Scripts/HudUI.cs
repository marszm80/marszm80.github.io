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

        // 手感 / 过场状态（全部使用未缩放时间，暂停时依然流动）
        private float lastUnscaledTime;
        private float pauseAlpha, fade, flash;
        private float nitroPopT = 9f, rankPopT = 9f, lapPopT = 9f, resultT = 9f, goT = 9f;
        private float energyShow = -1f;
        private int lastRank = -1, lastLap = -1;
        private int dragSlider = -1;
        private float currentDt;
        private GameManager.Phase lastPhase;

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

        /// <summary>按原始宽高比绘制中文 PNG（对齐：0 左 1 中 2 右），垂直方向在 [y, y+maxH] 内居中；scale 以自身中心缩放。</summary>
        private void Sprite(string path, float x, float y, float maxW, float maxH, Color tint, int align = 0, float alpha = 1f, float scale = 1f)
        {
            var t = Tex(path);
            if (t == null) return;
            float aspect = t.width / (float)t.height;
            float w = maxW, h = w / aspect;
            if (h > maxH) { h = maxH; w = h * aspect; }
            float px = align == 1 ? x - w * 0.5f : align == 2 ? x - w : x;
            float py = y + (maxH - h) * 0.5f;
            var old = GUI.color; var c = tint; c.a = alpha; GUI.color = c;
            var m = GUI.matrix;
            if (Mathf.Abs(scale - 1f) > 0.001f)
                GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), new Vector2((px + w * 0.5f) * u, (py + h * 0.5f) * u));
            GUI.DrawTexture(new Rect(px * u, py * u, w * u, h * u), t, ScaleMode.StretchToFill, true);
            GUI.matrix = m;
            GUI.color = old;
        }

        private void LabelSprite(string key, float x, float y, float maxW, float maxH, int align = 0, float alpha = 1f, Color? tint = null, float scale = 1f)
        {
            Sprite("UI/Labels/" + key, x, y, maxW, maxH, tint ?? Color.white, align, alpha, scale);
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

        /// <summary>以 (cx, cy) 为中心缩放后绘制数字图集文字（用于名次 / 圈数 / 结算的弹跳）。</summary>
        private void NumAt(float x, float y, float h, string text, Color color, int align, float scale, float cx, float cy, bool shadow = true)
        {
            var m = GUI.matrix;
            if (Mathf.Abs(scale - 1f) > 0.001f)
                GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), new Vector2(cx * u, cy * u));
            Num(x, y, h, text, color, align, shadow);
            GUI.matrix = m;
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

        // ==================== 手感 / 过场 API（由 GameManager 调用） ====================
        /// <summary>场景切换时的 0.3s 暗场淡入。</summary>
        public void Transition() { fade = 1f; }

        /// <summary>里程碑瞬间的白色闪屏（0..1）。</summary>
        public void Flash(float a) { flash = Mathf.Max(flash, a); }

        /// <summary>氮气充满时的槽体弹跳脉冲。</summary>
        public void PulseNitro() { nitroPopT = 0f; }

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

            // 未缩放时间推进过场 / 暂停 / 弹跳（Time.timeScale=0 时依然流动）
            float now = Time.unscaledTime;
            // 低帧率下也按真实秒数推进过场，避免暗场 / 暂停淡出被拖慢
            float udt = Mathf.Clamp(now - lastUnscaledTime, 0f, 0.25f);
            lastUnscaledTime = now;
            currentDt = udt;
            fade = Mathf.MoveTowards(fade, 0f, udt / 0.3f);
            flash = Mathf.MoveTowards(flash, 0f, udt / 0.38f);
            pauseAlpha = Mathf.MoveTowards(pauseAlpha, gm.paused ? 1f : 0f, udt / 0.2f);
            nitroPopT += udt;
            lapPopT += udt;
            if (gm.phase != lastPhase)
            {
                if (lastPhase == GameManager.Phase.Countdown && gm.phase == GameManager.Phase.Racing) goT = 0f;
                lastPhase = gm.phase;
                if (gm.phase == GameManager.Phase.Finished) resultT = 0f;
                if (gm.phase == GameManager.Phase.Countdown) { lastRank = -1; lastLap = -1; energyShow = -1f; }
            }
            if (gm.phase == GameManager.Phase.Finished) resultT += udt;
            goT += udt;

            if (gm.phase == GameManager.Phase.Menu)
            {
                DrawMenu();
                DrawOverlays();
                return;
            }
            if (gm.phase == GameManager.Phase.Racing || gm.phase == GameManager.Phase.Countdown)
            {
                if (lastRank != gm.playerRank) { lastRank = gm.playerRank; rankPopT = 0f; }
                if (gm.player != null && lastLap != gm.player.lap) { lastLap = gm.player.lap; lapPopT = 0f; }
            }
            rankPopT += udt;
            DrawHud();
            if (gm.phase == GameManager.Phase.Countdown) DrawCountdown();
            if (gm.phase == GameManager.Phase.Racing && goT < 0.8f) DrawGo();
            if (gm.phase == GameManager.Phase.Finished) DrawResults();
            else if (!gm.paused) DrawTouch();
            DrawFloatingTexts();
            if (gm.paused || pauseAlpha > 0.01f) DrawPause();
            DrawOverlays();
        }

        private void DrawOverlays()
        {
            if (fade > 0.001f) Box(0f, 0f, vw, vh, new Color(0.03f, 0.06f, 0.14f, Ease.OutCubic(fade)));
            if (flash > 0.001f) Box(0f, 0f, vw, vh, new Color(1f, 0.98f, 0.92f, Ease.OutCubic(flash) * 0.5f));
        }

        /// <summary>世界坐标 → 虚拟 HUD 坐标，绘制从车身飘起的 "+能量 / +加速" 反馈字。</summary>
        private void DrawFloatingTexts()
        {
            if (gm.floatTexts.Count == 0 || gm.cam == null) return;
            for (int i = 0; i < gm.floatTexts.Count; i++)
            {
                var ft = gm.floatTexts[i];
                float k = Mathf.Clamp01(ft.t / Mathf.Max(0.01f, ft.dur));
                Vector3 sp = gm.cam.WorldToScreenPoint(ft.world + Vector3.up * (1.0f * Ease.OutCubic(k)));
                if (sp.z <= 0.1f) continue;
                float x = sp.x / u, y = (Screen.height - sp.y) / u;
                float alpha = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
                float sc = 0.65f + 0.5f * Ease.OutBack(Mathf.Clamp01(k / 0.24f)) - 0.12f * k;
                bool boost = ft.key == "pop_boost";
                float hgt = boost ? 40f : 34f;
                LabelSprite(ft.key, x, y - hgt * 0.5f, hgt * 3.6f, hgt, 1, Mathf.Clamp01(alpha), null, sc);
            }
        }

        // ==================== 大厅菜单（跑跑卡丁车：漂移 风格） ====================
        private int SelectedDriver => gm.selectedChar % GameData.KartNames.Length;

        private void DrawMenu()
        {
            int drv = SelectedDriver;
            float chipW = 148f, chipX = vw - 18f - chipW;
            // ---- 顶部左：品牌卡 + 副标题（窄竖屏自动收窄，不与右侧信息胶囊重叠） ----
            float logoW = Mathf.Max(200f, Mathf.Min(338f, chipX - 12f - 18f));
            Card(18f, 16f, logoW, 86f);
            Sprite("UI/logo", 18f + 22f, 16f + 14f, logoW - 44f, 58f, Color.white, 0);
            float subW = Mathf.Max(260f, Mathf.Min(436f, vw - 36f));
            Card(18f, 110f, subW, 44f, new Color(1.05f, 1.12f, 1.25f, 1f));
            LabelSprite("menu_sub", 18f + 16f, 110f + 11f, subW - 32f, 23f, 0, 0.96f);

            // ---- 顶部右：信息胶囊（圈数 / 车手数） ----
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

            // 窄画布（手机竖屏 / 竖屏窗口）使用分区紧凑布局，横屏沿用左侧信息塔
            bool compact = vw < 860f;
            bool small = input != null && input.smallScreen;
            string rankStr = gm.playerRank.ToString();
            float rPop = 1f + 0.4f * Ease.Pulse(Mathf.Clamp01(rankPopT / 0.3f));
            float lPop = 1f + 0.32f * Ease.Pulse(Mathf.Clamp01(lapPopT / 0.32f));
            int totalKarts = gm.mode == 1 ? 1 : gm.karts.Count;

            // 实时排名列表
            var order = new List<Kart>();
            foreach (var k in gm.karts) if (k != null && k.gameObject.activeSelf) order.Add(k);
            order.Sort((a, b) =>
            {
                if (a.finished && b.finished) return a.finishTime.CompareTo(b.finishTime);
                if (a.finished) return -1;
                if (b.finished) return 1;
                return b.s.CompareTo(a.s);
            });

            // 氮气槽平滑值与充满状态
            if (energyShow < 0f || Mathf.Abs(energyShow - p.energy) > 55f) energyShow = p.energy;
            else energyShow = Mathf.Lerp(energyShow, p.energy, 1f - Mathf.Exp(-currentDt * 10f));
            bool full = p.energy >= 100f;
            float nPop = 1f + 0.45f * Ease.Pulse(Mathf.Clamp01(nitroPopT / 0.36f));
            int kmh = Mathf.RoundToInt(p.speed * GameData.DisplaySpeedScale);
            string kmhStr = kmh.ToString();
            Color spCol = p.boostTime > 0f ? new Color(0.62f, 0.95f, 1f) : Ink;

            // 顶部右侧暂停 / 退出按钮（小屏放大为易点按尺寸；紧凑模式更贴边并随宽度收窄）
            bool tight = compact && vw < 500f;
            float btnS = small ? (compact ? (tight ? 56f : 62f) : 74f) : 38f;
            float btnGap = small ? (compact ? (tight ? 6f : 8f) : 10f) : 8f;
            float btnY = small ? (compact ? 10f : 12f) : 18f;
            float edge = compact ? 8f : 16f;
            float exX = vw - edge - btnS;
            float paX = exX - btnGap - btnS;
            float hitPad = small ? 5f : 3f;
            float hitS = btnS + hitPad * 2f;
            float labW = btnS * 0.7f, labH = btnS * 0.42f;

            if (compact)
            {
                // ============ 紧凑竖屏 HUD：顶部三卡一排 / 数据分左右列 / 码表居中于底部空域 ============
                float topH = 58f, rankX = 8f;
                float rankW = tight ? 86f : 94f;
                float lapW = tight ? 68f : 74f;
                float lapX = rankX + rankW + 6f;
                float tmX = lapX + lapW + 6f;
                float tmW = Mathf.Max(80f, paX - 8f - tmX);

                Card(rankX, 10f, rankW, topH);
                LabelSprite("pos", rankX + 8f, 15f, 30f, 13f);
                float rnH = 26f;
                NumAt(rankX + 8f, 32f, rnH, rankStr, gm.playerRank == 1 ? Yellow : Ink, 0, rPop, rankX + 17f, 45f);
                Num(rankX + rankW - 8f, 44f, 14f, "/" + totalKarts, Muted, 2, true);

                Card(lapX, 10f, lapW, topH);
                LabelSprite("lap", lapX + 7f, 15f, 24f, 12f);
                NumAt(lapX + 7f, 33f, 22f, Mathf.Min(p.lap, gm.TotalLaps) + "/" + gm.TotalLaps, Ink, 0, lPop, lapX + 26f, 44f);

                Card(tmX, 10f, tmW, topH);
                float tLab = tmW >= 124f ? 38f : (tmW >= 110f ? 28f : 22f);
                float tNumH = tmW >= 110f ? 16f : 14f;
                LabelSprite("time_used", tmX + 6f, 14f, tLab, 13f);
                Num(tmX + tmW - 6f, 13f, tNumH, GameManager.FormatTime(gm.raceTime), Ink, 2);
                LabelSprite("best_lap", tmX + 6f, 38f, tLab, 13f);
                Num(tmX + tmW - 6f, 37f, tNumH, gm.bestLap > 0f ? GameManager.FormatTime(gm.bestLap) : "--:--", Yellow, 2);

                // 左列：实时排名列表（紧凑行高）
                float lbY = 74f;
                float lbH = 0f;
                if (order.Count > 1)
                {
                    float rowH2 = 22f;
                    lbH = 10f + order.Count * rowH2;
                    Card(8f, lbY, 142f, lbH);
                    for (int i = 0; i < order.Count; i++)
                    {
                        var k = order[i];
                        float ry2 = lbY + 5f + i * rowH2;
                        bool me = k == p;
                        if (me) Glass(13f, ry2, 132f, rowH2 - 1f, new Color(1.1f, 1.15f, 1.25f, 1f));
                        Num(19f, ry2 + 4f, 14f, (i + 1).ToString(), me ? Yellow : Muted, 0, false);
                        Sprite("UI/glow_dot", 35f, ry2 + 5f, 11f, 11f, k.color);
                        LabelSprite("name_" + (k.id % GameData.KartNames.Length), 50f, ry2 + 3f, 50f, 17f, 0, 1f, me ? Color.white : new Color(1f, 1f, 1f, 0.86f));
                        if (k.finished) LabelSprite("you", 116f, ry2 + 4f, 26f, 14f, 2, 0.9f);
                    }
                }
                // 右列：小地图（暂停 / 退出按钮正下方）
                DrawMinimap(vw - 152f, 80f, 142f, 98f);

                DrawPauseExitButtons(paX, exX, btnY, btnS, hitPad, hitS, labW, labH);

                // 底部中央：码表 + 氮气槽（位于左右触控区上方的空域，不压任何按钮）
                float bw = Mathf.Min(210f, vw - 190f);
                float bx = vw * 0.5f - bw * 0.5f;
                float gy = vh - 190f;
                LabelSprite("n2o", bx, gy - 25f, 34f, 15f);
                Num(bx + bw, gy - 27f, 16f, Mathf.RoundToInt(energyShow) + "%", full ? Yellow : Cyan, 2);
                DrawSpeedArc(bx, gy, bw, Mathf.Clamp01(energyShow / 100f), full, nPop);
                if (full)
                {
                    float wob = Mathf.Sin(Time.unscaledTime * 6.2f);
                    LabelSprite("nitro_full", vw * 0.5f, vh - 308f + wob * 2.5f, 186f, 30f, 1, 0.82f + 0.18f * Mathf.Abs(wob), null, nPop);
                }
                float spH = 46f;
                float spW = NumWidth(kmhStr, spH);
                float unitW = 40f;
                float startX = vw * 0.5f - (spW + 6f + unitW) * 0.5f;
                float spY = vh - 264f;
                Num(startX, spY, spH, kmhStr, spCol, 0);
                LabelSprite("kmh", startX + spW + 6f, spY + 24f, unitW, 16f);

                // 左下：左右触控键（无陀螺仪）或体感条
                if (!gm.gyroOn)
                {
                    if (small)
                    {
                        input.btnLeft = HoldCircle(48f, vh - 54f, 84f, "left", ref input.btnLeft, new Color(0.86f, 0.92f, 1f, 0.94f));
                        input.btnRight = HoldCircle(136f, vh - 54f, 84f, "right", ref input.btnRight, new Color(0.86f, 0.92f, 1f, 0.94f));
                    }
                }
                else
                {
                    float gx = 8f, gy2 = vh - 92f, gw = 196f;
                    Card(gx, gy2, gw, 82f);
                    LabelSprite("gyro_tip", gx + 12f, gy2 + 9f, 90f, 19f);
                    float bx0 = gx + 12f, bwid = gw - 24f, by2 = gy2 + 40f;
                    Box(bx0, by2, bwid, 9f, new Color(1f, 1f, 1f, 0.18f));
                    Box(bx0, by2, Mathf.Clamp01(input.steer * 0.5f + 0.5f) * bwid, 9f, Cyan);
                    Box(bx0 + bwid * 0.5f - 1f, by2 - 3f, 2f, 15f, new Color(0.04f, 0.06f, 0.14f, 0.95f));
                    LabelSprite("gyro_tip2", gx + 12f, gy2 + 55f, bwid, 16f, 0, 0.9f);
                }
            }
            else
            {
                // ============ 横屏 HUD：左上信息塔 + 右上圈数 / 计时 + 底部中央码表 ============
                Card(16f, 16f, 146f, 70f);
                LabelSprite("pos", 28f, 24f, 44f, 18f);
                float rnH = 40f;
                NumAt(28f, 42f, rnH, rankStr, gm.playerRank == 1 ? Yellow : Ink, 0, rPop, 39f, 62f);
                float rw2 = NumWidth(rankStr, rnH);
                Num(28f + rw2 + 6f, 56f, 20f, "/" + totalKarts, Muted, 0, true);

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
                DrawMinimap(16f, lbY + lbH + 8f, 150f, 108f);

                float rightEdge = vw - 16f - btnS * 2f - btnGap - 10f;
                float lapX = rightEdge - 150f;
                Card(lapX, 16f, 150f, 62f);
                LabelSprite("lap", lapX + 12f, 26f, 36f, 18f);
                NumAt(lapX + 54f, 24f, 30f, Mathf.Min(p.lap, gm.TotalLaps) + "/" + gm.TotalLaps, Ink, 0, lPop, lapX + 76f, 39f);

                DrawPauseExitButtons(paX, exX, btnY, btnS, hitPad, hitS, labW, labH);

                float tmX = rightEdge - 198f;
                Card(tmX, 86f, 198f, 86f);
                LabelSprite("time_used", tmX + 12f, 97f, 52f, 16f);
                Num(tmX + 182f, 94f, 22f, GameManager.FormatTime(gm.raceTime), Ink, 2);
                LabelSprite("best_lap", tmX + 12f, 136f, 52f, 16f);
                Num(tmX + 182f, 133f, 22f, gm.bestLap > 0f ? GameManager.FormatTime(gm.bestLap) : "--:--", Yellow, 2);

                float bw = 300f, bx = vw * 0.5f - bw * 0.5f;
                float gy = vh - 128f;
                LabelSprite("n2o", bx, gy - 24f, 34f, 15f);
                Num(bx + bw, gy - 26f, 17f, Mathf.RoundToInt(energyShow) + "%", full ? Yellow : Cyan, 2);
                DrawSpeedArc(bx, gy, bw, Mathf.Clamp01(energyShow / 100f), full, nPop);
                if (full)
                {
                    float wob = Mathf.Sin(Time.unscaledTime * 6.2f);
                    LabelSprite("nitro_full", vw * 0.5f, gy - 66f + wob * 2.5f, 200f, 34f, 1, 0.82f + 0.18f * Mathf.Abs(wob), null, nPop);
                }
                float spH = 54f;
                float spW = NumWidth(kmhStr, spH);
                float unitW = 46f;
                float startX = vw * 0.5f - (spW + 8f + unitW) * 0.5f;
                Num(startX, vh - 114f, spH, kmhStr, spCol, 0);
                LabelSprite("kmh", startX + spW + 8f, vh - 76f, unitW, 18f);

                if (!input.smallScreen && !gm.gyroOn)
                {
                    if (p.drifting) LabelSprite("drift_tip2", vw * 0.5f, vh - 48f, 220f, 22f, 1);
                    else LabelSprite("drift_tip", vw * 0.5f, vh - 46f, 260f, 19f, 1, 0.9f);
                }

                // 左下：体感条 / 左右触控键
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
                    Box(bx0, by2, Mathf.Clamp01(input.steer * 0.5f + 0.5f) * bwid, 10f, Cyan);
                    Box(bx0 + bwid * 0.5f - 1f, by2 - 3f, 2f, 16f, new Color(0.04f, 0.06f, 0.14f, 0.95f));
                    LabelSprite("gyro_tip2", gx + 16f, gy2 + 60f, 268f, 18f, 0, 0.9f);
                }
            }

            // ---- 顶部中央横幅（OutBack 弹出 + 柔光条展开 + 末尾淡出） ----
            if (!string.IsNullOrEmpty(gm.bannerText))
            {
                float dur = Mathf.Max(0.01f, gm.bannerDur);
                float bt = dur - gm.bannerTime;
                float inK = Mathf.Clamp01(bt / 0.26f);
                float outK = Mathf.Clamp01(gm.bannerTime / 0.24f);
                float sc = 0.55f + 0.45f * Ease.OutBack(inK) + 0.015f * Mathf.Sin(Time.unscaledTime * 9f);
                float ba = Mathf.Min(1f, outK);
                if (!string.IsNullOrEmpty(gm.bannerKey))
                {
                    float gHalf = Mathf.Min(290f, vw * 0.42f) * Mathf.Clamp01(inK);
                    Box(vw * 0.5f - gHalf, 140f, gHalf * 2f, 18f, new Color(0.05f, 0.12f, 0.3f, 0.26f * ba));
                    LabelSprite(gm.bannerKey, vw * 0.5f, 84f, Mathf.Min(520f, vw * 0.9f), 106f, 1, ba, null, sc);
                    Box(vw * 0.5f - 64f * Mathf.Clamp01(inK), 196f, 128f * Mathf.Clamp01(inK), 4f, new Color(0.4f, 0.9f, 1f, 0.9f * ba));
                }
                else
                {
                    float bwBase = Mathf.Min(Mathf.Max(210f, gm.bannerText.Length * 20f + 56f), vw - 24f);
                    float bw2 = bwBase * sc;
                    float bh2 = 52f * sc;
                    Card(vw * 0.5f - bw2 * 0.5f, 100f + (52f - bh2) * 0.5f, bw2, bh2);
                    Text(vw * 0.5f - bw2 * 0.5f, 100f + (52f - bh2) * 0.5f, bw2, bh2, gm.bannerText, 22, Ink, TextAnchor.MiddleCenter, false, true);
                }
            }
        }

        /// <summary>右上角圆形暂停 / 退出按钮（两种布局共用）。</summary>
        private void DrawPauseExitButtons(float paX, float exX, float btnY, float btnS, float hitPad, float hitS, float labW, float labH)
        {
            Rect paR = new Rect((paX - hitPad) * u, (btnY - hitPad + 4f) * u, hitS * u, hitS * u);
            bool paHover = paR.Contains(Event.current.mousePosition) && !gm.paused;
            DrawTex("UI/btn_round_dark", paX, btnY, btnS, btnS, paHover ? new Color(0.72f, 0.9f, 1f, 1f) : Color.white);
            LabelSprite("pause", paX + btnS * 0.5f, btnY + (btnS - labH) * 0.5f - 1f, labW, labH, 1);
            if (!gm.paused && Pressed(paR)) gm.TogglePause();
            Rect exR = new Rect((exX - hitPad) * u, (btnY - hitPad + 4f) * u, hitS * u, hitS * u);
            bool exHover = exR.Contains(Event.current.mousePosition) && !gm.paused;
            DrawTex("UI/btn_round_dark", exX, btnY, btnS, btnS, exHover ? new Color(0.72f, 0.9f, 1f, 1f) : Color.white);
            LabelSprite("exit", exX + btnS * 0.5f, btnY + (btnS - labH) * 0.5f - 1f, labW, labH, 1);
            if (!gm.paused && Pressed(exR)) gm.BackToMenu();
        }

        /// <summary>底部氮气 / 集气槽（分段亮条）；pulse 为整条槽体的弹跳缩放。</summary>
        private void DrawSpeedArc(float x, float y, float w, float pct, bool full, float pop = 1f)
        {
            const int segs = 24;
            float gap = 3f;
            float sw = (w - gap * (segs - 1)) / segs;
            float lit = pct * segs;
            float pulse = full ? 0.82f + 0.18f * Mathf.Sin(Time.unscaledTime * 9f) : 1f;
            float cy = y + 5f;
            var m = GUI.matrix;
            if (Mathf.Abs(pop - 1f) > 0.001f) GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), new Vector2((x + w * 0.5f) * u, cy * u));
            if (full)
            {
                Box(x - 4f, y - 3f, w + 8f, 16f, new Color(1f, 0.86f, 0.4f, 0.14f * pulse));
            }
            for (int i = 0; i < segs; i++)
            {
                float sx = x + i * (sw + gap);
                bool on = i < Mathf.CeilToInt(lit);
                Color c = on
                    ? (full ? new Color(1f, 0.88f, 0.42f, pulse) : (pct > 0.6f ? new Color(0.55f, 0.95f, 1f, 0.98f) : new Color(0.34f, 0.8f, 1f, 0.95f)))
                    : new Color(1f, 1f, 1f, 0.26f);
                Box(sx, y, sw, 10f, c);
            }
            GUI.matrix = m;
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
            // 倒计时缓冲 0.25s 仅在 GO 前留白，数字始终 3→2→1（避免出现 "4"）
            int n = Mathf.Clamp(Mathf.CeilToInt(gm.countdown), 1, 3);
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

        /// <summary>起步瞬间的 "GO!" 弹出字（OutBack 放大 + 末尾淡出）。</summary>
        private void DrawGo()
        {
            float inK = Mathf.Clamp01(goT / 0.2f);
            float outK = Mathf.Clamp01((0.8f - goT) / 0.28f);
            float sc = 0.55f + 0.45f * Ease.OutBack(inK);
            LabelSprite("go", vw * 0.5f, 236f, 300f, 104f, 1, Mathf.Min(1f, outK), null, sc);
            float bw = 150f * Mathf.Clamp01(inK);
            Box(vw * 0.5f - bw * 0.5f, 340f, bw, 4f, new Color(0.4f, 0.9f, 1f, 0.85f * Mathf.Min(1f, outK)));
        }

        // ==================== 结算 ====================
        private void DrawResults()
        {
            float w = Mathf.Min(700f, vw - 24f);
            bool narrow = w < 600f;
            float h = Mathf.Min(560f, vh - 20f);
            float x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            Box(0f, 0f, vw, vh, new Color(0.03f, 0.06f, 0.14f, 0.62f));
            Card(x, y, w, h, new Color(0.92f, 0.94f, 1f, 1f));
            Box(x + 28f, y + 20f, 4f, 24f, new Color(0.32f, 0.84f, 1f, 0.95f));
            LabelSprite("result_title", x + 42f, y + 22f, 120f, 22f);

            string titleKey = gm.mode == 1 ? "goodrun" : (gm.playerRank == 1 ? "champion" : (gm.playerRank <= 3 ? "podium" : "goodrun"));
            float titleSc = 0.72f + 0.28f * Ease.OutBack(Mathf.Clamp01(resultT / 0.34f));
            LabelSprite(titleKey, x + 34f, y + 50f, Mathf.Min(420f, w - 68f), 88f, 0, 1f, null, titleSc);

            float sy = y + 148f;
            float sumX = narrow ? 22f : 30f;
            float sumW = w - sumX * 2f;
            float sumH = narrow ? 74f : 46f;
            Glass(x + sumX, sy, sumW, sumH);
            if (narrow)
            {
                // 窄竖屏：摘要拆两行，避免名次 / 最快圈 / 金币互相挤压
                LabelSprite("final_rank", x + sumX + 14f, sy + 12f, 62f, 17f);
                float fpPop = 1f + 0.35f * Ease.Pulse(Mathf.Clamp01((resultT - 0.18f) / 0.34f));
                NumAt(x + sumX + 86f, sy + 9f, 22f, gm.playerRank + "/" + (gm.mode == 1 ? 1 : gm.karts.Count), gm.playerRank == 1 ? Yellow : Ink, 0, fpPop, x + sumX + 104f, sy + 20f);
                LabelSprite("coin", x + sumX + sumW - 112f, sy + 12f, 36f, 17f);
                Num(x + sumX + sumW - 14f, sy + 9f, 22f, "x" + gm.player.coinCount, Yellow, 2);
                LabelSprite("best_lap", x + sumX + 14f, sy + 44f, 62f, 17f);
                Num(x + sumX + 86f, sy + 41f, 22f, gm.bestLap > 0f ? GameManager.FormatTime(gm.bestLap) : "--:--", Yellow, 0);
            }
            else
            {
                LabelSprite("final_rank", x + 46f, sy + 14f, 76f, 18f);
                float fpPop = 1f + 0.35f * Ease.Pulse(Mathf.Clamp01((resultT - 0.18f) / 0.34f));
                NumAt(x + 132f, sy + 9f, 26f, gm.playerRank + "/" + (gm.mode == 1 ? 1 : gm.karts.Count), gm.playerRank == 1 ? Yellow : Ink, 0, fpPop, x + 132f + 28f, sy + 9f + 13f);
                LabelSprite("best_lap", x + 236f, sy + 14f, 60f, 18f);
                Num(x + 306f, sy + 9f, 26f, gm.bestLap > 0f ? GameManager.FormatTime(gm.bestLap) : "--:--", Yellow, 0);
                LabelSprite("coin", x + w - 150f, sy + 14f, 40f, 18f);
                Num(x + w - 60f, sy + 9f, 26f, "x" + gm.player.coinCount, Yellow, 2);
            }

            float rowStep = narrow ? 33f : 42f;
            float rowH = narrow ? 30f : 38f;
            float ry = sy + sumH + (narrow ? 8f : 16f);
            if (gm.resultRows != null)
            {
                for (int i = 0; i < gm.resultRows.Length; i++)
                {
                    var row = gm.resultRows[i];
                    bool me = row.player;
                    if (me) Glass(x + 28f, ry, w - 56f, rowH);
                    else Box(x + 28f, ry, w - 56f, rowH, new Color(1f, 1f, 1f, 0.06f));
                    float ty = ry + (rowH - 20f) * 0.5f;
                    Num(x + 58f, ty, narrow ? 17f : 20f, (i + 1).ToString(), me ? Yellow : Muted, 1, me);
                    Sprite("UI/glow_dot", x + 78f, ty + 4f, 13f, 13f, GameData.KartColors[row.driver % GameData.KartColors.Length]);
                    LabelSprite("name_" + row.driver, x + 100f, ty, 76f, narrow ? 21f : 24f, 0, 1f, me ? Color.white : new Color(1f, 1f, 1f, 0.9f));
                    if (me) LabelSprite("you", x + 180f, ty + 2f, 44f, narrow ? 17f : 20f);
                    Num(x + w - 48f, ty, narrow ? 19f : 22f, GameManager.FormatTime(row.time), me ? Color.white : Muted, 2);
                    ry += rowStep;
                }
            }
            float btnH = narrow ? 46f : 54f;
            Vector2 mp = Event.current != null ? Event.current.mousePosition : Vector2.zero;
            if (narrow)
            {
                // 窄竖屏：主 / 次按钮上下堆叠，保证至少 44px 触控高度
                float by1 = y + h - 16f - btnH * 2f - 8f;
                Rect r1 = new Rect((x + 22f) * u, by1 * u, (w - 44f) * u, btnH * u);
                Cta(x + 22f, by1, w - 44f, btnH, r1.Contains(mp) ? new Color(1.08f, 1.08f, 1.08f, 1f) : Color.white);
                LabelSprite("again", x + w * 0.5f, by1 + (btnH - 30f) * 0.5f, 174f, 30f, 1);
                if (Pressed(r1)) gm.StartRace();
                float by2 = by1 + btnH + 8f;
                Rect r2 = new Rect((x + 22f) * u, by2 * u, (w - 44f) * u, btnH * u);
                DarkBtn(x + 22f, by2, w - 44f, btnH, r2.Contains(mp) ? new Color(1.35f, 1.45f, 1.7f, 1f) : new Color(1.02f, 1.08f, 1.25f, 1f));
                LabelSprite("menu", x + w * 0.5f, by2 + (btnH - 30f) * 0.5f, 174f, 30f, 1);
                if (Pressed(r2)) gm.BackToMenu();
            }
            else
            {
                float by = y + h - 78f;
                Rect r1 = new Rect((x + 34f) * u, by * u, 300f * u, 54f * u);
                Cta(x + 34f, by, 300f, 54f, r1.Contains(mp) ? new Color(1.08f, 1.08f, 1.08f, 1f) : Color.white);
                LabelSprite("again", x + 34f + 150f, by + 14f, 160f, 30f, 1);
                if (Pressed(r1)) gm.StartRace();
                Rect r2 = new Rect((x + 356f) * u, by * u, 300f * u, 54f * u);
                DarkBtn(x + 356f, by, 300f, 54f, r2.Contains(mp) ? new Color(1.15f, 1.15f, 1.2f, 1f) : Color.white);
                LabelSprite("menu", x + 356f + 150f, by + 14f, 160f, 30f, 1);
                if (Pressed(r2)) gm.BackToMenu();
            }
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

        // ==================== 暂停面板 ====================
        /// <summary>暂停遮罩（深蓝压暗）+ 居中卡片：标题、音乐 / 音效滑杆、继续 / 再来一局 / 返回大厅。</summary>
        private void DrawPause()
        {
            float a = pauseAlpha;
            Box(0f, 0f, vw, vh, new Color(0.03f, 0.05f, 0.13f, 0.68f * a));
            bool live = gm.paused && a > 0.5f && Event.current != null;
            bool small = input != null && input.smallScreen;
            float w = Mathf.Min(small ? 620f : 520f, vw - 28f);
            float h = small ? 520f : 434f;
            float x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            Card(x, y, w, h, new Color(0.92f, 0.95f, 1.02f, 1f));
            float tsc = 0.72f + 0.28f * Ease.OutBack(a);
            float yTitle = y + (small ? 24f : 18f);
            float titleH = small ? 100f : 90f;
            LabelSprite("pause", x + w * 0.5f, yTitle, small ? 310f : 260f, titleH, 1, 1f, null, tsc);
            float yDiv = yTitle + titleH + 12f;
            Box(x + w * 0.5f - 34f, yDiv, 68f, 4f, new Color(0.32f, 0.84f, 1f, 0.95f));

            float padX = small ? 42f : 34f;
            float rowH = small ? 56f : 50f;
            float yS1 = yDiv + (small ? 16f : 14f);
            Slider(x + padX, yS1, w - padX * 2f, "music", 1, AudioHooks.MusicGain, v => AudioHooks.SetMusicGain(v), live);
            Slider(x + padX, yS1 + rowH, w - padX * 2f, "sfx", 2, AudioHooks.SfxGain, v => AudioHooks.SetSfxGain(v), live);

            Vector2 mp = Event.current != null ? Event.current.mousePosition : Vector2.zero;
            float yResume = yS1 + rowH * 2f + (small ? 24f : 16f);
            float hResume = small ? 76f : 64f;
            Rect r1 = new Rect((x + padX) * u, yResume * u, (w - padX * 2f) * u, hResume * u);
            Cta(x + padX, yResume, w - padX * 2f, hResume, r1.Contains(mp) && live ? new Color(1.08f, 1.08f, 1.08f, 1f) : Color.white);
            LabelSprite("resume", x + w * 0.5f, yResume + (hResume - (small ? 48f : 40f)) * 0.5f, small ? 290f : 240f, small ? 48f : 40f, 1);
            if (live && Pressed(r1)) gm.TogglePause();

            float halfW = (w - padX * 2f - 12f) * 0.5f;
            float yAgain = yResume + hResume + (small ? 14f : 16f);
            float hAgain = small ? 74f : 58f;
            Rect r2 = new Rect((x + padX) * u, yAgain * u, halfW * u, hAgain * u);
            DarkBtn(x + padX, yAgain, halfW, hAgain, r2.Contains(mp) && live ? new Color(1.35f, 1.45f, 1.7f, 1f) : new Color(1.02f, 1.08f, 1.25f, 1f));
            LabelSprite("again", x + padX + halfW * 0.5f, yAgain + (hAgain - (small ? 40f : 32f)) * 0.5f, small ? 230f : 190f, small ? 40f : 32f, 1);
            if (live && Pressed(r2)) gm.StartRace();

            float x3 = x + padX + halfW + 12f;
            Rect r3 = new Rect(x3 * u, yAgain * u, halfW * u, hAgain * u);
            DarkBtn(x3, yAgain, halfW, hAgain, r3.Contains(mp) && live ? new Color(1.35f, 1.45f, 1.7f, 1f) : new Color(1.02f, 1.08f, 1.25f, 1f));
            LabelSprite("lobby", x3 + halfW * 0.5f, yAgain + (hAgain - (small ? 40f : 32f)) * 0.5f, small ? 230f : 190f, small ? 40f : 32f, 1);
            if (live && Pressed(r3)) gm.BackToMenu();

            Text(x, y + h - 32f, w, 20f, "ESC / P", small ? 15 : 13, new Color(0.62f, 0.7f, 0.9f, 0.9f), TextAnchor.MiddleCenter, false, true, false);
        }

        /// <summary>音量滑杆：点按或拖动调整 0..100%，就地回调 AudioHooks 静态增益层。</summary>
        private void Slider(float x, float y, float w, string labelKey, int id, float val, System.Action<float> onChange, bool live)
        {
            LabelSprite(labelKey, x, y + 8f, 62f, 26f);
            float tx = x + 78f, tw = w - 78f - 62f;
            float cy = y + 21f;
            Rect hit = new Rect(tx * u, (y + 2f) * u, tw * u, 38f * u);
            Event e = Event.current;
            if (live && e != null && e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition))
            {
                dragSlider = id;
                e.Use();
            }
            if (dragSlider == id)
            {
                if (live && Input.GetMouseButton(0) && e != null)
                {
                    float mx = e.mousePosition.x / u;
                    float nv = Mathf.Clamp01((mx - tx) / tw);
                    if (Mathf.Abs(nv - val) > 0.002f && (e.type == EventType.MouseDrag || e.type == EventType.MouseDown || e.type == EventType.Repaint))
                    {
                        val = nv;
                        onChange(nv);
                    }
                }
                else dragSlider = -1;
            }
            Card(tx, cy - 9f, tw, 18f, new Color(0.52f, 0.6f, 0.82f, 1f));
            float fillW = Mathf.Max(0f, (tw - 6f) * val);
            if (fillW > 0.5f) Box(tx + 3f, cy - 3f, fillW, 6f, new Color(0.36f, 0.86f, 1f, 0.98f));
            float kx = tx + 3f + (tw - 6f) * val;
            Sprite("UI/glow_dot", kx - 11f, cy - 11f, 22f, 22f, Color.white);
            Num(x + w, y + 12f, 18f, Mathf.RoundToInt(val * 100f) + "%", Ink, 2);
        }

        private void DrawTouch()
        {
            if (input == null || !input.smallScreen) return;
            bool ready = gm.player != null && gm.player.energy >= 100f;
            if (vw < 860f)
            {
                // 竖屏紧凑布局：三个按钮贴右下角成弧形，互不重叠，也不盖住左下左右键与中央码表
                input.btnBrake = HoldCircle(vw - 150f, vh - 46f, 64f, "brake", ref input.btnBrake, new Color(0.84f, 0.9f, 1f, 0.95f));
                input.btnNitro = HoldCircle(vw - 136f, vh - 130f, 80f, "nitro", ref input.btnNitro, new Color(0.7f, 0.92f, 1f, 0.95f), ready);
                input.btnDrift = HoldCircle(vw - 56f, vh - 58f, 100f, "drift", ref input.btnDrift, new Color(1f, 0.8f, 0.88f, 0.95f));
                return;
            }
            input.btnBrake = HoldCircle(vw - 290f, vh - 70f, 82f, "brake", ref input.btnBrake, new Color(0.84f, 0.9f, 1f, 0.95f));
            input.btnNitro = HoldCircle(vw - 196f, vh - 112f, 98f, "nitro", ref input.btnNitro, new Color(0.7f, 0.92f, 1f, 0.95f), ready);
            input.btnDrift = HoldCircle(vw - 86f, vh - 76f, 124f, "drift", ref input.btnDrift, new Color(1f, 0.8f, 0.88f, 0.95f));
        }
    }
}

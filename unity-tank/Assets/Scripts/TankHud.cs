using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.SteelVanguard
{
    /// <summary>IMGUI 渲染层：3D 对战菜单（演示战场在背景）、回合比分板、世界空间血条 / 蓄力条 / 弹道预览、触控摇杆与开火键、暂停与结算。</summary>
    public class TankHud
    {
        readonly TankGame gm;
        float lastT;
        float pauseAlpha;
        float uiDt = 0.016f;
        float u = 1f, vw = 1280f, vh = 720f;
        bool stylesReady;
        float styledU = -1f;
        Font fontWide, fontNarrow;
        GUIStyle stPanel, stPanelLight, stPanelDark, stAmber, stSteel;
        readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
        readonly Dictionary<string, GUIStyle> textStyles = new Dictionary<string, GUIStyle>();
        int dragSlider = -1;
        Texture2D dotTex, discTex, ringTex;
        readonly List<Vector3> arcPts = new List<Vector3>();
        float menuRowPop;

        static readonly Color Ink = new Color(1f, 0.973f, 0.92f);
        static readonly Color Amber = new Color(1f, 0.72f, 0.22f);
        static readonly Color Gold = new Color(1f, 0.894f, 0.42f);
        static readonly Color Cyan = new Color(0.5f, 0.9f, 1f);
        static readonly Color Muted = new Color(0.7f, 0.8f, 0.92f, 0.9f);
        static readonly Color Navy = new Color(0.027f, 0.043f, 0.086f);

        public TankHud(TankGame game)
        {
            gm = game;
            lastT = Time.unscaledTime;
        }

        // ==================== 资源与样式 ====================
        Texture2D Tex(string path)
        {
            if (tex.TryGetValue(path, out var t)) return t;
            t = Resources.Load<Texture2D>(path);
            tex[path] = t;
            return t;
        }

        GUIStyle MakeNine(Texture2D t, int border)
        {
            var st = new GUIStyle
            {
                border = new RectOffset(border, border, border, border),
                padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0),
                stretchWidth = true, stretchHeight = true
            };
            st.normal.background = t;
            return st;
        }

        void EnsureStyles()
        {
            if (stylesReady && Mathf.Approximately(styledU, u)) return;
            stylesReady = true; styledU = u;
            textStyles.Clear();
            fontWide = Resources.Load<Font>("Fonts/KenneyFuture");
            fontNarrow = Resources.Load<Font>("Fonts/KenneyFutureNarrow");
            if (fontWide == null) fontWide = GUI.skin.font;
            if (fontNarrow == null) fontNarrow = fontWide;
            var white = Texture2D.whiteTexture;
            stPanel = MakeNine(Tex("UI/panel") ?? white, 20);
            stPanelLight = MakeNine(Tex("UI/panel_light") ?? white, 20);
            stPanelDark = MakeNine(Tex("UI/panel_dark") ?? white, 20);
            stAmber = MakeNine(Tex("UI/btn_amber") ?? white, 20);
            stSteel = MakeNine(Tex("UI/btn_steel") ?? white, 20);
        }

        GUIStyle TextSt(int size, TextAnchor anchor, bool bold, bool narrow)
        {
            string key = size + "|" + (int)anchor + "|" + (bold ? 1 : 0) + "|" + (narrow ? 1 : 0);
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

        void EnsureProcTex()
        {
            if (dotTex != null) return;
            dotTex = MakeRadial(64, 0f, 1f);
            discTex = MakeRadial(128, 0.84f, 1f);
            ringTex = MakeRing(128, 0.74f, 0.92f);
        }

        static float SStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static Texture2D MakeRadial(int n, float solidTo, float edge)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear;
            var px = new Color32[n * n];
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - c) / c, dy = (y - c) / c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a;
                    if (solidTo <= 0.001f) a = Mathf.Pow(Mathf.Clamp01(1f - r), 1.6f);
                    else a = 1f - SStep(solidTo, edge, r);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        static Texture2D MakeRing(int n, float inner, float outer)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear;
            var px = new Color32[n * n];
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - c) / c, dy = (y - c) / c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = SStep(inner - 0.08f, inner, r) * (1f - SStep(outer, outer + 0.05f, r));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        // ==================== 基础绘制 ====================
        static Color WithA(Color c, float a) { c.a = a; return c; }
        static Color Mul(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }

        void Box(float x, float y, float w, float h, Color c)
        {
            if (w <= 0f || h <= 0f || c.a <= 0.001f) return;
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(x * u, y * u, w * u, h * u), Texture2D.whiteTexture);
            GUI.color = old;
        }

        void DrawTexRect(Texture2D t, float x, float y, float w, float h, Color tint)
        {
            if (t == null || tint.a <= 0.002f) return;
            var old = GUI.color; GUI.color = tint;
            GUI.DrawTexture(new Rect(x * u, y * u, w * u, h * u), t, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        void Circle(Texture2D t, float cx, float cy, float r, Color c) { DrawTexRect(t, cx - r, cy - r, r * 2f, r * 2f, c); }

        /// <summary>按宽高比绘制 PNG（对齐：0 左 1 中 2 右；scale 以自身中心缩放）。</summary>
        void TexFit(string path, float x, float y, float maxW, float maxH, Color tint, int align = 0, float alpha = 1f, float scale = 1f)
        {
            var t = Tex(path);
            if (t == null) return;
            float aspect = t.width / (float)t.height;
            float w = maxW, h = w / aspect;
            if (h > maxH) { h = maxH; w = h * aspect; }
            float px = align == 1 ? x - w * 0.5f : align == 2 ? x - w : x;
            float py = y + (maxH - h) * 0.5f;
            var old = GUI.color; var c = tint; c.a *= alpha; GUI.color = c;
            var m = GUI.matrix;
            if (Mathf.Abs(scale - 1f) > 0.001f)
                GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), new Vector2((px + w * 0.5f) * u, (py + h * 0.5f) * u));
            GUI.DrawTexture(new Rect(px * u, py * u, w * u, h * u), t, ScaleMode.StretchToFill, true);
            GUI.matrix = m;
            GUI.color = old;
        }

        void Label(string key, float x, float y, float maxW, float maxH, int align = 0, float alpha = 1f, Color? tint = null, float scale = 1f)
        {
            TexFit("UI/Labels/" + key, x, y, maxW, maxH, tint ?? Color.white, align, alpha, scale);
        }

        void B9(GUIStyle st, float x, float y, float w, float h, Color? tint = null)
        {
            var old = GUI.backgroundColor; GUI.backgroundColor = tint ?? Color.white;
            GUI.Box(new Rect(x * u, y * u, w * u, h * u), GUIContent.none, st);
            GUI.backgroundColor = old;
        }
        void Panel(float x, float y, float w, float h, Color? tint = null) => B9(stPanel, x, y, w, h, tint);
        void PanelLight(float x, float y, float w, float h, Color? tint = null) => B9(stPanelLight, x, y, w, h, tint);
        void PanelDark(float x, float y, float w, float h, Color? tint = null) => B9(stPanelDark, x, y, w, h, tint);
        void AmberBtn(float x, float y, float w, float h, Color? tint = null) => B9(stAmber, x, y, w, h, tint);
        void SteelBtn(float x, float y, float w, float h, Color? tint = null) => B9(stSteel, x, y, w, h, tint);

        void Text(float x, float y, float w, float h, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = true, bool narrow = false, bool shadow = true)
        {
            if (string.IsNullOrEmpty(text)) return;
            var st = TextSt(size, anchor, bold, narrow);
            var r = new Rect(x * u, y * u, w * u, h * u);
            if (shadow)
            {
                st.normal.textColor = new Color(0.015f, 0.03f, 0.07f, 0.78f * color.a);
                GUI.Label(new Rect(r.x + 1.6f * u, r.y + 2.2f * u, r.width, r.height), text, st);
            }
            st.normal.textColor = color;
            GUI.Label(r, text, st);
        }

        void ScaledTextC(float cx, float cy, float w, float h, string text, int size, Color color, float alpha, float scale)
        {
            var m = GUI.matrix;
            if (Mathf.Abs(scale - 1f) > 0.001f) GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), new Vector2(cx * u, cy * u));
            Text(cx - w * 0.5f, cy - h * 0.5f, w, h, text, size, WithA(color, alpha), TextAnchor.MiddleCenter);
            GUI.matrix = m;
        }

        void DrawSegment(Vector2 a, Vector2 b, float thick, Color c)
        {
            Vector2 d = b - a; float len = d.magnitude;
            if (len < 0.5f) return;
            Vector2 mid = (a + b) * 0.5f;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var m = GUI.matrix; var old = GUI.color;
            GUIUtility.RotateAroundPivot(ang, mid);
            GUI.color = c;
            GUI.DrawTexture(new Rect(mid.x - len * 0.5f, mid.y - thick * 0.5f, len, thick), Texture2D.whiteTexture);
            GUI.color = old; GUI.matrix = m;
        }

        void Chevron(float cx, float cy, float s, int dir, Color c)
        {
            // dir: 0 上 1 右 2 下 3 左
            Vector2 p0, p1, p2;
            float dx = dir == 1 ? 1f : dir == 3 ? -1f : 0f;
            float dy = dir == 2 ? 1f : dir == 0 ? -1f : 0f;
            if (dx != 0f)
            {
                p0 = new Vector2(cx + dx * s * 0.45f * -1f, cy - s);
                p1 = new Vector2(cx + dx * s * 0.55f, cy);
                p2 = new Vector2(cx + dx * s * 0.45f * -1f, cy + s);
            }
            else
            {
                p0 = new Vector2(cx - s, cy + dy * s * 0.45f * -1f);
                p1 = new Vector2(cx, cy + dy * s * 0.55f);
                p2 = new Vector2(cx + s, cy + dy * s * 0.45f * -1f);
            }
            Vector2 pa = new Vector2(p0.x * u, p0.y * u), pb = new Vector2(p1.x * u, p1.y * u), pc = new Vector2(p2.x * u, p2.y * u);
            DrawSegment(pa, pb, 4.2f * u, c);
            DrawSegment(pb, pc, 4.2f * u, c);
        }

        bool VRectContains(Rect vr, Vector2 mousePx)
        {
            return mousePx.x >= vr.x * u && mousePx.x <= (vr.x + vr.width) * u && mousePx.y >= vr.y * u && mousePx.y <= (vr.y + vr.height) * u;
        }
        bool Hover(Rect vr)
        {
            return Event.current != null && VRectContains(vr, Event.current.mousePosition);
        }
        bool Pressed(Rect vr)
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.MouseDown || e.button != 0) return false;
            if (!VRectContains(vr, e.mousePosition)) return false;
            e.Use();
            return true;
        }
        float MouseVX => Event.current != null ? Event.current.mousePosition.x / u : 0f;

        bool WorldToV(Vector3 w, out Vector2 v)
        {
            v = Vector2.zero;
            if (gm.cam == null) return false;
            Vector3 sp = gm.cam.WorldToScreenPoint(w);
            if (sp.z <= 0.25f) return false;
            v = new Vector2(sp.x / u, (Screen.height - sp.y) / u);
            return true;
        }

        // ==================== 主入口 ====================
        public void Draw()
        {
            u = gm.hudU; vw = gm.vw; vh = 720f;
            float now = Time.unscaledTime;
            float udt = Mathf.Clamp(now - lastT, 0f, 0.25f);
            lastT = now;
            uiDt = udt;
            pauseAlpha = Mathf.MoveTowards(pauseAlpha, gm.paused ? 1f : 0f, udt / 0.16f);
            menuRowPop = Mathf.MoveTowards(menuRowPop, 0f, udt / 0.2f);
            EnsureStyles();
            EnsureProcTex();

            if (gm.phase == TankData.Phase.Menu)
            {
                DrawMenu();
                DrawOverlays();
                return;
            }
            bool resultShown = gm.phase == TankData.Phase.MatchEnd && gm.matchEndT > 0.45f;
            if (!resultShown)
            {
                DrawWorldSpace();
                DrawScoreboard();
                DrawBanner();
                DrawHints();
                if (gm.smallScreen || gm.touchDevice) DrawTouchControls();
                DrawPauseButton();
            }
            if (resultShown) DrawResult();
            if (gm.paused || pauseAlpha > 0.01f) DrawPause();
            DrawOverlays();
        }

        void DrawOverlays()
        {
            if (gm.fade > 0.001f) Box(0f, 0f, vw, vh, new Color(0.02f, 0.035f, 0.065f, Ease.OutCubic(gm.fade)));
            if (gm.flash > 0.001f) Box(0f, 0f, vw, vh, WithA(new Color(1f, 0.98f, 0.9f), Ease.OutCubic(gm.flash) * 0.5f));
        }

        // ==================== 菜单 ====================
        void DrawMenu()
        {
            bool portrait = vw < 760f;
            float cardW, cardX, cardY, cardH;
            if (portrait)
            {
                cardW = vw - 16f; cardX = 8f; cardY = 10f; cardH = 600f;
            }
            else
            {
                cardW = gm.smallScreen ? 556f : 540f; cardX = 26f; cardY = 20f; cardH = 680f;
            }
            gm.menuCardRight = (cardX + cardW) / vw;
            float padX = portrait ? 16f : 28f;
            float x0 = cardX + padX;
            float w0 = cardW - padX * 2f;

            // 左侧可读性遮罩
            Box(0f, 0f, cardX + cardW + 26f, vh, new Color(0.02f, 0.035f, 0.07f, portrait ? 0.42f : 0.56f));
            PanelDark(cardX, cardY, cardW, cardH);
            Box(cardX + 16f, cardY + 9f, cardW - 32f, 2.2f, new Color(0.5f, 0.85f, 1f, 0.3f));

            // Logo 与副标题
            float logoY = cardY + (portrait ? 16f : 20f);
            float logoH = portrait ? 64f : 90f;
            float logoW = portrait ? w0 * 0.9f : 356f;
            TexFit("UI/logo", x0, logoY, logoW, logoH, Color.white, 0);
            float tagY = logoY + logoH + 2f;
            TexFit("UI/Labels/tagline", x0, tagY, w0, portrait ? 22f : 28f, Color.white, 0);
            float noteY = tagY + (portrait ? 23f : 30f);
            TexFit("UI/Labels/menu_note", x0, noteY, w0 * 0.98f, portrait ? 17f : 21f, Muted, 0, 0.95f);

            // 选项列表
            string[] lblKeys = { "lbl_mode", "lbl_diff", "lbl_tank", "lbl_level" };
            string[] valKeys =
            {
                "val_mode_" + Mathf.Clamp(gm.menuMode, 0, TankData.Modes.Length - 1),
                "val_diff_" + Mathf.Clamp(gm.menuDiff, 0, 2),
                "val_tank_" + Mathf.Clamp(gm.menuTank, 0, 3),
                "val_level_" + Mathf.Clamp(gm.menuLevel, 0, TankData.Levels.Length - 1),
            };
            float rowH = portrait ? 54f : 62f;
            float gap = portrait ? 6f : 8f;
            float rowsY = portrait ? cardY + 140f : cardY + 186f;
            for (int r = 0; r < 4; r++)
            {
                float ry = rowsY + r * (rowH + gap);
                DrawMenuRow(r, x0, ry, w0, rowH, lblKeys[r], valKeys[r], portrait);
                if (gm.phase != TankData.Phase.Menu) return;
            }

            // 坦克属性
            float statsY = rowsY + 4f * (rowH + gap) + 2f;
            float statsH = portrait ? 58f : 74f;
            float colGap = portrait ? 7f : 11f;
            float colW = (w0 - 2f * colGap) / 3f;
            var def = TankData.Tanks[Mathf.Clamp(gm.menuTank, 0, 3)];
            float pop = 1f - Ease.OutCubic(Mathf.Clamp01(gm.menuSelectT / 0.22f));
            DrawStatCol(x0, statsY, colW, statsH, "stat_spd", Mathf.InverseLerp(4.0f, 8.8f, def.speed), def.speed.ToString("0.0"), Cyan, pop, portrait);
            DrawStatCol(x0 + colW + colGap, statsY, colW, statsH, "stat_dmg", Mathf.InverseLerp(45f, 105f, def.damage), def.damage.ToString("0"), Amber, pop, portrait);
            DrawStatCol(x0 + (colW + colGap) * 2f, statsY, colW, statsH, "stat_hp", Mathf.InverseLerp(130f, 320f, def.health), def.health.ToString("0"), new Color(0.56f, 1f, 0.62f), pop, portrait);

            // 开战按钮
            float btnY = statsY + statsH + (portrait ? 10f : 14f);
            float btnH = portrait ? 64f : 74f;
            Rect br = new Rect(x0, btnY, w0, btnH);
            bool bHov = Hover(br);
            AmberBtn(x0, btnY, w0, btnH, bHov ? Color.white : new Color(0.97f, 0.97f, 0.97f, 1f));
            if (bHov) Box(x0 + 12f, btnY + 6f, w0 - 24f, btnH - 12f, new Color(1f, 0.9f, 0.6f, 0.13f));
            Label("start_battle", x0 + w0 * 0.5f, btnY + 10f, w0 - 60f, btnH - 20f, 1, 1f, Color.white, bHov ? 1.05f : 1f);
            if (Pressed(br)) { gm.StartMatch(); return; }

            // 底部提示
            float hintY = btnY + btnH + (portrait ? 10f : 13f);
            bool touchUi = gm.smallScreen || gm.touchDevice;
            if (touchUi) Label("hint_touch_menu", x0 + w0 * 0.5f, hintY, w0, 20f, 1, 0.86f);
            else Label("hint_keys_menu", x0 + w0 * 0.5f, hintY, w0, 20f, 1, 0.86f);
        }

        void DrawMenuRow(int row, float x, float y, float w, float h, string lblKey, string valKey, bool portrait)
        {
            Rect rr = new Rect(x, y, w, h);
            bool hov = Hover(rr);
            if (hov && gm.menuRow != row && Event.current != null && Event.current.type == EventType.Repaint) gm.SelectMenuRow(row);
            bool sel = gm.menuRow == row || hov;

            if (sel) Panel(x, y, w, h, Color.white);
            else Box(x, y, w, h, new Color(0.035f, 0.06f, 0.115f, 0.62f));
            if (sel)
            {
                Box(x + 3f, y + 8f, 4f, h - 16f, WithA(Amber, 0.95f));
                Box(x + 10f, y + 5f, w - 20f, 1.5f, new Color(0.62f, 0.86f, 1f, 0.3f));
            }

            // 左右箭头
            float ax = 31f, ay = y + h * 0.5f;
            float s = h * 0.2f;
            float pulse = sel ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5.2f) : 0.55f;
            Chevron(x + ax, ay, s, 3, WithA(sel ? Gold : Muted, pulse));
            Chevron(x + w - ax, ay, s, 1, WithA(sel ? Gold : Muted, pulse));

            // 小标签 + 值
            float tx = x + 58f;
            float tw = w - 116f;
            float lblH = portrait ? 14f : 18f;
            TexFit("UI/Labels/" + lblKey, tx, y + (portrait ? 5f : 6f), 170f, lblH, WithA(Cyan, 0.95f), 0);
            float valY = y + (portrait ? 21f : 25f);
            float valH = h - (portrait ? 25f : 29f);
            TexFit("UI/Labels/" + valKey, tx, valY, tw, valH, Color.white, 0, 1f, 1f);

            // 点击区域
            Event e = Event.current;
            if (e != null && e.type == EventType.MouseDown && e.button == 0 && VRectContains(rr, e.mousePosition))
            {
                float mx = MouseVX;
                int dir = mx < x + 56f ? -1 : 1;
                gm.CycleMenuRow(row, dir);
                menuRowPop = 1f;
                e.Use();
            }
        }

        void DrawStatCol(float x, float y, float w, float h, string lblKey, float val, string num, Color col, float pop, bool portrait)
        {
            Box(x, y, w, h, new Color(0.035f, 0.06f, 0.115f, 0.62f));
            Box(x, y, w, 2f, WithA(col, 0.24f));
            float lp = portrait ? 14f : 17f;
            TexFit("UI/Labels/" + lblKey, x + 9f, y + (portrait ? 5f : 7f), w * 0.5f, lp, WithA(Cyan, 0.95f), 0);
            Text(x + w * 0.42f, y + (portrait ? 3f : 4f), w * 0.58f - 9f, lp + 4f, num, portrait ? 17 : 21, col, TextAnchor.MiddleRight, true, false, true);
            float barY = y + h - (portrait ? 18f : 24f);
            float barX = x + 9f, barW = w - 18f, barH = portrait ? 9f : 12f;
            Box(barX, barY, barW, barH, new Color(0.015f, 0.025f, 0.05f, 0.85f));
            float k = Mathf.Clamp01(val) * (1f - 0.38f * pop);
            Box(barX, barY, barW * k, barH, col);
            Box(barX, barY, barW * k, barH * 0.36f, new Color(1f, 1f, 1f, 0.24f));
            for (int i = 1; i < 4; i++) Box(barX + barW * (i / 4f) - 0.6f, barY, 1.2f, barH, new Color(0.015f, 0.025f, 0.05f, 0.6f));
        }

        // ==================== 世界空间（血条 / 蓄力 / 弹道 / 浮字） ====================
        void DrawWorldSpace()
        {
            if (gm.cam == null) return;
            // 弹道预览与蓄力条
            for (int i = 0; i < gm.tanks.Count; i++)
            {
                var t = gm.tanks[i];
                if (t.dead || t.human < 0 || t.spawnT > 0f) continue;
                if (t.charging)
                {
                    if (t.human == 0) DrawArcPreview(t);
                    DrawChargeBar(t);
                }
            }
            // 血条
            for (int i = 0; i < gm.tanks.Count; i++)
            {
                var t = gm.tanks[i];
                if (t.dead || t.spawnT > 0f) continue;
                DrawTankBar(t);
            }
            // 浮字
            for (int i = 0; i < gm.floats.Count; i++)
            {
                var f = gm.floats[i];
                float k = Mathf.Clamp01(f.t / f.dur);
                Vector3 wp = f.pos + Vector3.up * (f.rise * Ease.OutCubic(k));
                Vector2 v;
                if (!WorldToV(wp, out v)) continue;
                float alpha = k < 0.14f ? k / 0.14f : 1f - Mathf.Pow(Mathf.Clamp01((k - 0.62f) / 0.38f), 1.4f);
                float sc = k < 0.22f ? 0.6f + 0.4f * Ease.OutBack(k / 0.22f) : 1f;
                if (!string.IsNullOrEmpty(f.labelKey))
                    Label(f.labelKey, v.x, v.y - 30f, 320f, 56f, 1, alpha, f.color, sc);
                else
                    ScaledTextC(v.x, v.y, 220f, 44f, f.text, Mathf.RoundToInt(f.size), f.color, alpha, sc);
            }
        }

        void DrawTankBar(TankGame.TankUnit t)
        {
            Vector2 v;
            if (!WorldToV(new Vector3(t.pos.x, 3.62f, t.pos.z), out v)) return;
            if (v.x < -80f || v.x > vw + 80f || v.y < -40f || v.y > vh + 40f) return;
            float w = 58f, h = 8f;
            float x = v.x - w * 0.5f, y = v.y - h * 0.5f;
            float hpK = Mathf.Clamp01(t.hp / Mathf.Max(1f, t.maxHp));
            Box(x - 2.2f, y - 2.2f, w + 4.4f, h + 4.4f, new Color(0.02f, 0.035f, 0.07f, 0.84f));
            Color fc = t.team == 0 ? new Color(1f, 0.8f, 0.28f) : new Color(1f, 0.42f, 0.34f);
            if (hpK < 0.38f) fc = Color.Lerp(new Color(1f, 0.28f, 0.24f), fc, hpK / 0.38f);
            Box(x, y, w * hpK, h, fc);
            Box(x, y, w * hpK, 2.4f, new Color(1f, 1f, 1f, 0.28f));
            for (int i = 1; i < 4; i++) Box(x + w * (i * 0.25f) - 0.7f, y, 1.4f, h, new Color(0.02f, 0.035f, 0.07f, 0.6f));
            if (t.shieldT > 0f) Box(x, y - 5.5f, w * Mathf.Clamp01(t.shieldT / 7f), 3.2f, new Color(0.5f, 0.92f, 1f, 0.96f));
            if (t.human >= 0)
            {
                string tag = t.human == 0 ? "1P" : "2P";
                Color tc = t.human == 0 ? new Color(1f, 0.84f, 0.36f) : new Color(0.52f, 1f, 0.92f);
                Text(x - 2f, y - 25f, 70f, 18f, tag, 17, tc, TextAnchor.LowerLeft, true, false, true);
                Text(x + w + 4f, y - 6f, 60f, 18f, Mathf.CeilToInt(Mathf.Max(0f, t.hp)).ToString(), 14, WithA(Ink, 0.88f), TextAnchor.MiddleLeft, true, true, true);
            }
        }

        void DrawChargeBar(TankGame.TankUnit t)
        {
            Vector2 v;
            if (!WorldToV(new Vector3(t.pos.x, 6.0f, t.pos.z), out v)) return;
            float w = 86f, h = 10f;
            float x = v.x - w * 0.5f, y = v.y - h * 0.5f;
            float c = Mathf.Clamp01(t.charge);
            Color cA = new Color(0.45f, 0.92f, 1f), cB = new Color(1f, 0.86f, 0.36f), cC = new Color(1f, 0.42f, 0.28f);
            Color fc = c < 0.5f ? Color.Lerp(cA, cB, c / 0.5f) : Color.Lerp(cB, cC, (c - 0.5f) / 0.5f);
            if (c >= 0.999f) Box(x - 5f, y - 5f, w + 10f, h + 10f, new Color(1f, 0.88f, 0.45f, 0.14f + 0.12f * Mathf.Sin(Time.unscaledTime * 24f)));
            Box(x - 2.2f, y - 2.2f, w + 4.4f, h + 4.4f, new Color(0.02f, 0.035f, 0.07f, 0.88f));
            Box(x, y, w * c, h, fc);
            Box(x, y, w * c, 2.6f, new Color(1f, 1f, 1f, 0.3f));
            for (int i = 1; i < 4; i++) Box(x + w * (i * 0.25f) - 0.6f, y, 1.2f, h, new Color(0.02f, 0.035f, 0.07f, 0.65f));
            float kx = x + w * c;
            Box(kx - 2.4f, y - 4.5f, 4.8f, h + 9f, Color.white);
        }

        void DrawArcPreview(TankGame.TankUnit t)
        {
            if (!gm.PredictArc(t, arcPts) || arcPts.Count == 0) return;
            int n = arcPts.Count;
            int step = n > 10 ? 2 : 1;
            for (int i = 0; i < n; i += step)
            {
                Vector3 wp = arcPts[i];
                Vector2 sv;
                if (!WorldToV(new Vector3(wp.x, wp.y + 0.18f, wp.z), out sv)) continue;
                float k = i / (float)Mathf.Max(1, n - 1);
                float a = (1f - 0.55f * k) * (0.72f + 0.28f * Mathf.Clamp01(t.charge * 1.5f));
                float sz = Mathf.Lerp(21f, 10f, k);
                Color dc = Color.Lerp(new Color(1f, 0.95f, 0.62f), new Color(1f, 0.56f, 0.3f), k);
                Circle(dotTex, sv.x, sv.y, sz * 0.95f, WithA(dc, a * 0.34f));
                Circle(discTex, sv.x, sv.y, sz * 0.5f, WithA(dc, a));
                Circle(discTex, sv.x, sv.y, sz * 0.27f, WithA(Color.white, a * 0.95f));
            }
            Vector3 last = arcPts[n - 1];
            Vector2 lv;
            if (WorldToV(new Vector3(last.x, 0.2f, last.z), out lv))
            {
                float rr = 19f + 3f * Mathf.Sin(Time.unscaledTime * 10f);
                Circle(dotTex, lv.x, lv.y, rr * 1.3f, new Color(1f, 0.6f, 0.25f, 0.26f));
                Circle(ringTex, lv.x, lv.y, rr, new Color(1f, 0.86f, 0.45f, 0.98f));
                Circle(discTex, lv.x, lv.y, rr * 0.3f, new Color(1f, 0.92f, 0.6f, 0.85f));
            }
        }

        // ==================== 比分板 / 横幅 / 提示 ====================
        void DrawScoreboard()
        {
            bool portrait = vw < 760f;
            float pw = portrait ? Mathf.Min(vw - 18f, 396f) : 452f;
            float px = (vw - pw) * 0.5f;
            float py = portrait ? 8f : 12f;
            float ph = 52f;
            Panel(px, py, pw, ph, new Color(1f, 1f, 1f, 0.96f));
            float cy = py + ph * 0.5f;
            float cx = px + pw * 0.5f;
            // 左：我方
            Label("side_you", px + 14f, cy - 15f, 56f, 28f, 0);
            for (int i = 0; i < 3; i++) DrawPip(px + 88f + i * 19f, cy, i < gm.roundWins[0]);
            // 右：敌方
            Label("side_foe", px + pw - 14f - 56f, cy - 15f, 56f, 28f, 2);
            for (int i = 0; i < 3; i++) DrawPip(px + pw - 92f - i * 19f, cy, i < gm.roundWins[1]);
            // 中：回合数
            Label("round_word", cx - 44f, py + 6f, 88f, 15f, 1, 0.9f, Cyan);
            Text(cx - 40f, py + 20f, 80f, 26f, gm.roundNo.ToString(), 23, Ink, TextAnchor.MiddleCenter, true, false, true);

            // 增益状态文字
            if (gm.phase == TankData.Phase.Playing)
            {
                var p1 = gm.HumanTank(0);
                if (p1 != null && !p1.dead)
                {
                    float bx = px + 8f;
                    float by = py + ph + 4f;
                    if (p1.shieldT > 0f) { string s = "SHIELD " + p1.shieldT.ToString("0.0"); float tw = s.Length * 9.5f + 14f; Box(bx, by, tw, 20f, new Color(0.03f, 0.06f, 0.11f, 0.72f)); Text(bx + 7f, by, tw, 20f, s, 14, new Color(0.52f, 0.92f, 1f), TextAnchor.MiddleLeft, true, true, false); bx += tw + 5f; }
                    if (p1.rapidT > 0f) { string s = "RAPID " + p1.rapidT.ToString("0.0"); float tw = s.Length * 9.5f + 14f; Box(bx, by, tw, 20f, new Color(0.03f, 0.06f, 0.11f, 0.72f)); Text(bx + 7f, by, tw, 20f, s, 14, new Color(1f, 0.86f, 0.42f), TextAnchor.MiddleLeft, true, true, false); bx += tw + 5f; }
                    if (p1.speedT > 0f) { string s = "BOOST " + p1.speedT.ToString("0.0"); float tw = s.Length * 9.5f + 14f; Box(bx, by, tw, 20f, new Color(0.03f, 0.06f, 0.11f, 0.72f)); Text(bx + 7f, by, tw, 20f, s, 14, new Color(0.62f, 0.72f, 1f), TextAnchor.MiddleLeft, true, true, false); bx += tw + 5f; }
                }
            }
        }

        void DrawPip(float cx, float cy, bool on)
        {
            if (on) { Circle(dotTex, cx, cy, 14f, new Color(1f, 0.8f, 0.32f, 0.5f)); Circle(discTex, cx, cy, 7.2f, new Color(1f, 0.86f, 0.38f, 1f)); Circle(discTex, cx - 1.4f, cy - 1.6f, 2.8f, new Color(1f, 1f, 0.88f, 0.9f)); }
            else Circle(ringTex, cx, cy, 7.6f, new Color(0.42f, 0.52f, 0.68f, 0.55f));
        }

        void DrawBanner()
        {
            float cx = vw * 0.5f;
            if (gm.phase == TankData.Phase.RoundIntro)
            {
                float kIn = Mathf.Clamp01(gm.introT / 0.3f);
                float kOut = Mathf.Clamp01((gm.introT - 1.12f) / 0.34f);
                float a = kIn * (1f - kOut);
                if (gm.introT < 0.02f) return;
                float sc = 0.72f + 0.28f * Ease.OutBack(kIn);
                float cy = 296f;
                DrawTexRect(dotTex, cx - 230f, cy - 130f, 460f, 260f, new Color(0.02f, 0.04f, 0.09f, 0.62f * a));
                Label("round_word", cx, cy - 92f, 300f, 34f, 1, a, Cyan, sc);
                ScaledTextC(cx, cy - 8f, 420f, 140f, gm.roundNo.ToString(), 96, Ink, a, sc);
                string modeKey = TankData.Modes[Mathf.Clamp(gm.curMode, 0, TankData.Modes.Length - 1)].labelKey;
                Label(modeKey, cx, cy + 68f, 360f, 28f, 1, a * 0.92f, Gold, 1f);
            }
            else if (gm.phase == TankData.Phase.Playing && gm.goFlashT > 0f)
            {
                float k = 1f - Mathf.Clamp01(gm.goFlashT / 0.55f);
                float a = 1f - Mathf.Clamp01((k - 0.5f) / 0.5f);
                float sc = 1f + 0.34f * Ease.OutCubic(Mathf.Clamp01(k / 0.32f));
                Label("banner_go", cx, 258f, 420f, 104f, 1, a, Color.white, sc);
            }
            else if (gm.phase == TankData.Phase.RoundEnd)
            {
                float t = gm.roundEndT - 0.12f;
                if (t <= 0f) return;
                float kIn = Mathf.Clamp01(t / 0.3f);
                float kOut = Mathf.Clamp01((t - 1.85f) / 0.42f);
                float a = kIn * (1f - kOut);
                float sc = 0.66f + 0.34f * Ease.OutBack(kIn);
                float bw = Mathf.Min(560f, vw - 30f);
                DrawTexRect(dotTex, cx - bw * 0.62f, 292f - 132f, bw * 1.24f, 264f, new Color(0.02f, 0.04f, 0.09f, 0.55f * a));
                string key = gm.roundWinner == 0 ? "round_win" : "round_lose";
                Label(key, cx, 270f, bw, 118f, 1, a, Color.white, sc);
                // 比分
                Text(cx - 160f, 378f, 320f, 40f, gm.roundWins[0] + " : " + gm.roundWins[1], 34, WithA(Ink, a), TextAnchor.MiddleCenter, true, false, true);
            }
        }

        void DrawHints()
        {
            if (gm.smallScreen || gm.touchDevice) return;
            if (gm.phase == TankData.Phase.RoundEnd) return;
            bool two = TankData.Modes[Mathf.Clamp(gm.curMode, 0, TankData.Modes.Length - 1)].humans > 1;
            string key = two ? "hint_keys2p" : "hint_keys";
            float cx = vw * 0.5f;
            float w = 720f;
            Box(cx - w * 0.5f, vh - 44f, w, 32f, new Color(0.02f, 0.035f, 0.07f, 0.52f));
            Label(key, cx, vh - 44f, w - 30f, 32f, 1, 0.88f);
        }

        void DrawPauseButton()
        {
            if (gm.phase == TankData.Phase.RoundEnd || gm.phase == TankData.Phase.MatchEnd) return;
            float s = 46f;
            float bx = vw - s - 14f, by = 14f;
            Rect r = new Rect(bx, by, s, s);
            bool hov = Hover(r);
            SteelBtn(bx, by, s, s, hov ? Color.white : new Color(0.9f, 0.94f, 1f, 0.93f));
            Box(bx + s * 0.33f, by + s * 0.27f, s * 0.115f, s * 0.46f, Ink);
            Box(bx + s * 0.555f, by + s * 0.27f, s * 0.115f, s * 0.46f, Ink);
            if (Pressed(r)) gm.TogglePause();
        }

        // ==================== 触控控件 ====================
        void DrawTouchControls()
        {
            if (gm.phase == TankData.Phase.RoundEnd) return;
            bool portrait = vw < 760f;
            float ts = Mathf.Clamp(gm.joyRadius / 58f, 1f, 1.9f);
            // ---- 虚拟摇杆 ----
            Vector2 jb = gm.joyActive ? gm.joyBase : new Vector2(104f * ts, vh - 104f * ts);
            Circle(discTex, jb.x, jb.y, 76f * ts, new Color(0.03f, 0.06f, 0.12f, 0.42f));
            Circle(ringTex, jb.x, jb.y, 72f * ts, new Color(0.6f, 0.78f, 1f, gm.joyActive ? 0.78f : 0.4f));
            Circle(ringTex, jb.x, jb.y, 40f * ts, new Color(0.6f, 0.78f, 1f, 0.2f));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                float ax = jb.x + Mathf.Sin(a) * 56f * ts, ay = jb.y - Mathf.Cos(a) * 56f * ts;
                Chevron(ax, ay, 6.5f * ts, i, new Color(0.72f, 0.86f, 1f, gm.joyActive ? 0.55f : 0.32f));
            }
            Vector2 kp = jb + (gm.joyActive ? gm.joyKnob : Vector2.zero);
            Circle(dotTex, kp.x, kp.y, 36f * ts, new Color(1f, 0.72f, 0.24f, 0.45f));
            Circle(discTex, kp.x, kp.y, 24f * ts, new Color(1f, 0.78f, 0.32f, 1f));
            Circle(discTex, kp.x - 2.5f * ts, kp.y - 3.5f * ts, 11f * ts, new Color(1f, 0.94f, 0.78f, 0.62f));

            // ---- 开火键 ----
            Vector2 fc = gm.fireCenter;
            if (fc.x < 10f) fc = new Vector2(vw - 96f * ts, vh - 102f * ts);
            float R = gm.fireRadius * 1.16f;
            bool held = gm.touchFireHeld;
            float charge = gm.HumanCharge(0);
            bool charging = gm.HumanCharging(0);
            Circle(discTex, fc.x, fc.y, R + 6f * ts, new Color(0.03f, 0.05f, 0.1f, 0.55f));
            Circle(ringTex, fc.x, fc.y, R, held ? new Color(1f, 0.86f, 0.46f, 1f) : new Color(0.86f, 0.72f, 0.45f, 0.82f));
            Circle(discTex, fc.x, fc.y, R - 8f * ts, held ? new Color(0.42f, 0.25f, 0.08f, 0.85f) : new Color(0.16f, 0.12f, 0.09f, 0.62f));
            if (charging && charge > 0.01f)
            {
                // 蓄力环：18 枚环形点
                for (int i = 0; i < 18; i++)
                {
                    float a = i / 18f * Mathf.PI * 2f - Mathf.PI * 0.5f;
                    bool on = i < Mathf.CeilToInt(charge * 18f);
                    float rx = fc.x + Mathf.Cos(a) * (R + 11f * ts), ry = fc.y + Mathf.Sin(a) * (R + 11f * ts);
                    if (on) { Circle(dotTex, rx, ry, 14f * ts, new Color(1f, 0.78f, 0.36f, 0.42f)); Circle(discTex, rx, ry, 5.4f * ts, charge >= 0.99f ? new Color(1f, 0.52f, 0.32f, 1f) : new Color(1f, 0.88f, 0.42f, 1f)); }
                    else Circle(discTex, rx, ry, 3.2f * ts, new Color(0.58f, 0.66f, 0.78f, 0.4f));
                }
            }
            if (held)
            {
                Circle(dotTex, fc.x, fc.y, (R - 10f * ts) * (0.55f + 0.45f * charge), new Color(1f, 0.6f, 0.24f, 0.32f + 0.3f * charge));
            }
            Label("fire_btn", fc.x, fc.y - R * 0.48f, R * 1.5f, R * 0.96f, 1, held ? 1f : 0.9f, Color.white, held ? 1.06f : 1f);

            // ---- 首次提示 ----
            if (!portrait && gm.roundNo == 1 && (gm.phase == TankData.Phase.RoundIntro || gm.phase == TankData.Phase.Playing && gm.introT < 4f))
            {
                // 横屏手机：提示放在底部中央，避免与顶部分数板重叠
                float a = gm.phase == TankData.Phase.RoundIntro ? Mathf.Clamp01(gm.introT * 2f) : 1f;
                float w = Mathf.Min(vw - 60f, 560f);
                Box(cxMid() - w * 0.5f, vh - 46f, w, 28f, new Color(0.02f, 0.035f, 0.07f, 0.55f * a));
                Label("touch_hint", cxMid(), vh - 46f, w - 14f, 28f, 1, 0.9f * a);
            }
            else if (portrait && gm.roundNo == 1 && (gm.phase == TankData.Phase.RoundIntro || gm.phase == TankData.Phase.Playing && gm.introT < 4f))
            {
                float a = gm.phase == TankData.Phase.RoundIntro ? Mathf.Clamp01(gm.introT * 2f) : 1f;
                float w = Mathf.Min(vw - 30f, 520f);
                Box(cxMid() - w * 0.5f, 72f, w, 30f, new Color(0.02f, 0.035f, 0.07f, 0.6f * a));
                Label("touch_hint", cxMid(), 72f, w - 16f, 30f, 1, 0.9f * a);
            }
        }

        float cxMid() { return vw * 0.5f; }

        // ==================== 暂停 ====================
        void DrawPause()
        {
            float a = Ease.OutCubic(pauseAlpha);
            Box(0f, 0f, vw, vh, new Color(0.02f, 0.03f, 0.07f, 0.74f * a));
            if (pauseAlpha < 0.02f) return;
            bool portrait = vw < 760f;
            float cw = portrait ? Mathf.Min(vw - 24f, 400f) : 430f;
            float ch = 450f;
            float cx = (vw - cw) * 0.5f;
            float cy = (vh - ch) * 0.5f + (1f - a) * 28f - 4f;
            Panel(cx, cy, cw, ch, WithA(Color.white, Mathf.Lerp(0.5f, 1f, a)));
            Box(cx + 18f, cy + 9f, cw - 36f, 2f, new Color(0.5f, 0.85f, 1f, 0.26f * a));
            Label("pause_title", cx + cw * 0.5f, cy + 22f, cw - 70f, 54f, 1, a);

            float sx = cx + 34f, sw = cw - 68f;
            DrawSlider(sx, cy + 96f, sw, "music", gm.MusicGain, 0, a);
            DrawSlider(sx, cy + 158f, sw, "sfx", gm.SfxGain, 1, a);
            Box(sx, cy + 224f, sw, 1.5f, new Color(0.5f, 0.68f, 0.9f, 0.2f * a));

            float by = cy + 244f;
            float bw = sw, bh = 54f, gap = 12f;
            if (HtButton(sx, by, bw, bh, true, "resume", a)) { gm.TogglePause(); return; }
            if (HtButton(sx, by + bh + gap, bw, bh, false, "restart", a)) { gm.PauseRestart(); return; }
            if (HtButton(sx, by + (bh + gap) * 2f, bw, bh, false, "to_menu", a)) { gm.PauseToMenu(); return; }
        }

        void DrawSlider(float x, float y, float w, string labelKey, float value, int id, float a)
        {
            Label(labelKey, x, y, 120f, 24f, 0, a);
            Text(x + w - 96f, y, 96f, 24f, Mathf.RoundToInt(value * 100f) + "%", 19, WithA(Ink, a), TextAnchor.MiddleRight, true, false, true);
            float ty = y + 32f;
            Box(x, ty, w, 10f, new Color(0.04f, 0.07f, 0.13f, 0.88f * a));
            Box(x, ty, w * Mathf.Clamp01(value), 10f, WithA(Amber, a));
            Box(x, ty, w * Mathf.Clamp01(value), 3f, new Color(1f, 1f, 1f, 0.25f * a));
            float kx = x + w * Mathf.Clamp01(value);
            Box(kx - 7f, ty - 7f, 14f, 24f, WithA(Ink, a));
            Box(kx - 2f, ty - 4f, 4f, 18f, WithA(Amber, a));

            Event e = Event.current;
            if (e == null) return;
            Rect hit = new Rect(x - 10f, ty - 20f, w + 20f, 50f);
            if (e.type == EventType.MouseDown && e.button == 0 && VRectContains(hit, e.mousePosition))
            {
                dragSlider = id;
                e.Use();
            }
            if (dragSlider == id && (e.type == EventType.MouseDrag || e.type == EventType.MouseDown))
            {
                float nv = Mathf.Clamp01((MouseVX - x) / w);
                if (id == 0) gm.SetMusicGain(nv); else gm.SetSfxGain(nv);
            }
            if (dragSlider == id && e.type == EventType.MouseUp)
            {
                dragSlider = -1;
                PlayerPrefs.Save();
                e.Use();
            }
        }

        bool HtButton(float x, float y, float w, float h, bool primary, string labelKey, float alpha)
        {
            Rect r = new Rect(x, y, w, h);
            bool hov = Hover(r);
            Color tint = primary ? WithA(Color.white, alpha) : WithA(new Color(0.92f, 0.96f, 1f), alpha);
            if (hov) tint = WithA(Color.Lerp(WithA(tint, 1f), Color.white, 0.4f), alpha);
            if (primary) AmberBtn(x, y, w, h, tint); else SteelBtn(x, y, w, h, tint);
            Label(labelKey, x + w * 0.5f, y + 8f, w - 44f, h - 16f, 1, alpha, Color.white, hov ? 1.04f : 1f);
            return Pressed(r);
        }

        // ==================== 结算 ====================
        void DrawResult()
        {
            float t = gm.matchEndT - 0.45f;
            float a = Mathf.Clamp01(t / 0.28f);
            Box(0f, 0f, vw, vh, new Color(0.02f, 0.03f, 0.07f, 0.6f * a));
            bool portrait = vw < 760f;
            float cw = portrait ? Mathf.Min(vw - 24f, 420f) : 520f;
            float ch = portrait ? 470f : 424f;
            float cx = (vw - cw) * 0.5f;
            float cy = (vh - ch) * 0.5f + (1f - Ease.OutCubic(a)) * 30f;
            Panel(cx, cy, cw, ch, WithA(Color.white, Mathf.Lerp(0.45f, 1f, a)));
            Box(cx + 18f, cy + 9f, cw - 36f, 2f, new Color(0.5f, 0.85f, 1f, 0.26f * a));

            string tk = gm.matchWon ? "match_win" : "match_lose";
            float pop = 0.72f + 0.28f * Ease.OutBack(Mathf.Clamp01(t / 0.42f));
            Label(tk, cx + cw * 0.5f, cy + 22f, cw - 80f, 74f, 1, a, Color.white, pop);

            float px = cx + 34f, pw = cw - 68f;
            float py = cy + 124f;
            // 对局信息小字
            string tankName = TankData.Tanks[Mathf.Clamp(gm.curTank, 0, 3)].en;
            string lvName = TankData.Levels[Mathf.Clamp(gm.curLevel, 0, 2)].en;
            Text(px, py - 27f, pw, 18f, tankName + "  ·  " + lvName, 15, WithA(Muted, a), TextAnchor.MiddleCenter, true, true, false);
            DrawResultRow(px, py, pw, "stat_rounds", gm.roundWins[0] + " : " + gm.roundWins[1], a);
            DrawResultRow(px, py + 42f, pw, "stat_shots", gm.statShots.ToString(), a);
            DrawResultRow(px, py + 84f, pw, "stat_hits", gm.statHits.ToString(), a);
            DrawResultRow(px, py + 126f, pw, "stat_damage", gm.statDamage.ToString(), a);

            float bw = pw, bh = 56f;
            if (portrait)
            {
                if (HtButton(px, cy + 302f, bw, bh, true, "retry", a)) { gm.RetryMatch(); return; }
                if (HtButton(px, cy + 302f + bh + 10f, bw, bh, false, "to_menu", a)) { gm.BackToMenu(); return; }
            }
            else
            {
                float hw = (pw - 12f) * 0.5f;
                if (HtButton(px, cy + 330f, hw, bh, true, "retry", a)) { gm.RetryMatch(); return; }
                if (HtButton(px + hw + 12f, cy + 330f, hw, bh, false, "to_menu", a)) { gm.BackToMenu(); return; }
            }
        }

        void DrawResultRow(float x, float y, float w, string labelKey, string val, float a)
        {
            Box(x, y, w, 34f, new Color(0.05f, 0.08f, 0.14f, 0.45f * a));
            Label(labelKey, x + 12f, y + 5f, w * 0.56f - 12f, 24f, 0, a);
            Text(x + w * 0.46f, y, w * 0.54f - 12f, 34f, val, 25, WithA(Gold, a), TextAnchor.MiddleRight, true, false, true);
        }
    }
}

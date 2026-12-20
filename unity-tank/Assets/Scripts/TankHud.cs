using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.SteelVanguard
{
    /// <summary>IMGUI 渲染层：标题菜单（吸引模式战场）、像素战场、横屏侧栏 / 竖屏顶栏 HUD、暂停、结算与触屏控件。</summary>
    public class TankHud
    {
        readonly TankGame gm;
        float lastT;
        float pauseAlpha;
        float uiDt = 0.016f;
        float u = 1f, vw = 1280f, vh = 720f;
        TankLayout lay;
        bool stylesReady;
        float styledU = -1f;
        Font fontWide, fontNarrow;
        GUIStyle stPanel, stPanelLight, stPanelDark, stAmber, stSteel;
        readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
        readonly Dictionary<string, GUIStyle> textStyles = new Dictionary<string, GUIStyle>();
        int dragSlider = -1;

        static readonly Color Ink = new Color(1f, 0.973f, 0.92f);
        static readonly Color Amber = new Color(1f, 0.71f, 0.18f);
        static readonly Color Gold = new Color(1f, 0.894f, 0.42f);
        static readonly Color Cyan = new Color(0.5f, 0.9f, 1f);
        static readonly Color Muted = new Color(0.68f, 0.78f, 0.9f, 0.86f);
        static readonly Color Danger = new Color(1f, 0.44f, 0.38f);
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

        void BoxV(Rect vr, Color c) { Box(vr.x, vr.y, vr.width, vr.height, c); }

        void DrawTexPath(string path, float x, float y, float w, float h, Color? tint = null)
        {
            var t = Tex(path);
            if (t == null) return;
            var old = GUI.color; GUI.color = tint ?? Color.white;
            GUI.DrawTexture(new Rect(x * u, y * u, w * u, h * u), t, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        /// <summary>直接绘制像素纹理（带可选中心旋转）。</summary>
        void DrawSprite(Texture2D t, float cx, float cy, float w, float h, Color tint, float angle = 0f)
        {
            if (t == null || tint.a <= 0.002f) return;
            var old = GUI.color; GUI.color = tint;
            var m = GUI.matrix;
            if (Mathf.Abs(angle) > 0.01f)
                GUIUtility.RotateAroundPivot(angle, new Vector2(cx * u, cy * u));
            GUI.DrawTexture(new Rect((cx - w * 0.5f) * u, (cy - h * 0.5f) * u, w * u, h * u), t, ScaleMode.StretchToFill, true);
            GUI.matrix = m;
            GUI.color = old;
        }

        void DrawTexRect(Texture2D t, float x, float y, float w, float h, Color tint)
        {
            if (t == null || tint.a <= 0.002f) return;
            var old = GUI.color; GUI.color = tint;
            GUI.DrawTexture(new Rect(x * u, y * u, w * u, h * u), t, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        void DrawTiled(Texture2D t, float x, float y, float w, float h, float tileCssPx, Color tint)
        {
            if (t == null) return;
            var old = GUI.color; GUI.color = tint;
            GUI.DrawTextureWithTexCoords(new Rect(x * u, y * u, w * u, h * u), t, new Rect(0f, 0f, (w * u) / tileCssPx, (h * u) / tileCssPx), true);
            GUI.color = old;
        }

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
        void Divider(float x, float y, float w) { Box(x, y, w, 1.5f, new Color(0.5f, 0.68f, 0.9f, 0.2f)); }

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

        void NumL(float x, float y, float h, string text, int size, Color color, float alpha = 1f) { Text(x, y, 520f, h, text, size, WithA(color, alpha)); }
        void NumC(float cx, float y, float h, string text, int size, Color color, float alpha = 1f) { Text(cx - 260f, y, 520f, h, text, size, WithA(color, alpha), TextAnchor.MiddleCenter); }
        void NumR(float rx, float y, float h, string text, int size, Color color, float alpha = 1f) { Text(rx - 520f, y, 520f, h, text, size, WithA(color, alpha), TextAnchor.MiddleRight); }

        void ScaledTextC(float cx, float cy, float w, float h, string text, int size, Color color, float alpha, float scale)
        {
            var m = GUI.matrix;
            if (Mathf.Abs(scale - 1f) > 0.001f) GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), new Vector2(cx * u, cy * u));
            Text(cx - w * 0.5f, cy - h * 0.5f, w, h, text, size, WithA(color, alpha), TextAnchor.MiddleCenter);
            GUI.matrix = m;
        }

        void ScaledNumL(float x, float y, float w, float h, string text, int size, Color color, float alpha, float scale)
        {
            var m = GUI.matrix;
            if (Mathf.Abs(scale - 1f) > 0.001f) GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), new Vector2((x + w * 0.5f) * u, (y + h * 0.5f) * u));
            Text(x, y, w, h, text, size, WithA(color, alpha), TextAnchor.MiddleLeft);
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
        float MouseVY => Event.current != null ? Event.current.mousePosition.y / u : 0f;

        // ==================== 主入口 ====================
        public void Draw()
        {
            lay = TankLayout.Compute(gm.smallScreen);
            u = lay.u; vw = lay.vw; vh = lay.vh;
            float now = Time.unscaledTime;
            float udt = Mathf.Clamp(now - lastT, 0f, 0.25f);
            lastT = now;
            uiDt = udt;
            pauseAlpha = Mathf.MoveTowards(pauseAlpha, gm.paused ? 1f : 0f, udt / 0.18f);
            EnsureStyles();

            Box(0f, 0f, vw, vh, Navy);

            if (gm.phase == TankData.Phase.Menu)
            {
                DrawTitle();
                DrawOverlays();
                return;
            }
            DrawGame();
            if (gm.phase == TankData.Phase.GameOver && gm.gameOverT > 0.12f) DrawResult();
            if (gm.paused || pauseAlpha > 0.01f) DrawPause();
            DrawOverlays();
        }

        void DrawOverlays()
        {
            if (gm.fade > 0.001f) Box(0f, 0f, vw, vh, new Color(0.02f, 0.035f, 0.065f, Ease.OutCubic(gm.fade)));
            if (gm.flash > 0.001f) Box(0f, 0f, vw, vh, WithA(new Color(1f, 0.98f, 0.9f), Ease.OutCubic(gm.flash) * 0.58f));
        }

        // ==================== 背景装饰 ====================
        void DrawBackdropGrid(float alpha)
        {
            // 垂直渐变基底
            Box(0f, 0f, vw, vh, new Color(0.028f, 0.045f, 0.086f, 1f));
            var c = new Color(0.45f, 0.66f, 0.95f, alpha);
            float gap = 46f;
            for (float x = - (Time.unscaledTime * 6f) % gap; x < vw; x += gap) Box(x, 0f, 1f, vh, c);
            for (float y = 0f; y < vh; y += gap) Box(0f, y, vw, 1f, c);
            // 暗角
            if (gm.art != null) DrawTexRect(gm.art.Vignette, 0f, 0f, vw, vh, new Color(1f, 1f, 1f, 0.85f));
        }

        // ==================== 像素世界绘制 ====================
        Rect CellRect(Rect board, float cell, int cx, int cy, float pad = 0f)
        {
            return new Rect(board.x + cx * cell - pad, board.y + cy * cell - pad, cell + pad * 2f, cell + pad * 2f);
        }

        void DrawTerrainCore(Rect board, float cell, TankArt art, bool isPlay)
        {
            DrawTexRect(art.Ground, board.x, board.y, board.width, board.height, Color.white);
            for (int y = 0; y < TankData.Grid; y++)
            {
                for (int x = 0; x < TankData.Grid; x++)
                {
                    TankData.TileType tt = isPlay ? (TankData.TileType)gm.tiles[y, x] : gm.TileAtCell(x, y);
                    Rect r = CellRect(board, cell, x, y);
                    switch (tt)
                    {
                        case TankData.TileType.Brick:
                            if (isPlay && gm.quarters[y, x] == 0) break;
                            DrawTexRect(art.Brick[isPlay ? gm.quarters[y, x] : (byte)15], r.x, r.y, r.width, r.height, Color.white);
                            break;
                        case TankData.TileType.Steel:
                            {
                                Color tint = Color.white;
                                if (isPlay && gm.FortWarning && gm.IsFortCell(x, y)) tint = new Color(1f, 0.84f, 0.5f, 1f);
                                DrawTexRect(art.Steel, r.x, r.y, r.width, r.height, tint);
                                break;
                            }
                        case TankData.TileType.Water:
                            {
                                int f = ((int)(gm.artTime * 4.2f) + x + y) % 3;
                                if (f < 0) f = 0;
                                DrawTexRect(art.Water[f], r.x, r.y, r.width, r.height, Color.white);
                                break;
                            }
                        case TankData.TileType.Ice:
                            DrawTexRect(art.Ice, r.x, r.y, r.width, r.height, Color.white);
                            break;
                        case TankData.TileType.Base:
                            {
                                var tex = (isPlay ? gm.baseAlive : true) ? art.Eagle : art.EagleBroken;
                                DrawTexRect(tex, r.x, r.y, r.width, r.height, Color.white);
                                break;
                            }
                    }
                }
            }
        }

        void DrawTreesLayer(Rect board, float cell, TankArt art)
        {
            for (int y = 0; y < TankData.Grid; y++)
                for (int x = 0; x < TankData.Grid; x++)
                    if ((TankData.TileType)gm.tiles[y, x] == TankData.TileType.Trees)
                    {
                        Rect r = CellRect(board, cell, x, y);
                        DrawTexRect(art.Trees, r.x, r.y, r.width, r.height, Color.white);
                    }
        }

        void DrawBoardScanlines(Rect board, float alpha)
        {
            if (gm.art == null) return;
            DrawTiled(gm.art.Scan, board.x, board.y, board.width, board.height, 3f, new Color(1f, 1f, 1f, alpha));
            DrawTexRect(gm.art.Vignette, board.x, board.y, board.width, board.height, new Color(1f, 1f, 1f, 0.92f));
        }

        void DrawBoardFrame(Rect play)
        {
            // 投影
            Box(play.x + 6f, play.y + 8f, play.width, play.height, new Color(0f, 0f, 0f, 0.42f));
            // 钢制边框
            Box(play.x - 5f, play.y - 5f, play.width + 10f, play.height + 10f, new Color(0.12f, 0.18f, 0.28f, 1f));
            Box(play.x - 3f, play.y - 3f, play.width + 6f, play.height + 6f, new Color(0.24f, 0.34f, 0.5f, 1f));
            Box(play.x - 1f, play.y - 1f, play.width + 2f, play.height + 2f, new Color(0.03f, 0.05f, 0.09f, 1f));
            Box(play.x, play.y, play.width, 1.5f, new Color(1f, 0.71f, 0.18f, 0.55f));
            // 四角铆钉
            Color riv = new Color(1f, 0.82f, 0.45f, 0.95f);
            Box(play.x - 4f, play.y - 4f, 3f, 3f, riv); Box(play.x + play.width + 1f, play.y - 4f, 3f, 3f, riv);
            Box(play.x - 4f, play.y + play.height + 1f, 3f, 3f, riv); Box(play.x + play.width + 1f, play.y + play.height + 1f, 3f, 3f, riv);
        }

        // ==================== 标题 / 菜单 ====================
        void DrawTitle()
        {
            bool port = lay.portrait;
            float t = gm.menuT;
            if (port)
            {
                DrawBackdropGrid(0.045f);
                float size = Mathf.Min(vw - 16f, 520f);
                Rect bg = new Rect((vw - size) * 0.5f, 122f, size, size);
                DrawAttractBoard(bg, 0.82f, t);
                Box(0f, 0f, vw, vh, new Color(0.02f, 0.035f, 0.07f, 0.42f));
                Box(0f, 0f, vw, 300f, new Color(0.025f, 0.045f, 0.085f, 0.62f));
                float logoW = Mathf.Min(430f, vw - 34f);
                float logoH = logoW * 300f / 860f;
                TexFit("UI/logo", (vw - logoW) * 0.5f, 28f, logoW, logoH, Color.white, 0, 1f);
                Label("tagline", vw * 0.5f, 28f + logoH + 6f, Mathf.Min(360f, vw - 50f), 32f, 1, 0.98f);
                float pw = Mathf.Min(460f, vw - 22f), ph = 400f;
                float px = (vw - pw) * 0.5f, py = 262f;
                Panel(px, py, pw, ph);
                DrawMenuPanel(px, py, pw, ph, true);
                Text(0f, vh - 26f, vw, 16f, "MARSZM80 GAMES · UNITY 2D", 11, new Color(0.6f, 0.72f, 0.9f, 0.55f), TextAnchor.MiddleCenter, true, false, false);
            }
            else
            {
                DrawBackdropGrid(0.04f);
                float size = Mathf.Min(vw * 0.40f, 480f);
                Rect bg = new Rect(vw - size - vw * 0.05f, (vh - size) * 0.5f, size, size);
                DrawAttractBoard(bg, 0.88f, t);
                Box(0f, 0f, vw * 0.64f, vh, new Color(0.025f, 0.045f, 0.085f, 0.62f));
                float lx = Mathf.Max(42f, (vw - 1040f) * 0.5f);
                float logoW = Mathf.Min(540f, vw * 0.45f);
                float logoH = logoW * 300f / 860f;
                TexFit("UI/logo", lx, 42f, logoW, logoH, Color.white, 0, 1f);
                Label("tagline", lx + 24f, 42f + logoH + 4f, 360f, 34f, 0, 0.98f);
                float pw = Mathf.Min(440f, vw * 0.42f), ph = 400f;
                float px = lx, py = 272f;
                Panel(px, py, pw, ph);
                DrawMenuPanel(px, py, pw, ph, false);
                Text(24f, vh - 30f, 320f, 18f, "MARSZM80 GAMES · UNITY 2D", 11, new Color(0.6f, 0.72f, 0.9f, 0.5f), TextAnchor.MiddleLeft, true, false, false);
            }
        }

        void DrawAttractBoard(Rect r, float dim, float t)
        {
            var art = gm.art;
            if (art == null) return;
            DrawBoardFrame(r);
            float cell = r.width / TankData.Grid;
            // 地面 / 地形（低亮度）
            Color dimTint = new Color(0.68f, 0.75f, 0.88f, 1f);
            var m0 = GUI.matrix;
            DrawTexRect(art.Ground, r.x, r.y, r.width, r.height, dimTint);
            for (int y = 0; y < TankData.Grid; y++)
                for (int x = 0; x < TankData.Grid; x++)
                {
                    TankData.TileType tt = gm.TileAtCell(x, y);
                    Rect cr = CellRect(r, cell, x, y);
                    switch (tt)
                    {
                        case TankData.TileType.Brick: if (gm.QuartersAtCell(x, y) != 0) DrawTexRect(art.Brick[gm.QuartersAtCell(x, y)], cr.x, cr.y, cr.width, cr.height, dimTint); break;
                        case TankData.TileType.Steel: DrawTexRect(art.Steel, cr.x, cr.y, cr.width, cr.height, dimTint); break;
                        case TankData.TileType.Water: DrawTexRect(art.Water[((int)(gm.artTime * 4.2f) + x + y) % 3], cr.x, cr.y, cr.width, cr.height, dimTint); break;
                        case TankData.TileType.Ice: DrawTexRect(art.Ice, cr.x, cr.y, cr.width, cr.height, dimTint); break;
                        case TankData.TileType.Base: DrawTexRect(art.Eagle, cr.x, cr.y, cr.width, cr.height, dimTint); break;
                    }
                }
            // 演示坦克与曳光
            float txA = 2.6f + (Mathf.Sin(t * 0.55f) * 0.5f + 0.5f) * 4.2f;
            float dirA = Mathf.Cos(t * 0.55f);
            TankData.Dir dA = dirA >= 0f ? TankData.Dir.Right : TankData.Dir.Left;
            Vector2 cA = new Vector2(r.x + txA * cell, r.y + 6.5f * cell);
            DrawSprite(art.Tank(TankData.TankKind.Player1, 0, dA, ((int)(t * 8f)) & 1, false), cA.x, cA.y, cell * 1.02f, cell * 1.02f, new Color(0.92f, 0.92f, 0.94f, 1f));
            float tyB = 2.2f + (Mathf.Sin(t * 0.42f + 1.2f) * 0.5f + 0.5f) * 3.6f;
            float dirB = Mathf.Cos(t * 0.42f + 1.2f);
            TankData.Dir dB = dirB >= 0f ? TankData.Dir.Down : TankData.Dir.Up;
            Vector2 cB = new Vector2(r.x + 10.3f * cell, r.y + tyB * cell);
            bool flashB = ((int)(t * 7f) & 1) == 0;
            // 闪烁奖励坦克感：周期切换
            bool bonus = ((int)(t * 0.9f) & 1) == 0;
            DrawSprite(art.Tank(TankData.TankKind.Power, 1, dB, ((int)(t * 8f) + 1) & 1, bonus && flashB), cB.x, cB.y, cell * 1.02f, cell * 1.02f, new Color(0.92f, 0.92f, 0.94f, 1f));
            // 子弹拖光
            float ph = (t * 0.9f) % 1f;
            Vector2 bu = new Vector2(cA.x + (dA == TankData.Dir.Right ? 1f : -1f) * (0.5f + ph * 3.4f) * cell, cA.y);
            DrawSprite(art.Glow, bu.x, bu.y, cell * 0.9f, cell * 0.9f, new Color(1f, 0.78f, 0.35f, 0.5f * (1f - ph)));
            DrawSprite(art.BulletP, bu.x, bu.y, cell * 0.3f, cell * 0.3f, WithA(Color.white, 1f - ph), dA == TankData.Dir.Right ? 90f : 270f);
            float ph2 = (t * 0.7f + 0.4f) % 1f;
            Vector2 be = new Vector2(cB.x, cB.y + (dB == TankData.Dir.Down ? 1f : -1f) * (0.5f + ph2 * 3.0f) * cell);
            DrawSprite(art.Glow, be.x, be.y, cell * 0.8f, cell * 0.8f, new Color(1f, 0.45f, 0.35f, 0.45f * (1f - ph2)));
            DrawSprite(art.BulletE, be.x, be.y, cell * 0.28f, cell * 0.28f, WithA(Color.white, 1f - ph2), dB == TankData.Dir.Down ? 180f : 0f);
            // 树林层 + 扫描线
            for (int y = 0; y < TankData.Grid; y++)
                for (int x = 0; x < TankData.Grid; x++)
                    if (gm.TileAtCell(x, y) == TankData.TileType.Trees)
                    {
                        Rect cr = CellRect(r, cell, x, y);
                        DrawTexRect(art.Trees, cr.x, cr.y, cr.width, cr.height, dimTint);
                    }
            Box(r.x, r.y, r.width, r.height, new Color(0.02f, 0.035f, 0.07f, dim * 0.25f));
            DrawBoardScanlines(r, 0.55f);
        }

        void DrawMenuPanel(float px, float py, float pw, float ph, bool port)
        {
            float pad = port ? 18f : 22f;
            float innerW = pw - pad * 2f;
            float t = gm.menuT;
            float rowH = 72f;
            float y1 = py + 18f;
            DrawMenuSelector(px + pad, y1, innerW, rowH, "menu_mode",
                gm.smallScreen ? "mode_1p" : (gm.menuMode == 0 ? "mode_1p" : "mode_2p"), gm.menuRow == 0,
                0, () => gm.CycleMenuMode(-1), () => gm.CycleMenuMode(1), gm.smallScreen);
            float y2 = y1 + rowH + 8f;
            DrawMenuSelector(px + pad, y2, innerW, rowH, "menu_level", TankData.Difficulties[Mathf.Clamp(gm.menuLevel, 0, 2)].valueKey, gm.menuRow == 1,
                1, () => gm.CycleMenuLevel(-1), () => gm.CycleMenuLevel(1), false);

            // CTA 主按钮
            float ctaY = y2 + rowH + 16f;
            float ctaH = 76f;
            Rect cta = new Rect(px + pad, ctaY, innerW, ctaH);
            bool ctaHover = Hover(cta);
            if (ctaHover) gm.SelectMenuRow(2);
            bool sel = gm.menuRow == 2;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4.6f);
            Color ctaTint = ctaHover ? new Color(1.12f, 1.12f, 1.1f, 1f) : new Color(1f + 0.03f * pulse, 1f + 0.03f * pulse, 1f, 1f);
            AmberBtn(cta.x, cta.y - (ctaHover ? 1.5f : 0f), cta.width, cta.height, ctaTint);
            if (sel) Box(cta.x + 6f, cta.y + cta.height - 6f - (ctaHover ? 1.5f : 0f), cta.width - 12f, 3f, new Color(1f, 1f, 1f, 0.35f));
            Label("start_battle", cta.x + cta.width * 0.5f, cta.y + (ctaH - 46f) * 0.5f - (ctaHover ? 1.5f : 0f), 230f, 46f, 1, 1f, null, 1f + 0.025f * pulse);
            if (Pressed(cta)) gm.StartRun();

            // 说明 & 最高分 & 提示
            Label("menu_note", px + pw * 0.5f, ctaY + ctaH + 12f, innerW, 26f, 1, 0.78f);
            float yHi = py + ph - 70f;
            if (gm.hiScore > 0)
            {
                Label("hiscore", px + pad, yHi, 66f, 20f, 0, 0.95f);
                NumR(px + pw - pad, yHi - 2f, 24f, gm.hiScore.ToString("000000"), 20, Gold);
            }
            string hintKey = gm.smallScreen ? "hint_touch_menu" : "hint_keys_menu";
            Label(hintKey, px + pw * 0.5f, py + ph - 40f, innerW, 24f, 1, 0.8f);
        }

        void DrawMenuSelector(float x, float y, float w, float h, string labelKey, string valueKey, bool selected, int row, System.Action onPrev, System.Action onNext, bool lockedMode)
        {
            Rect r = new Rect(x, y, w, h);
            bool hover = Hover(r);
            if (hover && !selected) gm.SelectMenuRow(row);
            Rect leftR = new Rect(x + 8f, y + (h - 50f) * 0.5f, 52f, 50f);
            Rect rightR = new Rect(x + w - 60f, y + (h - 50f) * 0.5f, 52f, 50f);
            bool hl = Hover(leftR), hr = Hover(rightR);
            if (selected || hover) PanelLight(x, y, w, h, hover ? new Color(1.08f, 1.1f, 1.15f, 1f) : Color.white);
            else PanelDark(x, y, w, h, new Color(1.02f, 1.04f, 1.08f, 1f));
            if (selected) Box(x + 6f, y + h - 5f, w - 12f, 2.5f, new Color(1f, 0.71f, 0.18f, 0.9f));
            // 左右箭头按钮
            Color arrL = (hl && !lockedMode) ? Amber : new Color(0.86f, 0.92f, 1f, lockedMode ? 0.25f : 0.85f);
            Color arrR = (hr && !lockedMode) ? Amber : new Color(0.86f, 0.92f, 1f, lockedMode ? 0.25f : 0.85f);
            PanelDark(leftR.x, leftR.y, leftR.width, leftR.height, new Color(0.92f, 0.96f, 1.05f, lockedMode ? 0.5f : 1f));
            Chevron(leftR.x + leftR.width * 0.5f, leftR.y + leftR.height * 0.5f, 9f, 3, arrL);
            PanelDark(rightR.x, rightR.y, rightR.width, rightR.height, new Color(0.92f, 0.96f, 1.05f, lockedMode ? 0.5f : 1f));
            Chevron(rightR.x + rightR.width * 0.5f, rightR.y + rightR.height * 0.5f, 9f, 1, arrR);
            // 文字
            Label(labelKey, x + 70f, y + 8f, 150f, 23f, 0, 0.95f);
            Label(valueKey, x + 70f, y + 32f, w - 148f, 36f, 0, 1f);
            // 点击处理
            if (Event.current != null && Event.current.type == EventType.MouseDown && Event.current.button == 0 && VRectContains(r, Event.current.mousePosition))
            {
                gm.SelectMenuRow(row);
                if (VRectContains(leftR, Event.current.mousePosition)) { if (!lockedMode) onPrev(); }
                else if (VRectContains(rightR, Event.current.mousePosition)) { if (!lockedMode) onNext(); }
                else { onNext(); }
                Event.current.Use();
            }
        }

        // ==================== 游戏画面 ====================
        void DrawGame()
        {
            DrawBackdropGrid(0.03f);
            Rect board = new Rect(lay.play.x + gm.shakeOx, lay.play.y + gm.shakeOy, lay.play.width, lay.play.height);
            DrawBoardFrame(lay.play);
            float cell = board.width / TankData.Grid;
            var art = gm.art;
            if (art == null) return;

            DrawTerrainCore(board, cell, art, true);

            // 敌军出生旋转星屑
            for (int i = 0; i < gm.enemies.Count; i++)
            {
                var e = gm.enemies[i];
                if (e == null || e.dead || !e.spawning) continue;
                Vector2 c = new Vector2(board.x + e.x * cell, board.y + e.y * cell);
                float k = 1f - Mathf.Clamp01(e.spawnTimer / 1.0f);
                float sz = cell * (1.35f - 0.35f * k) * (0.86f + 0.12f * Mathf.Sin(gm.artTime * 20f));
                DrawSprite(art.Glow, c.x, c.y, cell * 1.6f, cell * 1.6f, new Color(0.5f, 0.9f, 1f, 0.35f));
                DrawSprite(art.Sparkle[((int)(gm.artTime * 14f) + i) & 3], c.x, c.y, sz, sz, new Color(1f, 1f, 1f, 0.95f), (int)(gm.artTime * 240f) % 360);
            }

            // 道具
            if (gm.powerup != null && gm.powerup.active)
            {
                var pu = gm.powerup;
                Vector2 c = new Vector2(board.x + pu.x * cell, board.y + pu.y * cell);
                float life = pu.life;
                float alpha = 1f;
                if (life < 4f) alpha = ((int)(life * 8f) & 1) == 0 ? 0.35f : 1f;
                Color pc = TankData.Powers[(int)pu.type].color;
                float pulse = 1f + 0.07f * Mathf.Sin(gm.artTime * 6f);
                DrawSprite(art.Glow, c.x, c.y, cell * 1.75f * pulse, cell * 1.75f * pulse, WithA(new Color(pc.r / 255f, pc.g / 255f, pc.b / 255f), 0.42f * alpha));
                float s = cell * 0.92f * pulse;
                DrawSprite(art.Powers[(int)pu.type], c.x, c.y, s, s, WithA(Color.white, alpha), Mathf.Sin(gm.artTime * 2.4f) * 5f);
            }

            // 敌军坦克
            for (int i = 0; i < gm.enemies.Count; i++)
            {
                var e = gm.enemies[i];
                if (e == null || e.dead || e.spawning) continue;
                DrawTankOnBoard(board, cell, e, art);
            }
            // 玩家坦克
            for (int i = 0; i < gm.playerCount; i++)
            {
                var p = gm.players[i];
                if (p == null || !p.active || p.dead) continue;
                DrawTankOnBoard(board, cell, p, art);
            }

            // 枪口焰
            for (int i = 0; i < gm.muzzles.Count; i++)
            {
                var m = gm.muzzles[i];
                float k = Mathf.Clamp01(m.t / m.dur);
                Vector2 c = new Vector2(board.x + m.x * cell, board.y + m.y * cell);
                float sz = cell * (0.62f + 0.22f * (1f - k));
                Color tint = m.player ? new Color(1f, 0.92f, 0.7f, 1f - k) : new Color(1f, 0.55f, 0.4f, 1f - k);
                DrawSprite(art.Glow, c.x, c.y, sz * 1.5f, sz * 1.5f, WithA(tint, (1f - k) * 0.5f));
                DrawSprite(art.Muzzle, c.x, c.y, sz, sz, tint);
            }

            // 子弹
            for (int i = 0; i < gm.bullets.Length; i++)
            {
                var b = gm.bullets[i];
                if (!b.active) continue;
                Vector2 c = new Vector2(board.x + b.x * cell, board.y + b.y * cell);
                Color glow = b.fromPlayer ? new Color(1f, 0.82f, 0.4f, 0.62f) : new Color(1f, 0.42f, 0.32f, 0.58f);
                DrawSprite(art.Glow, c.x, c.y, cell * 0.95f, cell * 0.95f, glow);
                float ang = b.dir == TankData.Dir.Up ? 0f : b.dir == TankData.Dir.Right ? 90f : b.dir == TankData.Dir.Down ? 180f : 270f;
                DrawSprite(b.fromPlayer ? art.BulletP : art.BulletE, c.x, c.y, cell * 0.34f, cell * 0.34f, Color.white, ang);
            }

            // 爆炸
            for (int i = 0; i < gm.explosions.Count; i++)
            {
                var ex = gm.explosions[i];
                float k = Mathf.Clamp01(ex.t / ex.dur);
                var frames = ex.big ? art.ExplodeBig : art.ExplodeSmall;
                int idx = Mathf.Clamp((int)(k * frames.Length), 0, frames.Length - 1);
                Vector2 c = new Vector2(board.x + ex.x * cell, board.y + ex.y * cell);
                float sz = cell * (ex.big ? 1.55f : 0.8f) * ex.scale * (0.86f + 0.34f * k);
                float alpha = k < 0.8f ? 1f : Mathf.Clamp01((1f - k) / 0.2f);
                if (k < 0.55f) DrawSprite(art.Glow, c.x, c.y, sz * 1.1f, sz * 1.1f, new Color(1f, 0.66f, 0.3f, 0.42f * (1f - k * 1.6f)));
                DrawSprite(frames[idx], c.x, c.y, sz, sz, WithA(Color.white, alpha));
            }

            // 树林层
            DrawTreesLayer(board, cell, art);

            // 粒子
            for (int i = 0; i < gm.particles.Count; i++)
            {
                var p = gm.particles[i];
                float alpha = Mathf.Clamp01(p.life / Mathf.Max(0.01f, p.maxLife) * 1.2f) * (p.color.a / 255f);
                float sz = Mathf.Max(1.4f, p.size * cell);
                Vector2 c = new Vector2(board.x + p.x * cell, board.y + p.y * cell);
                Box(c.x - sz * 0.5f, c.y - sz * 0.5f, sz, sz, new Color(p.color.r / 255f, p.color.g / 255f, p.color.b / 255f, alpha));
            }

            // 拾取漂浮文字
            for (int i = 0; i < gm.floatTexts.Count; i++)
            {
                var f = gm.floatTexts[i];
                float k = Mathf.Clamp01(f.t / f.dur);
                Vector2 c = new Vector2(board.x + f.x * cell, board.y + f.y * cell - cell * 1.15f * Ease.OutCubic(k));
                float alpha = k < 0.72f ? 1f : Mathf.Clamp01((1f - k) / 0.28f);
                float sc = 0.65f + 0.4f * Ease.OutBack(Mathf.Clamp01(k / 0.22f));
                Label(f.key, c.x, c.y - cell * 0.52f, cell * 5.6f, cell * 1.25f, 1, alpha, null, sc);
            }
            // 得分飘字
            for (int i = 0; i < gm.scorePops.Count; i++)
            {
                var sp = gm.scorePops[i];
                float k = Mathf.Clamp01(sp.t / sp.dur);
                Vector2 c = new Vector2(board.x + sp.x * cell, board.y + sp.y * cell - cell * 0.95f * Ease.OutCubic(k));
                float alpha = k < 0.7f ? 1f : Mathf.Clamp01((1f - k) / 0.3f);
                float sc = 0.6f + 0.45f * Ease.OutBack(Mathf.Clamp01(k / 0.22f));
                Color col = sp.playerId == 0 ? Gold : Cyan;
                ScaledTextC(c.x, c.y, cell * 3.4f, cell * 1.1f, "+" + sp.amount, 22, col, alpha, sc);
            }

            // 扫描线 + 暗角
            DrawBoardScanlines(board, 0.5f);

            // 关卡开场幕布
            if (gm.phase == TankData.Phase.Intro) DrawStageIntro(board);

            // 面板 & 顶栏/侧栏
            if (lay.portrait) DrawTopBar(); else DrawSidebar();
            DrawPauseButton();
            DrawBanners(board);
            if (lay.showTouch && gm.phase != TankData.Phase.GameOver) DrawTouchControls();
            // 底部键盘提示（宽屏桌面）
            if (!lay.portrait && !gm.smallScreen)
            {
                string hk = gm.playerCount == 2 ? "hint_keys2p" : "hint_keys";
                Label(hk, lay.play.x + lay.play.width * 0.5f, lay.play.y + lay.play.height + 16f, lay.play.width, 24f, 1, 0.62f);
            }
        }

        void DrawTankOnBoard(Rect board, float cell, TankGame.Tank t, TankArt art)
        {
            Vector2 c = new Vector2(board.x + t.x * cell, board.y + t.y * cell);
            bool bonusFlash = t.bonus && !t.player && ((int)(gm.artTime * 9f) & 1) == 0;
            int frame = t.spawning ? 0 : (((int)(t.track)) & 1);
            var tx = art.Tank(t.kind, t.hp, t.dir, frame, bonusFlash);
            Color tint = Color.white;
            if (!t.player && gm.freezeTime > 0f) tint = new Color(0.58f, 0.8f, 1f, 0.96f);
            float alpha = 1f;
            if (t.player && t.invulnTime > 0f) alpha = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(gm.artTime * 18f));
            if (t.bonus && !t.player && bonusFlash) DrawSprite(art.Glow, c.x, c.y, cell * 1.5f, cell * 1.5f, new Color(1f, 0.82f, 0.32f, 0.32f));
            DrawSprite(tx, c.x, c.y, cell * 1.02f, cell * 1.02f, WithA(tint, alpha));
            if (t.hitFlash > 0f) DrawSprite(tx, c.x, c.y, cell * 1.02f, cell * 1.02f, new Color(1f, 1f, 1f, Mathf.Clamp01(t.hitFlash / 0.14f) * 0.9f));
            if (t.player && t.shieldTime > 0f)
            {
                int rad = Mathf.CeilToInt(cell * 0.62f);
                var sh = art.ShieldFor(rad);
                float ssz = cell * 1.62f * (1f + 0.04f * Mathf.Sin(gm.artTime * 11f));
                DrawSprite(sh, c.x, c.y, ssz, ssz, WithA(Color.white, t.shieldTime < 2.5f ? (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(gm.artTime * 14f))) : 0.92f));
            }
        }

        void DrawStageIntro(Rect board)
        {
            float t = gm.introT;
            float openK = Mathf.Clamp01((t - 0.9f) / 0.55f);
            float e = Ease.OutCubic(openK);
            float half = board.height * 0.5f;
            float panelH = half * (1f - e);
            if (t > 0.85f && e < 0.999f)
            {
                float darkA = 0.45f * (1f - e);
                Box(board.x, board.y, board.width, board.height, new Color(0.02f, 0.04f, 0.08f, darkA));
            }
            else if (t <= 0.85f)
                Box(board.x, board.y, board.width, board.height, new Color(0.02f, 0.04f, 0.08f, 0.45f));
            if (panelH > 1f)
            {
                Color curtain = new Color(0.035f, 0.062f, 0.112f, 0.985f);
                Box(board.x, board.y, board.width, panelH, curtain);
                Box(board.x, board.y + board.height - panelH, board.width, panelH, curtain);
                Box(board.x, board.y + panelH - 2f, board.width, 2f, new Color(1f, 0.71f, 0.18f, 0.75f));
                Box(board.x, board.y + board.height - panelH, board.width, 2f, new Color(1f, 0.71f, 0.18f, 0.75f));
                // 幕布纹理线
                for (float lx = board.x + 12f; lx < board.x + board.width; lx += 36f)
                    Box(lx, board.y, 1f, panelH - 3f, new Color(0.5f, 0.68f, 0.95f, 0.05f));
            }
            float textA = 1f - Mathf.Clamp01((t - 0.9f) / 0.3f);
            if (textA > 0.01f)
            {
                float inK = Mathf.Clamp01(t / 0.3f);
                float sc = 0.58f + 0.42f * Ease.OutBack(inK);
                float cx = board.x + board.width * 0.5f, cy = board.y + board.height * 0.5f;
                float cell = board.width / TankData.Grid;
                ButtonBar(cx, cy - 2f, cell);
                ScaledTextC(cx, cy - cell * 1.75f, cell * 5f, cell * 0.9f, "S T A G E", 22, Amber, textA, sc);
                ScaledTextC(cx, cy - cell * 0.85f, cell * 5f, cell * 2.0f, (gm.stage + 1).ToString("00"), 88, Ink, textA, sc);
                Label("map_" + TankData.StageTheme(gm.stage), cx, cy + cell * 1.0f, cell * 5.4f, cell * 1.2f, 1, textA, null, sc);
                Label("banner_ready", cx, cy + cell * 2.25f, cell * 5.2f, cell * 1.05f, 1, textA * 0.95f, null, 0.8f + 0.2f * sc);
            }
        }

        void ButtonBar(float cx, float cy, float cell)
        {
            // 关卡幕布上的装饰弹药条
            float w = cell * 3.2f;
            Box(cx - w * 0.5f, cy - cell * 2.55f, w, 2f, new Color(1f, 0.71f, 0.18f, 0.55f));
            Box(cx - w * 0.5f, cy + cell * 3.35f, w, 2f, new Color(1f, 0.71f, 0.18f, 0.55f));
        }

        // ==================== 侧栏 / 顶栏 ====================
        void DrawSidebar()
        {
            Rect p = lay.panel;
            bool ms = lay.small; // 横屏小屏：放大字号与图标以适配更小的 CSS 像素
            float k = ms ? 1.22f : 1f;
            Panel(p.x, p.y, p.width, p.height, new Color(0.96f, 0.98f, 1.03f, 1f));
            float x = p.x + 16f * k, w = p.width - 32f * k, y = p.y + 13f * k;

            // 关卡 & 最高分
            Label("stage", x, y, 42f * k, 18f * k);
            NumL(x + 46f * k, y - 2f * k, 26f * k, (gm.stage + 1).ToString("00"), Mathf.RoundToInt(23f * k), Ink);
            Label("map_" + TankData.StageTheme(gm.stage), x, y + 24f * k, w * 0.6f, 25f * k, 0, 1f);
            Label("hiscore", x + w, y + 1f, 58f * k, 16f * k, 2, 0.94f);
            NumR(x + w, y + 15f * k, 20f * k, gm.hiScore.ToString("000000"), Mathf.RoundToInt(18f * k), Gold);
            float headerBottom = y + 58f * k;
            Divider(x, headerBottom, w);

            // 剩余敌军图标矩阵（2 列）
            float ey = headerBottom + 11f * k;
            Label("enemy", x, ey, 42f * k, 17f * k);
            NumL(x + 46f * k, ey - 1f, 22f * k, gm.RemainingEnemies.ToString("00"), Mathf.RoundToInt(19f * k), gm.RemainingEnemies <= 5 ? Danger : Ink);
            float iconsTop = ey + 25f * k;
            int total = Mathf.Min(20, gm.TotalEnemies);
            int remain = gm.RemainingEnemies;
            var iconTex = gm.art.Tank(TankData.TankKind.Basic, 1, TankData.Dir.Up, 0, false);
            float iconS = 15f * k, colW = 22f * k, rowH = 15.4f * k;
            int rows = Mathf.CeilToInt(total / 2f);
            for (int i = 0; i < total; i++)
            {
                int row = i / 2, col = i % 2;
                float ix = x + 4f * k + col * colW, iy = iconsTop + row * rowH;
                if (i < remain) DrawSprite(iconTex, ix + iconS * 0.5f, iy + iconS * 0.5f, iconS, iconS, new Color(1f, 0.88f, 0.72f, 0.95f));
                else
                {
                    Box(ix + iconS * 0.24f, iy + iconS * 0.34f, iconS * 0.52f, 1.6f * k, new Color(1f, 1f, 1f, 0.14f));
                    Box(ix + iconS * 0.24f, iy + iconS * 0.58f, iconS * 0.52f, 1.6f * k, new Color(1f, 1f, 1f, 0.14f));
                }
            }
            float by = iconsTop + rows * rowH + 8f * k;
            Divider(x, by, w); by += 11f * k;
            DrawPlayerBlock(0, x, by, w, k); by += 83f * k;
            if (gm.playerCount == 2) { DrawPlayerBlock(1, x, by, w, k); by += 83f * k; }
            Divider(x, by, w); by += 9f * k;
            float cx = x;
            DrawEffectChip(ref cx, by, "freeze_word", gm.freezeTime, new Color(0.75f, 0.68f, 1f), k);
            DrawEffectChip(ref cx, by, "fort_word", gm.fortTime, new Color(1f, 0.78f, 0.44f), k);
            float maxShield = 0f;
            for (int i = 0; i < gm.playerCount; i++)
                if (gm.players[i] != null && gm.players[i].active && gm.players[i].shieldTime > maxShield) maxShield = gm.players[i].shieldTime;
            DrawEffectChip(ref cx, by, "shield_word", maxShield, new Color(0.55f, 0.92f, 1f), k);
            by += 22f * k;

            // 作战提示卡
            float hintTop = p.y + p.height - 40f * k;
            float tipH = 106f * k;
            if (hintTop - by > tipH + 4f)
            {
                PanelDark(x, by, w, tipH, new Color(0.98f, 1f, 1.05f, 1f));
                float ly = by + 12f * k;
                float rowGap = 28f * k;
                string[] tips = { "tip_1", "tip_2", "tip_3" };
                for (int i = 0; i < tips.Length; i++)
                {
                    Box(x + 12f * k, ly + 7f * k, 5f * k, 5f * k, i == 0 ? Amber : i == 1 ? Gold : Cyan);
                    Label(tips[i], x + 24f * k, ly, w - 34f * k, 19f * k, 0, 0.9f);
                    ly += rowGap;
                }
            }
            string hint = gm.playerCount == 2 ? "hint_keys2p" : "hint_keys";
            Label(hint, p.x + p.width * 0.5f, p.y + p.height - 34f * k, w, 22f * k, 1, 0.58f);
        }

        void DrawPlayerBlock(int pid, float x, float y, float w, float k)
        {
            bool p2 = pid == 1;
            TankGame.Tank pl = gm.playerCount > pid ? gm.players[pid] : null;
            Label(p2 ? "p2" : "p1", x, y - 2f * k, 42f * k, 28f * k);
            int sc = p2 ? gm.score2 : gm.score1;
            float popT = p2 ? gm.scorePopT1 : gm.scorePopT0;
            float pop = 1f + 0.24f * Ease.Pulse(Mathf.Clamp01(popT / 0.28f));
            ScaledNumL(x + 48f * k, y - 4f * k, 130f * k, 34f * k, sc.ToString("000000"), Mathf.RoundToInt(28f * k), Ink, 1f, pop);
            float iconS = 20f * k;
            DrawSprite(gm.art.Tank(p2 ? TankData.TankKind.Player2 : TankData.TankKind.Player1, 0, TankData.Dir.Up, 0, false), x + 48f * k + iconS * 0.4f, y + 45f * k, iconS, iconS, Color.white);
            NumL(x + 72f * k, y + 34f * k, 22f * k, "×" + gm.lives[pid], Mathf.RoundToInt(18f * k), gm.lives[pid] <= 0 ? Danger : Ink);
            Label("power", x + 108f * k, y + 37f * k, 34f * k, 15f * k, 0, 0.92f);
            int stars = pl != null ? pl.stars : gm.runStars[pid];
            for (int i = 0; i < 3; i++)
            {
                float px = x + 146f * k + i * 15f * k, py = y + 35f * k;
                float s = 10f * k;
                if (i < stars)
                {
                    Box(px, py + 1f * k, s, s, Gold);
                    Box(px + 2f * k, py, s - 4f * k, s + 2f * k, Gold);
                    Box(px + s * 0.3f, py + s * 0.3f, s * 0.4f, s * 0.4f, new Color(1f, 1f, 0.85f, 0.95f));
                }
                else
                {
                    Box(px, py + 1f * k, s, s, new Color(1f, 1f, 1f, 0.12f));
                    Box(px + 2f * k, py, s - 4f * k, s + 2f * k, new Color(1f, 1f, 1f, 0.12f));
                }
            }
        }

        void DrawEffectChip(ref float cx, float y, string labelKey, float time, Color col, float k)
        {
            if (time <= 0f) return;
            Label(labelKey, cx, y, 36f * k, 15f * k, 0, 0.95f, col);
            NumL(cx + 38f * k, y - 1f, 17f * k, time.ToString("0.0") + "s", Mathf.RoundToInt(14f * k), col);
            cx += 82f * k;
        }

        void DrawTopBar()
        {
            Rect p = lay.panel;
            Panel(p.x, p.y, p.width, p.height, new Color(0.96f, 0.98f, 1.03f, 1f));
            float y0 = p.y + 8f;
            float x = p.x + 12f;
            // 关卡簇
            Text(x, y0, 80f, 14f, "STAGE", 11, Amber, TextAnchor.UpperLeft);
            NumL(x, y0 + 13f, 26f, (gm.stage + 1).ToString("00"), 22, Ink);
            Label("map_" + TankData.StageTheme(gm.stage), x + 44f, y0 + 6f, 72f, 20f, 0, 0.95f);
            float cx = x + 132f;
            VLine(cx - 9f, p.y + 10f, p.height - 20f);
            // 敌军
            Label("enemy", cx, y0 + 5f, 32f, 15f, 0, 0.95f);
            NumL(cx + 34f, y0 + 2f, 24f, gm.RemainingEnemies.ToString("00"), 19, gm.RemainingEnemies <= 5 ? Danger : Ink);
            // 小坦克图标
            DrawSprite(gm.art.Tank(TankData.TankKind.Basic, 1, TankData.Dir.Up, 0, false), cx + 88f, y0 + 16f, 17f, 17f, new Color(1f, 0.9f, 0.78f, 0.9f));
            float cx2 = cx + 110f;
            VLine(cx2 - 9f, p.y + 10f, p.height - 20f);
            // 1P 分数
            Label("p1", cx2, y0 + 2f, 28f, 20f);
            NumL(cx2 + 31f, y0 + 1f, 25f, gm.score1.ToString("00000"), 20, Ink);
            DrawSprite(gm.art.Tank(TankData.TankKind.Player1, 0, TankData.Dir.Up, 0, false), cx2 + 8f, y0 + 37f, 16f, 16f, Color.white);
            NumL(cx2 + 20f, y0 + 28f, 18f, "×" + gm.lives[0], 14, gm.lives[0] <= 0 ? Danger : Ink);
            int stars0 = gm.players[0] != null ? gm.players[0].stars : gm.runStars[0];
            for (int k = 0; k < 3; k++)
            {
                float px = cx2 + 58f + k * 12f, py = y0 + 30f;
                Box(px, py + 1f, 8f, 8f, k < stars0 ? Gold : new Color(1f, 1f, 1f, 0.14f));
                Box(px + 1.5f, py, 5f, 10f, k < stars0 ? Gold : new Color(1f, 1f, 1f, 0.14f));
            }
            // 2P（窄桌面竖屏时挤压显示）
            if (gm.playerCount == 2)
            {
                float rx = p.x + p.width - 60f;
                Label("p2", Mathf.Max(cx2 + 120f, rx - 130f), y0 + 2f, 24f, 18f);
                NumL(Mathf.Max(cx2 + 120f, rx - 130f) + 26f, y0 + 2f, 22f, gm.score2.ToString("00000"), 17, Ink);
                NumL(Mathf.Max(cx2 + 120f, rx - 130f), y0 + 26f, 18f, "×" + gm.lives[1] + "  ★" + (gm.players[1] != null ? gm.players[1].stars : 0), 13, Cyan);
            }
            // 生效道具标记（右下小文字）
            string fx = "";
            if (gm.freezeTime > 0) fx += "冻结 " + gm.freezeTime.ToString("0") + "s  ";
            if (gm.fortTime > 0) fx += "堡垒 " + gm.fortTime.ToString("0") + "s";
            if (fx.Length > 0) NumR(p.x + p.width - 56f, y0 + 38f, 16f, fx, 11, Cyan, 0.85f);
        }

        void VLine(float x, float y, float h)
        {
            Box(x, y, 1.5f, h, new Color(0.5f, 0.68f, 0.9f, 0.18f));
        }

        // ==================== 横幅 / 暂停 / 触控 ====================
        void DrawBanners(Rect board)
        {
            if (gm.phase == TankData.Phase.GameOver) return;
            if (string.IsNullOrEmpty(gm.bannerKey) || gm.bannerTime <= 0f) return;
            float dur = Mathf.Max(0.01f, gm.bannerDur);
            float bt = dur - gm.bannerTime;
            float inK = Mathf.Clamp01(bt / 0.24f);
            float outK = Mathf.Clamp01(gm.bannerTime / 0.24f);
            float sc = 0.55f + 0.45f * Ease.OutBack(inK) + 0.012f * Mathf.Sin(Time.unscaledTime * 9f);
            float a = Mathf.Min(1f, outK);
            float cx = board.x + board.width * 0.5f, cy = board.y + board.height * 0.30f;
            float maxW = board.width * 0.86f, maxH = board.height * 0.165f;
            float bandW = board.width * 0.80f * Mathf.Clamp01(inK);
            float bandH = maxH * 0.96f;
            Box(cx - bandW * 0.5f, cy - bandH * 0.5f, bandW, bandH, new Color(0.02f, 0.04f, 0.085f, 0.66f * a));
            Box(cx - bandW * 0.5f, cy - bandH * 0.5f, bandW, 2f, new Color(1f, 0.71f, 0.18f, 0.85f * a));
            Box(cx - bandW * 0.5f, cy + bandH * 0.5f - 2f, bandW, 2f, new Color(1f, 0.71f, 0.18f, 0.85f * a));
            Label(gm.bannerKey, cx, cy - maxH * 0.5f, maxW, maxH, 1, a, null, sc);
        }

        void DrawPauseButton()
        {
            if (gm.phase == TankData.Phase.GameOver) return;
            Rect pr = lay.portrait
                ? new Rect(lay.panel.x + lay.panel.width - 48f, lay.panel.y + 7f, 42f, 42f)
                : new Rect(vw - 60f, 12f, 46f, 46f);
            Rect hit = new Rect(pr.x - 5f, pr.y - 5f, pr.width + 10f, pr.height + 10f);
            bool hov = Hover(hit);
            PanelDark(pr.x, pr.y, pr.width, pr.height, hov && !gm.paused ? new Color(1.25f, 1.3f, 1.45f, 1f) : Color.white);
            Box(pr.x + pr.width * 0.5f - 6.5f, pr.y + pr.height * 0.27f, 4.5f, pr.height * 0.46f, Amber);
            Box(pr.x + pr.width * 0.5f + 2f, pr.y + pr.height * 0.27f, 4.5f, pr.height * 0.46f, Amber);
            if (!gm.paused && !gm.dying && (gm.phase == TankData.Phase.Playing || gm.phase == TankData.Phase.Intro) && Pressed(hit)) gm.TogglePause();
        }

        void DrawTouchControls()
        {
            float R = lay.dpadR;
            Vector2 dp = lay.dpad;
            Rect dr = new Rect(dp.x - R, dp.y - R, R * 2f, R * 2f);
            PanelDark(dr.x, dr.y, dr.width, dr.height, new Color(0.92f, 0.96f, 1.04f, 0.82f));
            // 方向箭头
            float off = R * 0.60f, cs = R * 0.26f;
            for (int d = 0; d < 4; d++)
            {
                bool act = gm.dpadActive && gm.touchDir == d;
                Color c = act ? Amber : new Color(1f, 0.97f, 0.9f, 0.62f);
                Vector2 p = d == 0 ? new Vector2(dp.x, dp.y - off) : d == 1 ? new Vector2(dp.x + off, dp.y) : d == 2 ? new Vector2(dp.x, dp.y + off) : new Vector2(dp.x - off, dp.y);
                if (act) DrawSprite(gm.art.Glow, p.x, p.y, R * 0.9f, R * 0.9f, new Color(1f, 0.78f, 0.35f, 0.35f));
                Chevron(p.x, p.y, cs, d, c);
            }
            // 摇杆帽
            Vector2 kc = dp + (gm.dpadActive ? gm.dpadKnob : Vector2.zero);
            float ks = R * 0.56f;
            if (gm.dpadActive) PanelLight(kc.x - ks * 0.5f, kc.y - ks * 0.5f, ks, ks, new Color(1.12f, 1.14f, 1.2f, 0.98f));
            else PanelLight(kc.x - ks * 0.5f, kc.y - ks * 0.5f, ks, ks, new Color(0.92f, 0.96f, 1.04f, 0.9f));
            Box(kc.x - ks * 0.18f, kc.y - ks * 0.18f, ks * 0.36f, ks * 0.36f, WithA(Amber, 0.9f));
            // 开火按钮
            float FR = lay.fireR;
            Vector2 fp = lay.fire;
            Rect fr = new Rect(fp.x - FR, fp.y - FR, FR * 2f, FR * 2f);
            Color ft = gm.touchFire ? new Color(1.18f, 1.12f, 1.05f, 1f) : new Color(1f, 1f, 1f, 0.95f);
            if (gm.touchFire) DrawSprite(gm.art.Glow, fp.x, fp.y, FR * 2.8f, FR * 2.8f, new Color(1f, 0.78f, 0.32f, 0.45f));
            AmberBtn(fr.x, fr.y + (gm.touchFire ? 2f : 0f), fr.width, fr.height, ft);
            Label("fire_btn", fp.x, fp.y - 16f + (gm.touchFire ? 2f : 0f), 66f, 32f, 1);
        }

        // ==================== 暂停面板 ====================
        void DrawPause()
        {
            float a = pauseAlpha;
            Box(0f, 0f, vw, vh, new Color(0.02f, 0.035f, 0.07f, 0.72f * a));
            bool live = gm.paused && a > 0.5f && Event.current != null;
            bool small = lay.small;
            float w = Mathf.Min(small ? 560f : 520f, vw - 28f);
            float h = small ? 520f : 486f;
            float x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            Panel(x, y, w, h, new Color(0.97f, 0.99f, 1.04f, 1f));
            float tsc = 0.74f + 0.26f * Ease.OutBack(a);
            float yTitle = y + 14f, titleH = 88f;
            Label("pause_title", x + w * 0.5f, yTitle, 260f, titleH, 1, 1f, null, tsc);
            Box(x + w * 0.5f - 36f, yTitle + titleH + 4f, 72f, 4f, Amber);
            float padX = 38f;
            float rowH = small ? 56f : 50f;
            float yS1 = yTitle + titleH + 14f;
            Slider(x + padX, yS1, w - padX * 2f, "music", 1, TankAudio.MusicGain, v => TankAudio.SetMusicGain(v), live);
            Slider(x + padX, yS1 + rowH, w - padX * 2f, "sfx", 2, TankAudio.SfxGain, v => TankAudio.SetSfxGain(v), live);
            float yResume = yS1 + rowH * 2f + 18f;
            float hResume = small ? 74f : 64f;
            Rect r1 = new Rect(x + padX, yResume, w - padX * 2f, hResume);
            AmberBtn(r1.x, r1.y, r1.width, r1.height, Hover(r1) && live ? new Color(1.1f, 1.1f, 1.08f, 1f) : Color.white);
            Label("resume", x + w * 0.5f, yResume + (hResume - 38f) * 0.5f, 220f, 38f, 1);
            if (live && Pressed(r1)) gm.TogglePause();
            float halfW = (w - padX * 2f - 12f) * 0.5f;
            float yAgain = yResume + hResume + 12f;
            float hAgain = small ? 68f : 58f;
            Rect r2 = new Rect(x + padX, yAgain, halfW, hAgain);
            SteelBtn(r2.x, r2.y, r2.width, r2.height, Hover(r2) && live ? new Color(1.22f, 1.28f, 1.45f, 1f) : Color.white);
            Label("restart", x + padX + halfW * 0.5f, yAgain + (hAgain - 34f) * 0.5f, 180f, 34f, 1);
            if (live && Pressed(r2)) gm.RetryRun();
            float x3 = x + padX + halfW + 12f;
            Rect r3 = new Rect(x3, yAgain, halfW, hAgain);
            SteelBtn(r3.x, r3.y, r3.width, r3.height, Hover(r3) && live ? new Color(1.22f, 1.28f, 1.45f, 1f) : Color.white);
            Label("to_menu", x3 + halfW * 0.5f, yAgain + (hAgain - 34f) * 0.5f, 180f, 34f, 1);
            if (live && Pressed(r3)) gm.BackToMenu();
            Text(x, y + h - 36f, w, 18f, "ESC / P", 12, new Color(0.6f, 0.7f, 0.86f, 0.9f), TextAnchor.MiddleCenter, true, false, false);
        }

        void Slider(float x, float y, float w, string labelKey, int id, float val, System.Action<float> onChange, bool live)
        {
            Label(labelKey, x, y + 7f, 62f, 26f);
            float tx = x + 78f, tw = w - 78f - 62f;
            float cy = y + 21f;
            Rect hit = new Rect(tx - 6f, y + 2f, tw + 12f, 38f);
            Event e = Event.current;
            if (live && e != null && e.type == EventType.MouseDown && e.button == 0 && VRectContains(hit, e.mousePosition))
            {
                dragSlider = id;
                e.Use();
            }
            if (dragSlider == id)
            {
                if (live && Input.GetMouseButton(0) && e != null)
                {
                    float mx = MouseVX;
                    float nv = Mathf.Clamp01((mx - tx) / Mathf.Max(1f, tw));
                    if (Mathf.Abs(nv - val) > 0.002f && (e.type == EventType.MouseDrag || e.type == EventType.MouseDown || e.type == EventType.Repaint))
                    {
                        val = nv;
                        onChange(nv);
                    }
                }
                else dragSlider = -1;
            }
            Box(tx - 2f, cy - 7f, tw + 4f, 14f, new Color(0.06f, 0.1f, 0.17f, 1f));
            Box(tx, cy - 5f, tw, 10f, new Color(0.13f, 0.19f, 0.3f, 1f));
            if (val > 0.005f) Box(tx, cy - 5f, tw * val, 10f, Amber);
            float kx = tx + tw * val;
            Box(kx - 8f, cy - 12f, 16f, 24f, new Color(0.06f, 0.1f, 0.17f, 1f));
            Box(kx - 6f, cy - 10f, 12f, 20f, new Color(1f, 0.96f, 0.86f, 1f));
            Box(kx - 2f, cy - 6f, 4f, 12f, new Color(1f, 0.71f, 0.18f, 1f));
            NumR(x + w, y + 10f, 22f, Mathf.RoundToInt(val * 100f) + "%", 18, Ink);
        }

        // ==================== 结算面板 ====================
        void DrawResult()
        {
            float a = Mathf.Clamp01(gm.gameOverT / 0.3f);
            Box(0f, 0f, vw, vh, new Color(0.02f, 0.03f, 0.065f, 0.78f * a));
            bool narrow = vw < 620f;
            float w = Mathf.Min(620f, vw - 24f);
            float h = narrow ? Mathf.Min(500f, vh - 30f) : 432f;
            float x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            Panel(x, y, w, h, new Color(0.98f, 1f, 1.04f, 1f));
            Box(x + 22f, y + 20f, 4f, 22f, Amber);
            Label("result_title", x + 36f, y + 18f, 140f, 26f, 0);
            if (gm.newRecord) Label("new_record", x + w - 32f, y + 14f, 116f, 32f, 2, 1f, null, 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 6f));
            float tsc = 0.7f + 0.3f * Ease.OutBack(Mathf.Clamp01(gm.gameOverT / 0.42f));
            Label("fail_title", x + w * 0.5f, y + 44f, w * 0.68f, 76f, 1, 1f, null, tsc);

            float statsY = y + 132f;
            float statsH = 124f;
            PanelDark(x + 24f, statsY, w - 48f, statsH, new Color(1f, 1f, 1.04f, 1f));
            float colL = x + 40f, colR = x + w * 0.5f + 8f;
            float vw1 = (w - 48f) * 0.5f - 30f;
            string scoreVal = gm.playerCount == 2 ? gm.score1.ToString("00000") + " / " + gm.score2.ToString("00000") : gm.score1.ToString("000000");
            DrawStatCell(colL, statsY + 8f, vw1, "stat_score", scoreVal, Amber, 0);
            DrawStatCell(colR, statsY + 8f, vw1, "stat_hi", gm.hiScore.ToString("000000"), gm.newRecord ? Gold : Ink, 1);
            DrawStatCell(colL, statsY + 64f, vw1, "stat_stage", "STAGE " + (gm.stage + 1).ToString("00"), Ink, 2);
            DrawStatCell(colR, statsY + 64f, vw1, "stat_kills", gm.killsRun.ToString("00"), Ink, 3);
            // 按钮
            bool live = gm.gameOverT > 0.35f && Event.current != null;
            float padX = narrow ? 24f : 34f;
            if (narrow)
            {
                float bh = 50f, gap = 10f;
                float by1 = y + h - 22f - bh * 2f - gap;
                Rect r1 = new Rect(x + padX, by1, w - padX * 2f, bh);
                AmberBtn(r1.x, r1.y, r1.width, r1.height, Hover(r1) && live ? new Color(1.1f, 1.1f, 1.08f, 1f) : Color.white);
                Label("retry", r1.x + r1.width * 0.5f, by1 + (bh - 30f) * 0.5f, 170f, 30f, 1);
                if (live && Pressed(r1)) gm.RetryRun();
                float by2 = by1 + bh + gap;
                Rect r2 = new Rect(x + padX, by2, w - padX * 2f, bh);
                SteelBtn(r2.x, r2.y, r2.width, r2.height, Hover(r2) && live ? new Color(1.22f, 1.28f, 1.45f, 1f) : Color.white);
                Label("to_menu", r2.x + r2.width * 0.5f, by2 + (bh - 30f) * 0.5f, 170f, 30f, 1);
                if (live && Pressed(r2)) gm.BackToMenu();
            }
            else
            {
                float bh = 58f;
                float bw = (w - padX * 2f - 14f) * 0.5f;
                float by = y + h - 22f - bh;
                Rect r1 = new Rect(x + padX, by, bw, bh);
                AmberBtn(r1.x, r1.y, r1.width, r1.height, Hover(r1) && live ? new Color(1.1f, 1.1f, 1.08f, 1f) : Color.white);
                Label("retry", r1.x + bw * 0.5f, by + (bh - 34f) * 0.5f, 180f, 34f, 1);
                if (live && Pressed(r1)) gm.RetryRun();
                Rect r2 = new Rect(x + padX + bw + 14f, by, bw, bh);
                SteelBtn(r2.x, r2.y, r2.width, r2.height, Hover(r2) && live ? new Color(1.22f, 1.28f, 1.45f, 1f) : Color.white);
                Label("to_menu", r2.x + bw * 0.5f, by + (bh - 34f) * 0.5f, 180f, 34f, 1);
                if (live && Pressed(r2)) gm.BackToMenu();
            }
        }

        void DrawStatCell(float x, float y, float w, string labelKey, string value, Color valColor, int idx)
        {
            Label(labelKey, x, y, 92f, 20f, 0, 0.95f);
            float inK = Mathf.Clamp01((gm.gameOverT - 0.18f - idx * 0.05f) / 0.25f);
            float pop = 0.75f + 0.25f * Ease.OutBack(inK);
            float a = Mathf.Clamp01(inK * 1.6f);
            ScaledNumL(x, y + 24f, w, 34f, value, 26, valColor, a, pop);
        }
    }
}

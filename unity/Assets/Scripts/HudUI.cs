using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>Q 版即时模式 HUD：中文标题贴图 + Kenney 英文字体、圆角面板、小地图、码表弧线；无陀螺仪小屏才显示左右键。</summary>
    public class HudUI : MonoBehaviour
    {
        private GameManager gm;
        private InputManager input;
        private float u = 1f;
        private float vw = 1280f, vh = 720f;
        private float styledU = -1f;

        private Font fontWide, fontNarrow;
        private GUIStyle panelSt, btnSt, btnCoolSt;
        private readonly Dictionary<string, GUIStyle> textStyles = new Dictionary<string, GUIStyle>();
        private readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        private bool stylesReady;

        private static readonly Color Ink = new Color(1f, 0.97f, 0.94f);
        private static readonly Color Yellow = new Color(1f, 0.88f, 0.42f);
        private static readonly Color Cyan = new Color(0.42f, 0.92f, 1f);
        private static readonly Color Pink = new Color(1f, 0.43f, 0.68f);
        private static readonly Color Dim = new Color(0.78f, 0.76f, 0.92f);
        private static readonly Color PanelDark = new Color(0.07f, 0.055f, 0.19f, 0.84f);
        private static readonly Color PanelSoft = new Color(0.09f, 0.07f, 0.22f, 0.72f);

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

        private static Texture2D MakeSolid(Color c)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.SetPixels(new[] { c, c, c, c });
            t.Apply();
            return t;
        }

        private void EnsureStyles()
        {
            if (stylesReady) return;
            stylesReady = true;
            fontWide = Resources.Load<Font>("Fonts/KenneyFuture");
            fontNarrow = Resources.Load<Font>("Fonts/KenneyFutureNarrow");
            if (fontWide == null) fontWide = GUI.skin.font;
            if (fontNarrow == null) fontNarrow = fontWide;

            var panelTex = Tex("UI/ui_panel") ?? MakeSolid(Color.white);
            panelSt = new GUIStyle
            {
                border = new RectOffset(16, 16, 16, 16), padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0),
                stretchWidth = true, stretchHeight = true
            };
            panelSt.normal.background = panelTex;

            btnSt = MakeButtonStyle(Tex("UI/ui_btn") ?? MakeSolid(Color.white));
            btnCoolSt = MakeButtonStyle(Tex("UI/ui_btn_cool") ?? MakeSolid(Color.white));
        }

        private GUIStyle MakeButtonStyle(Texture2D tex)
        {
            var st = new GUIStyle
            {
                border = new RectOffset(24, 24, 24, 24), font = fontWide, alignment = TextAnchor.MiddleCenter,
                richText = false, wordWrap = false, clipping = TextClipping.Clip,
                padding = new RectOffset(10, 10, 4, 10), margin = new RectOffset(0, 0, 0, 0)
            };
            st.normal.background = tex; st.hover.background = tex; st.active.background = tex; st.focused.background = tex;
            st.normal.textColor = new Color(0.16f, 0.08f, 0.3f);
            st.hover.textColor = st.normal.textColor; st.active.textColor = st.normal.textColor; st.focused.textColor = st.normal.textColor;
            return st;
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

        // ==================== 绘制辅助 ====================
        private void Box(float x, float y, float w, float h, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(x * u, y * u, w * u, h * u), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void DrawTex(string path, float x, float y, float w, float h)
        {
            var t = Tex(path);
            if (t != null) GUI.DrawTexture(new Rect(x * u, y * u, w * u, h * u), t, ScaleMode.StretchToFill, true);
        }

        /// <summary>按原始宽高比绘制 PNG（对齐：0 左 1 中 2 右），垂直方向在 [y, y+maxH] 内居中。</summary>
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

        private void LabelSprite(string key, float x, float y, float maxW, float maxH, int align = 0, float alpha = 1f)
        {
            Sprite("UI/Labels/" + key, x, y, maxW, maxH, Color.white, align, alpha);
        }

        private void RoundBox(float x, float y, float w, float h, Color tint)
        {
            var old = GUI.backgroundColor; GUI.backgroundColor = tint;
            GUI.Box(new Rect(x * u, y * u, w * u, h * u), GUIContent.none, panelSt);
            GUI.backgroundColor = old;
        }

        private bool RoundButton(float x, float y, float w, float h, Color tint, string text = "", int fontSize = 20, Color? textColor = null, bool cool = false)
        {
            Rect r = new Rect(x * u, y * u, w * u, h * u);
            bool hover = r.Contains(Event.current.mousePosition) && !input.smallScreen;
            var oldBg = GUI.backgroundColor; var oldCt = GUI.contentColor;
            Color bg = hover ? Color.Lerp(tint, Color.white, 0.22f) : tint;
            GUI.backgroundColor = bg;
            if (textColor.HasValue) GUI.contentColor = textColor.Value;
            var st = cool ? btnCoolSt : btnSt;
            if (fontSize > 0)
            {
                int keySize = Mathf.Max(9, Mathf.RoundToInt(fontSize * u));
                if (st.fontSize != keySize) st.fontSize = keySize;
            }
            bool hit = GUI.Button(r, text, st);
            GUI.backgroundColor = oldBg; GUI.contentColor = oldCt;
            return hit;
        }

        private void Text(float x, float y, float w, float h, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool narrow = false, bool bold = false, bool shadow = true)
        {
            var st = TextSt(size, anchor, narrow, bold);
            var r = new Rect(x * u, y * u, w * u, h * u);
            if (shadow)
            {
                Color sc = new Color(0.05f, 0.03f, 0.14f, 0.75f * color.a);
                st.normal.textColor = sc;
                GUI.Label(new Rect(r.x + 2f * u, r.y + 2.5f * u, r.width, r.height), text, st);
            }
            st.normal.textColor = color;
            GUI.Label(r, text, st);
        }

        /// <summary>在像素坐标系里画一条可旋转线段（用 1x1 贴图）。</summary>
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

        // ==================== 菜单 ====================
        private void DrawMenu()
        {
            var def = GameData.Tracks[Mathf.Clamp(gm.trackIndex, 0, GameData.Tracks.Length - 1)];
            float pw = Mathf.Min(560f, vw - 36f);
            float ph = Mathf.Min(676f, vh - 30f);
            float px = 26f, py = 22f;
            RoundBox(px, py, pw, ph, new Color(0.07f, 0.05f, 0.18f, 0.86f));
            // 顶部霓虹条
            Box(px + 24f, py + ph - 6f, pw - 48f, 3f, new Color(1f, 0.43f, 0.68f, 0.8f));

            Sprite("UI/logo", px + 26f, py + 10f, 400f, 150f, Color.white);
            LabelSprite("menu_sub", px + 32f, py + 160f, 470f, 26f);
            Sprite("UI/track_" + def.id, px + 20f, py + 190f, 320f, 86f, Color.white);
            // 当前车手（中文名 PNG + 车手主色条）
            int drvIdx = gm.selectedChar % GameData.KartNames.Length;
            LabelSprite("driver", px + pw - 150f, py + 204f, 56f, 20f, 2);
            LabelSprite("name_" + drvIdx, px + pw - 166f, py + 228f, 110f, 32f, 2);
            Box(px + pw - 116f, py + 262f, 98f, 5f, GameData.KartColors[drvIdx % GameData.KartColors.Length]);

            float bx = px + 28f, bw = pw - 56f, bh = 48f, gap = 10f, y = py + 292f;
            MenuRow(bx, y, bw, bh, "track", "val_track_" + gm.trackIndex, () => gm.CycleTrack(-1), () => gm.CycleTrack(1)); y += bh + gap;
            MenuRow(bx, y, bw, bh, "mode", "val_mode_" + gm.mode, () => gm.CycleMode(-1), () => gm.CycleMode(1)); y += bh + gap;
            MenuRow(bx, y, bw, bh, "driver", "val_driver_" + drvIdx, () => gm.CycleCharacter(-1), () => gm.CycleCharacter(1)); y += bh + gap;
            MenuRow(bx, y, bw, bh, "level", "val_level_" + gm.difficulty, () => gm.CycleDifficulty(-1), () => gm.CycleDifficulty(1)); y += bh + 14f;

            // 开始按钮：先画一层深色描边阴影，再画按钮本体与中文标题
            RoundBox(bx, y + 6f, bw, 74f, new Color(0.1f, 0.05f, 0.24f, 0.75f));
            float pulse = 0.9f + 0.1f * Mathf.Sin(Time.unscaledTime * 4.5f);
            bool start = RoundButton(bx, y, bw, 74f, new Color(1f, 0.86f * pulse + 0.12f, 0.5f, 1f), "", 0);
            LabelSprite("start", bx + bw * 0.5f, y + 10f, 232f, 50f, 1);
            Text(bx + bw - 64f, y + 12f, 52f, 50f, ">>", 20, new Color(0.3f, 0.12f, 0.3f), TextAnchor.MiddleRight);
            if (start) gm.StartRace();
            y += 74f + 12f;

            bool touch = input != null && input.smallScreen;
            if (touch)
            {
                LabelSprite("hint_touch", bx + 2f, y, bw - 4f, 19f, 0, 0.95f);
                y += 20f;
            }
            else
            {
                LabelSprite("hint_keys", bx + 2f, y, bw - 4f, 19f, 0, 0.95f);
                y += 20f;
            }
            LabelSprite(gm.gyroOn ? "hint_gyro_on" : "hint_gyro_off", bx + 2f, y, bw - 4f, 19f, 0, gm.gyroOn ? 1f : 0.8f);

            Text(vw - 460f, vh - 26f, 444f, 22f, "KENNEY.NL CC0 3D + UI KIT  |  UNITY 6 WEBGL", 11, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleRight, true);
        }

        /// <summary>圆形箭头小按钮（左 / 右切换项）。</summary>
        private void ArrowIcon(float cx, float cy, float size, bool left, Color tint)
        {
            var tex = Tex("UI/btn_round");
            var old = GUI.color;
            GUI.color = tint;
            if (tex != null) GUI.DrawTexture(new Rect((cx - size * 0.5f) * u, (cy - size * 0.5f) * u, size * u, size * u), tex, ScaleMode.StretchToFill, true);
            else GUI.DrawTexture(new Rect((cx - size * 0.5f) * u, (cy - size * 0.5f) * u, size * u, size * u), Texture2D.whiteTexture);
            GUI.color = old;
            LabelSprite(left ? "arrow_l" : "arrow_r", cx, cy - size * 0.3f, size * 0.5f, size * 0.6f, 1);
        }

        /// <summary>中文菜单行：分类标签 + ◀ 中文当前值 ▶（点击箭头左右切换，点击整行向后切换）。</summary>
        private void MenuRow(float x, float y, float w, float h, string labelKey, string valueKey, System.Action onPrev, System.Action onNext)
        {
            Rect r = new Rect(x * u, y * u, w * u, h * u);
            Rect zoneL = new Rect((x + 94f) * u, r.y, 46f * u, r.height);
            Rect zoneR = new Rect((x + w - 52f) * u, r.y, 52f * u, r.height);
            Event e = Event.current;
            bool hover = r.Contains(e.mousePosition);
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
            {
                if (zoneL.Contains(e.mousePosition)) onPrev();
                else onNext();
                e.Use();
            }
            Color bg = hover ? new Color(0.83f, 0.87f, 1f, 0.98f) : new Color(0.72f, 0.78f, 1f, 0.92f);
            RoundBox(x, y, w, h, bg);
            LabelSprite(labelKey, x + 16f, y + 9f, 74f, 30f);
            Color ac = zoneL.Contains(e.mousePosition) ? new Color(0.46f, 0.38f, 1f, 1f) : new Color(0.36f, 0.34f, 0.78f, 0.95f);
            Color ac2 = zoneR.Contains(e.mousePosition) ? new Color(0.46f, 0.38f, 1f, 1f) : new Color(0.36f, 0.34f, 0.78f, 0.95f);
            ArrowIcon(x + 117f, y + h * 0.5f, 34f, true, ac);
            ArrowIcon(x + w - 27f, y + h * 0.5f, 34f, false, ac2);
            // 当前值（中文 PNG），按比例缩放到可用宽度内
            LabelSprite(valueKey, x + 144f, y + (h - 26f) * 0.5f, w - 144f - 58f, 26f, 0);
            // 右下角提示可切换的小圆点指示
            string suffix = valueKey.Substring(valueKey.LastIndexOf('_') + 1);
            int.TryParse(suffix, out int curIdx);
            int total = valueKey.StartsWith("val_track") ? 4 : (valueKey.StartsWith("val_driver") ? 6 : 3);
            for (int d = 0; d < total; d++)
            {
                float dx = x + w - 58f - (total - 1 - d) * 9f;
                Box(dx, y + h - 9f, 5f, 5f, d == curIdx ? new Color(0.28f, 0.2f, 0.62f, 0.9f) : new Color(0.28f, 0.2f, 0.62f, 0.28f));
            }
        }

        // ==================== 比赛 HUD ====================
        private void DrawHud()
        {
            var p = gm.player;
            if (p == null) return;
            float m = 16f;

            // 左上：名次
            RoundBox(m, m, 164f, 88f, PanelDark);
            LabelSprite("pos", m + 14f, m + 8f, 58f, 22f);
            Text(m + 12f, m + 24f, 96f, 58f, gm.playerRank.ToString(), 48, Yellow, TextAnchor.MiddleLeft, false, false);
            Text(m + 78f, m + 44f, 80f, 30f, "/ " + (gm.mode == 1 ? 1 : gm.karts.Count), 17, Dim, TextAnchor.MiddleLeft, true);

            // 圈数 / 时间
            RoundBox(m, m + 96f, 120f, 46f, PanelSoft);
            LabelSprite("lap", m + 12f, m + 106f, 44f, 20f);
            Text(m + 58f, m + 102f, 60f, 34f, Mathf.Min(p.lap, gm.TotalLaps) + "/" + gm.TotalLaps, 20, Ink, TextAnchor.MiddleLeft, false, false);
            RoundBox(m + 128f, m + 96f, 156f, 46f, PanelSoft);
            LabelSprite("time", m + 138f, m + 106f, 44f, 20f);
            Text(m + 184f, m + 102f, 96f, 34f, GameManager.FormatTime(gm.raceTime), 16, Ink, TextAnchor.MiddleLeft, true, false);

            // 小地图
            DrawMinimap(m, m + 150f, 148f, 114f);

            // 右上：码表
            float rx = vw - 246f;
            RoundBox(rx, m, 230f, 92f, PanelDark);
            LabelSprite("speed", rx + 14f, m + 9f, 54f, 20f);
            int kmh = Mathf.RoundToInt(p.speed * GameData.DisplaySpeedScale);
            Color spCol = p.boostTime > 0f ? Cyan : Ink;
            Text(rx + 56f, m + 14f, 162f, 62f, kmh.ToString(), 46, spCol, TextAnchor.MiddleRight, false, false);
            Text(rx + 18f, m + 66f, 100f, 18f, "KM/H", 12, Dim, TextAnchor.MiddleLeft, true);
            // 弧形刻度（放在氮气条下方，避免重叠）
            float acx = rx + 115f, acy = m + 214f, arad = 58f;
            DrawSpeedArc(acx, acy, arad, Mathf.Clamp01(p.speed / (GameData.MaxSpeed * 1.36f)));
            // 氮气条
            float nx = rx, ny = m + 98f, nw = 230f, nh = 42f;
            RoundBox(nx, ny, nw, nh, PanelSoft);
            Text(nx + 14f, ny + 5f, 100f, 18f, "N2O", 13, Yellow, TextAnchor.MiddleLeft, false, false);
            Text(nx + nw - 66f, ny + 5f, 54f, 18f, Mathf.RoundToInt(p.energy) + "%", 13, p.energy >= 100f ? Yellow : Cyan, TextAnchor.MiddleRight, true);
            Box(nx + 14f, ny + 26f, nw - 28f, 10f, new Color(1f, 1f, 1f, 0.14f));
            float fill = (nw - 28f) * Mathf.Clamp01(p.energy / 100f);
            if (p.energy >= 100f)
            {
                float pl = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 9f);
                Box(nx + 14f, ny + 24f, fill, 14f, new Color(1f, 0.9f, 0.4f, 0.35f * pl));
                Box(nx + 14f, ny + 26f, fill, 10f, Yellow);
            }
            else Box(nx + 14f, ny + 26f, fill, 10f, Cyan);

            // 顶部中央横幅
            if (!string.IsNullOrEmpty(gm.bannerText))
            {
                if (!string.IsNullOrEmpty(gm.bannerKey))
                {
                    LabelSprite(gm.bannerKey, vw * 0.5f, 96f, 540f, 110f, 1);
                }
                else
                {
                    float bw = Mathf.Max(240f, gm.bannerText.Length * 22f + 70f);
                    RoundBox(vw * 0.5f - bw * 0.5f, 112f, bw, 56f, new Color(0.07f, 0.05f, 0.2f, 0.82f));
                    Box(vw * 0.5f - bw * 0.5f + 24f, 164f, bw - 48f, 4f, Pink);
                    Text(vw * 0.5f - bw * 0.5f, 110f, bw, 54f, gm.bannerText, 26, Yellow, TextAnchor.MiddleCenter, false, false);
                }
            }

            // 左下提示
            if (gm.gyroOn)
            {
                float gx = m, gy = vh - 114f;
                RoundBox(gx, gy, 300f, 74f, new Color(0.06f, 0.14f, 0.28f, 0.86f));
                LabelSprite("gyro_tip", gx + 16f, gy + 9f, 110f, 24f);
                float bx0 = gx + 16f, bwid = 268f, by = gy + 44f;
                Box(bx0, by, bwid, 10f, new Color(1f, 1f, 1f, 0.16f));
                float bar = Mathf.Clamp01(input.steer * 0.5f + 0.5f) * bwid;
                Box(bx0, by, bar, 10f, Cyan);
                Box(bx0 + bwid * 0.5f - 1f, by - 3f, 2f, 16f, new Color(0.04f, 0.05f, 0.12f, 0.95f));
                LabelSprite("gyro_tip2", gx, gy + 78f, 320f, 18f, 0, 0.9f);
            }
            else if (!input.smallScreen)
            {
                float gx = m, gy = vh - 56f;
                RoundBox(gx, gy, 420f, 40f, PanelDark);
                if (p.drifting) LabelSprite("drift_tip2", gx + 16f, gy + 6f, 150f, 28f);
                else LabelSprite("drift_tip", gx + 16f, gy + 8f, 300f, 24f);
            }
        }

        private void DrawSpeedArc(float cx, float cy, float radius, float pct)
        {
            const int ticks = 23;
            for (int i = 0; i < ticks; i++)
            {
                float t = i / (float)(ticks - 1);
                float ang = Mathf.Lerp(148f, 392f, t) * Mathf.Deg2Rad;
                float dx = Mathf.Cos(ang), dy = Mathf.Sin(ang);
                bool lit = t <= pct + 0.001f;
                Color c = t < 0.55f ? new Color(0.35f, 0.9f, 1f) : (t < 0.82f ? new Color(1f, 0.88f, 0.35f) : new Color(1f, 0.42f, 0.66f));
                if (!lit) c = new Color(1f, 1f, 1f, 0.18f);
                float r1 = radius - 2f;
                float r0 = radius - (lit ? 15f : 9f);
                Vector2 a = new Vector2(cx + dx * r0, cy + dy * r0) * u;
                Vector2 b = new Vector2(cx + dx * r1, cy + dy * r1) * u;
                DrawSegment(a, b, 6.5f * u, c);
            }
        }

        private void DrawMinimap(float x, float y, float w, float h)
        {
            var tb = gm.trackBuilder;
            if (tb == null || tb.minimap == null || tb.minimap.Length < 2) return;
            RoundBox(x, y, w, h, new Color(0.06f, 0.05f, 0.16f, 0.74f));
            float pad = 13f;
            float iw = w - pad * 2f, ih = h - pad * 2f;
            var pts = tb.minimap;
            Color roadCol = new Color(1f, 1f, 1f, 0.82f);
            for (int i = 0; i < pts.Length; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % pts.Length];
                Vector2 pa = new Vector2(x + pad + a.x * iw, y + pad + a.y * ih) * u;
                Vector2 pb = new Vector2(x + pad + b.x * iw, y + pad + b.y * ih) * u;
                DrawSegment(pa, pb, 3.4f * u, roadCol);
            }
            for (int i = 0; i < gm.karts.Count; i++)
            {
                var k = gm.karts[i];
                if (k == null || !k.gameObject.activeSelf) continue;
                Vector2 mp = tb.MinimapPos(k.s);
                float px = (x + pad + mp.x * iw) * u, py = (y + pad + mp.y * ih) * u;
                float r = (k == gm.player ? 6.5f : 4.2f) * u;
                var dot = Tex("UI/glow_dot");
                var old = GUI.color;
                GUI.color = k == gm.player ? new Color(1f, 0.9f, 0.3f) : k.color;
                if (dot != null) GUI.DrawTexture(new Rect(px - r, py - r, r * 2f, r * 2f), dot, ScaleMode.StretchToFill, true);
                else GUI.DrawTexture(new Rect(px - r * 0.5f, py - r * 0.5f, r, r), Texture2D.whiteTexture);
                GUI.color = old;
            }
        }

        private void DrawCountdown()
        {
            int n = Mathf.CeilToInt(gm.countdown);
            if (n > 0)
            {
                float pop = 1f + Mathf.Clamp01((gm.countdown - (n - 1)) - 0.72f) * 0.55f;
                RoundBox(vw * 0.5f - 86f, 176f, 172f, 150f, new Color(0.05f, 0.035f, 0.15f, 0.55f));
                Text(vw * 0.5f - 100f, 168f, 200f, 156f, n.ToString(), Mathf.RoundToInt(112f * pop), Ink, TextAnchor.MiddleCenter, false, false);
            }
            else LabelSprite("go", vw * 0.5f, 168f, 320f, 150f, 1);

            string hintKey = gm.gyroOn ? "gyro_count" : (input.smallScreen ? "touch_hint" : "perfect_hint");
            float hw = Mathf.Min(620f, vw - 30f);
            LabelSprite(hintKey, vw * 0.5f, 346f, Mathf.Min(460f, hw), 34f, 1);
        }

        // ==================== 结算 ====================
        private void DrawResults()
        {
            float w = Mathf.Min(690f, vw - 30f);
            float h = Mathf.Min(548f, vh - 24f);
            float x = (vw - w) * 0.5f, y = (vh - h) * 0.5f;
            Box(0f, 0f, vw, vh, new Color(0.02f, 0.015f, 0.06f, 0.72f));
            RoundBox(x, y, w, h, new Color(0.07f, 0.05f, 0.18f, 0.97f));
            Box(x + 28f, y + h - 6f, w - 56f, 3f, new Color(1f, 0.43f, 0.68f, 0.85f));
            LabelSprite("result_title", x + 34f, y + 22f, 140f, 24f);

            string titleKey = gm.mode == 1 ? "goodrun" : (gm.playerRank == 1 ? "champion" : (gm.playerRank <= 3 ? "podium" : "goodrun"));
            LabelSprite(titleKey, x + 30f, y + 46f, 380f, 92f);

            float sy = y + 140f;
            LabelSprite("final_rank", x + 36f, sy + 2f, 92f, 22f);
            Text(x + 138f, sy - 2f, 90f, 30f, gm.playerRank + " / " + (gm.mode == 1 ? 1 : gm.karts.Count), 18, Yellow, TextAnchor.MiddleLeft, false, false);
            LabelSprite("best_lap", x + 250f, sy + 2f, 70f, 22f);
            Text(x + 328f, sy - 2f, 130f, 30f, gm.bestLap > 0f ? GameManager.FormatTime(gm.bestLap) : "--:--", 17, Cyan, TextAnchor.MiddleLeft, false, false);
            LabelSprite("coin", x + w - 160f, sy + 2f, 48f, 22f);
            Text(x + w - 104f, sy - 2f, 80f, 30f, "x " + gm.player.coinCount, 18, Yellow, TextAnchor.MiddleLeft, false, false);

            float ry = y + 182f;
            if (gm.resultRows != null)
            {
                for (int i = 0; i < gm.resultRows.Length; i++)
                {
                    var row = gm.resultRows[i];
                    bool me = row.player;
                    if (me) RoundBox(x + 28f, ry - 2f, w - 56f, 36f, new Color(1f, 0.45f, 0.68f, 0.55f));
                    else Box(x + 28f, ry - 2f, w - 56f, 36f, new Color(1f, 1f, 1f, 0.05f));
                    Text(x + 46f, ry - 1f, 30f, 34f, (i + 1).ToString(), 16, me ? Yellow : Ink, TextAnchor.MiddleCenter, false, false);
                    LabelSprite("name_" + row.driver, x + 92f, ry + 5f, 72f, 26f, 0, 1f);
                    if (me) LabelSprite("you", x + 170f, ry + 6f, 44f, 22f, 0, 1f);
                    Text(x + w - 210f, ry - 1f, 170f, 34f, GameManager.FormatTime(row.time), 15, me ? Color.white : Ink, TextAnchor.MiddleRight, true, false, false);
                    ry += 40f;
                }
            }
            float by = y + h - 74f;
            bool again = RoundButton(x + 34f, by, 286f, 52f, new Color(1f, 0.86f, 0.5f, 1f), "", 0);
            LabelSprite("again", x + 34f + 143f, by + 9f, 150f, 34f, 1);
            if (again) gm.StartRace();
            bool menu = RoundButton(x + 336f, by, 286f, 52f, new Color(0.74f, 0.8f, 1f, 0.94f), "", 0, null, true);
            LabelSprite("menu", x + 336f + 143f, by + 9f, 150f, 34f, 1);
            if (menu) gm.BackToMenu();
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
                float gs = size * (1.34f + 0.08f * Mathf.Sin(Time.unscaledTime * 9f));
                GUI.color = new Color(1f, 0.93f, 0.45f, 0.85f);
                var gt = Tex("UI/glow_dot");
                if (gt != null) GUI.DrawTexture(new Rect((cx - gs * 0.5f) * u, (cy - gs * 0.5f) * u, gs * u, gs * u), gt, ScaleMode.StretchToFill, true);
                GUI.color = og;
            }
            float press = held ? 2.5f : 0f;
            var tex = Tex("UI/btn_round");
            var old = GUI.color;
            GUI.color = held ? Color.Lerp(tint, Color.white, 0.4f) : tint;
            if (tex != null) GUI.DrawTexture(new Rect(r.x, r.y + press * u, r.width, r.height), tex, ScaleMode.StretchToFill, true);
            else
            {
                GUI.color = new Color(tint.r, tint.g, tint.b, 0.72f);
                GUI.DrawTexture(new Rect(r.x, r.y + press * u, r.width, r.height), Texture2D.whiteTexture);
            }
            GUI.color = old;
            float lw = size * 0.56f, lh = size * 0.36f;
            LabelSprite(labelKey, cx, cy - lh * 0.5f + press, lw, lh, 1);
            return held;
        }

        private void DrawTouch()
        {
            if (input == null || !input.smallScreen) return;
            float baseY = vh - 74f;
            if (!gm.gyroOn)
            {
                input.btnLeft = HoldCircle(78f, baseY, 112f, "left", ref input.btnLeft, new Color(0.72f, 0.72f, 1f, 1f));
                input.btnRight = HoldCircle(206f, baseY, 112f, "right", ref input.btnRight, new Color(0.72f, 0.72f, 1f, 1f));
            }
            bool ready = gm.player != null && gm.player.energy >= 100f;
            input.btnBrake = HoldCircle(vw - 292f, baseY - 12f, 86f, "brake", ref input.btnBrake, new Color(0.66f, 0.62f, 0.88f, 1f));
            input.btnNitro = HoldCircle(vw - 196f, baseY - 44f, 104f, "nitro", ref input.btnNitro, new Color(0.42f, 0.74f, 1f, 1f), ready);
            input.btnDrift = HoldCircle(vw - 86f, baseY - 6f, 126f, "drift", ref input.btnDrift, new Color(1f, 0.44f, 0.64f, 1f));
        }
    }
}

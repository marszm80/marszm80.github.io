using UnityEngine;

namespace Marszm80.SteelVanguard
{
    /// <summary>响应式界面布局（720 高虚拟坐标系）：横屏侧栏 / 竖屏顶栏 + 触屏虚拟方向键与开火键。</summary>
    public class TankLayout
    {
        public float u = 1f, vw = 1280f, vh = 720f;
        public bool portrait, small, showTouch;
        public Rect play;    // 战场（正方形）
        public Rect panel;   // 横屏：右侧信息栏；竖屏：顶部信息条
        public float cell;   // 每格虚拟像素
        public Vector2 dpad, fire;
        public float dpadR, fireR;

        public const float Grid = TankData.Grid;

        public static TankLayout Compute(bool smallScreen)
        {
            var l = new TankLayout();
            l.u = Mathf.Max(0.45f, Screen.height / 720f);
            l.vw = Screen.width / l.u;
            l.vh = 720f;
            l.small = smallScreen;
            l.portrait = l.vw < 900f;
            if (l.portrait)
            {
                float topH = 58f;
                float bottomH = smallScreen ? 176f : 46f;
                float size = Mathf.Min(l.vw - 12f, l.vh - topH - 6f - bottomH - 8f);
                size = Mathf.Max(220f, size);
                float px = (l.vw - size) * 0.5f, py = topH + 6f;
                l.play = new Rect(px, py, size, size);
                l.panel = new Rect(4f, 4f, l.vw - 8f, topH - 2f);
                l.cell = size / Grid;
                if (smallScreen)
                {
                    l.showTouch = true;
                    l.dpad = new Vector2(88f, l.vh - 96f); l.dpadR = 72f;
                    l.fire = new Vector2(l.vw - 86f, l.vh - 98f); l.fireR = 58f;
                }
            }
            else
            {
                float size = Mathf.Min(612f, l.vh - 84f);
                float panelW = smallScreen ? 360f : 268f;
                float gap = 14f;
                float total = size + gap + panelW;
                float gx = (l.vw - total) * 0.5f;
                float py = (l.vh - size) * 0.5f - 8f;
                l.play = new Rect(gx, py, size, size);
                l.panel = new Rect(gx + size + gap, py, panelW, size);
                l.cell = size / Grid;
                if (smallScreen)
                {
                    l.showTouch = true;
                    float leftM = Mathf.Max(0f, gx), rightM = Mathf.Max(0f, l.vw - (gx + total));
                    l.dpadR = Mathf.Clamp(leftM * 0.40f, 52f, 112f);
                    l.dpad = new Vector2(leftM * 0.5f, l.vh - 150f);
                    l.fireR = Mathf.Clamp(rightM * 0.40f, 46f, 92f);
                    l.fire = new Vector2(l.vw - rightM * 0.5f, l.vh - 150f);
                }
            }
            return l;
        }

        public Vector2 TileToVirtual(float x, float y)
        {
            return new Vector2(play.x + x * cell, play.y + y * cell);
        }
        public Rect TileRect(float x, float y, float w, float h)
        {
            return new Rect(play.x + x * cell, play.y + y * cell, w * cell, h * cell);
        }
        public float VirtualToCssX(float vx) => vx * u;
        public float VirtualToCssY(float vy) => vy * u;
    }
}

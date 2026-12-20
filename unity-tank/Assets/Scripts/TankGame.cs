using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.SteelVanguard
{
    /// <summary>
    /// 《钢铁防线》3D 等轴坦克对战 —— 主控制器。
    /// 参考 Unity Learn「Tanks」玩法：选择坦克与战场 → 回合制对战（先取 3 回合胜利）→ WASD 驾驶 + 蓄力炮击，
    /// 炮弹抛物线飞行、落地溅射伤害、坦克血量 / 护盾 / 补给、AI 对手（可 1v1 / 1v3 / 双人 2v2）、动态取景摄像机。
    /// </summary>
    public class TankGame : MonoBehaviour
    {
        // ==================== 常量 ====================
        public const float CamFov = 34f;
        public const float CamPitch = 40f;

        // ==================== 全局状态 ====================
        public TankData.Phase phase = TankData.Phase.Menu;
        public bool paused;
        public bool smallScreen, touchDevice;
        public float hudU = 1f, vw = 1280f;
        public TankHud hud;

        // 菜单
        public int menuMode, menuDiff = 1, menuTank, menuLevel, menuRow;
        public float menuT = 0f, menuSelectT = 9f, fade = 1f, flash = 0f;
        public float menuCardRight = 0.6f; // HUD 写入：菜单卡片右边缘占屏宽比例

        // 对局
        public int curMode, curDiff, curTank, curLevel;
        public int roundNo = 1;
        public int[] roundWins = new int[2];
        public bool matchWon;
        public float introT, roundEndT, matchEndT, goFlashT;
        public int statShots, statHits, statDamage;
        public int playTimeSec;

        // 触控
        public bool joyActive;
        public Vector2 joyBase, joyKnob;
        public float joyRadius = 58f;
        public Vector2 fireCenter;
        public float fireRadius = 54f;
        public bool touchFireHeld;
        public float touchScale = 1f;
        int joyFinger = -1, fireFinger = -1;
        float touchFwd, touchTurn;

        // ==================== 实体类型 ====================
        public class TankUnit
        {
            public bool dead;
            public int human = -1;       // 0=1P 1=2P -1=AI
            public int team;             // 0 我方 1 敌方
            public int cls;
            public bool p2;
            public int livery;
            public TankData.TankClassDef def;
            public float hp, maxHp, hpMul = 1f, dmgMul = 1f;
            public Vector3 pos, vel;
            public float yaw;
            public float speed;
            public float fireCd;
            public bool charging;
            public float charge;
            public float shieldT, rapidT, speedT;
            public float spawnT, spawnDur;
            public float hitT;
            public float recoil;
            public float trackPhase;
            public float smokeT;
            public float aiThinkT, aiFireT, aiAimErr, aiWander, aiStrafe, aiChargeTarget, aiHoldT, aiYawErr;
            public bool aiWasCharging;
            // 视觉
            public Transform root, hull, turret;
            public GameObject shadowGo, ringGo, shieldGo;
            public MeshRenderer shieldR, ringR;
        }

        public class Shell
        {
            public bool active;
            public TankUnit owner;
            public int team;
            public Vector3 pos, vel;
            public float baseDmg, blast, radius, age, life, trailT, charge;
            public GameObject go;
            public MeshRenderer r;
        }

        public class Pickup
        {
            public bool active;
            public TankData.PowerType type;
            public Vector3 pos;
            public float age, life;
            public GameObject go;
        }

        public class Particle
        {
            public bool active;
            public int type;             // 0 光球 / 1 碎片 / 2 地面光斑 / 3 光环
            public Vector3 pos, vel, spinAx;
            public float g, drag, life, maxLife, s0, s1, spin, a0, alphaPow;
            public Color c0, c1;
            public bool floor;
            public GameObject go;
            public MeshRenderer r;
            public MaterialPropertyBlock mpb;
        }

        public class FloatFx
        {
            public Vector3 pos;
            public float t, dur, rise, size;
            public string text, labelKey;
            public Color color;
        }

        // ==================== 场景对象 ====================
        public Camera cam;
        Light sun;
        Transform levelRoot, tankRoot, fxRoot, pkRoot;
        BuiltLevel arena;
        int arenaIndex = -1;

        public readonly List<TankUnit> tanks = new List<TankUnit>();
        public readonly List<Shell> shells = new List<Shell>();
        public readonly List<Pickup> pickups = new List<Pickup>();
        public readonly List<FloatFx> floats = new List<FloatFx>();
        readonly List<Particle>[] pools = { new List<Particle>(), new List<Particle>(), new List<Particle>(), new List<Particle>() };
        readonly int[] poolNext = new int[4];

        // 吸引模式（菜单演示）
        float attractRespawnT;

        // 时序 / 镜头
        float slowT, slowScale;
        public int roundWinner;
        float confettiT;
        float camDist = -1f, camYaw = 45f;
        Vector3 camFocus = Vector3.zero;
        float shakeT, shakeDur, shakeAmp;
        public Vector3 shakeOff;

        static readonly int[][] AiClasses =
        {
            new[] { -1 },         // 1v1：镜像玩家坦克（公平对决）
            new[] { 0, 3, 1 },    // 1v3：三辆轻中型敌军
            new[] { 0, 1 },       // 2v2：两辆敌军
        };

        // ==================== 生命周期 ====================
        void Awake()
        {
            Application.targetFrameRate = 60;
            TankAudio.Init(gameObject);
            smallScreen = TankBridgeSmallScreen() != 0;
            touchDevice = TankBridgeIsTouch() != 0;

            float music = PlayerPrefs.GetFloat("sv_music", 0.82f);
            float sfx = PlayerPrefs.GetFloat("sv_sfx", 0.88f);
            TankAudio.SetMusicGain(music);
            TankAudio.SetSfxGain(sfx);

            // 摄像机
            cam = FindFirstObjectByType<Camera>();
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            cam.orthographic = false;
            cam.fieldOfView = CamFov;
            cam.nearClipPlane = 0.4f;
            cam.farClipPlane = 480f;
            cam.allowMSAA = true;
            TankModels.EnsureMaterials();

            // 太阳光
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform, false);
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.None;

            levelRoot = new GameObject("LevelRoot").transform; levelRoot.SetParent(transform, false);
            tankRoot = new GameObject("TankRoot").transform; tankRoot.SetParent(transform, false);
            fxRoot = new GameObject("FxRoot").transform; fxRoot.SetParent(transform, false);
            pkRoot = new GameObject("PickupRoot").transform; pkRoot.SetParent(transform, false);

            BuildPools();
            hud = new TankHud(this);
            EnterMenu(true);
        }

        void OnGUI()
        {
            if (hud == null) hud = new TankHud(this);
            hud.Draw();
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern int M80_SmallScreen();
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern int M80_IsTouch();
#else
        private static int M80_SmallScreen() { return 0; }
        private static int M80_IsTouch() { return 0; }
#endif
        static int TankBridgeSmallScreen() { return M80_SmallScreen(); }
        static int TankBridgeIsTouch() { return M80_IsTouch(); }

        // ==================== 基础工具 ====================
        static Color WithA(Color c, float a) { c.a = a; return c; }
        static Color MulC(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }
        static float R(float a, float b) { return a + Random.value * (b - a); }
        public static Vector3 DirOf(float yawDeg) { float r = yawDeg * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(r), 0f, Mathf.Cos(r)); }

        // ==================== 对象池：特效粒子 / 炮弹 ====================
        void BuildPools()
        {
            int[] cap = { 96, 84, 40, 30 };
            Mesh[] meshes = { TankModels.SphereMesh, TankModels.SoftMesh, TankModels.Disc, TankModels.Ring };
            Material[] mats = { TankModels.MatGlow, TankModels.MatUnlit, TankModels.MatGlow, TankModels.MatGlow };
            for (int tp = 0; tp < 4; tp++)
            {
                for (int i = 0; i < cap[tp]; i++)
                {
                    var go = new GameObject("P" + tp + "_" + i);
                    go.transform.SetParent(fxRoot, false);
                    go.AddComponent<MeshFilter>().sharedMesh = meshes[tp];
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mats[tp];
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    go.SetActive(false);
                    pools[tp].Add(new Particle { go = go, r = mr, mpb = new MaterialPropertyBlock(), type = tp });
                }
            }
            for (int i = 0; i < 24; i++)
            {
                var go = new GameObject("Shell" + i);
                go.transform.SetParent(fxRoot, false);
                go.AddComponent<MeshFilter>().sharedMesh = TankModels.SphereMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = TankModels.MatGlow;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                go.SetActive(false);
                shells.Add(new Shell { go = go, r = mr, active = false });
            }
        }

        Particle Emit(int type, Vector3 pos, Vector3 vel, float g, float drag, float life, float s0, float s1, Color c0, Color c1, float alpha = 1f, float alphaPow = 1f, bool floor = false, float spin = 0f)
        {
            var pool = pools[type];
            Particle p = null;
            for (int i = 0; i < pool.Count; i++)
            {
                int idx = (poolNext[type] + i) % pool.Count;
                if (!pool[idx].active) { p = pool[idx]; poolNext[type] = (idx + 1) % pool.Count; break; }
            }
            if (p == null) { p = pool[poolNext[type]]; poolNext[type] = (poolNext[type] + 1) % pool.Count; }
            p.active = true;
            p.pos = pos; p.vel = vel; p.g = g; p.drag = drag; p.life = life; p.maxLife = life;
            p.s0 = s0; p.s1 = s1; p.c0 = c0; p.c1 = c1; p.a0 = alpha; p.alphaPow = alphaPow; p.floor = floor;
            p.spin = spin; p.spinAx = new Vector3(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f)).normalized;
            p.go.SetActive(true);
            p.go.transform.position = pos;
            p.go.transform.localScale = (type == 2 || type == 3) ? new Vector3(s0, 1f, s0) : Vector3.one * s0;
            p.go.transform.rotation = Quaternion.identity;
            return p;
        }

        void DeactivateAllParticles()
        {
            foreach (var pool in pools)
                foreach (var p in pool)
                    if (p.active) { p.active = false; p.go.SetActive(false); }
        }

        // ==================== 菜单 / 流程 ====================
        public void EnterMenu(bool first = false)
        {
            phase = TankData.Phase.Menu;
            paused = false;
            Time.timeScale = 1f;
            slowT = 0f; slowScale = 1f;
            TankAudio.SetDucked(false);
            TankAudio.PlaySong("title");
            if (first) { menuMode = 0; menuDiff = 1; menuTank = 0; menuLevel = 0; menuRow = 0; }
            else TankAudio.Sfx("ui");
            menuT = 0f;
            menuSelectT = 9f;
            fade = first ? 1f : 0.9f;
            flash = 0f;
            goFlashT = 0f;
            ClearRoundObjects();
            EnsureArena(menuLevel);
            SpawnAttract();
            camDist = -1f;
            camFocus = Vector3.zero;
            camYaw = 45f;
        }

        public void CycleMenuRow(int row, int dir)
        {
            if (phase != TankData.Phase.Menu) return;
            SelectMenuRow(row);
            if (row == 0) CycleMenuMode(dir);
            else if (row == 1) CycleMenuDiff(dir);
            else if (row == 2) CycleMenuTank(dir);
            else CycleMenuLevel(dir);
        }

        public void SelectMenuRow(int row)
        {
            if (phase != TankData.Phase.Menu) return;
            if (menuRow != row) { menuRow = row; TankAudio.Sfx("ui"); }
        }

        public void CycleMenuMode(int dir)
        {
            if (phase != TankData.Phase.Menu) return;
            int n = TankData.Modes.Length;
            int m = menuMode;
            for (int i = 0; i < n; i++)
            {
                m = (m + dir + n) % n;
                if (smallScreen && TankData.Modes[m].humans > 1) continue;
                break;
            }
            if (m != menuMode) { menuMode = m; menuSelectT = 0f; TankAudio.Sfx("ui"); }
        }
        public void CycleMenuDiff(int dir)
        {
            if (phase != TankData.Phase.Menu) return;
            menuDiff = (menuDiff + dir + 3) % 3; menuSelectT = 0f; TankAudio.Sfx("ui");
        }
        public void CycleMenuTank(int dir)
        {
            if (phase != TankData.Phase.Menu) return;
            menuTank = (menuTank + dir + 4) % 4; menuSelectT = 0f; TankAudio.Sfx("ui");
            SpawnAttract();
        }
        public void CycleMenuLevel(int dir)
        {
            if (phase != TankData.Phase.Menu) return;
            menuLevel = (menuLevel + dir + 3) % 3; menuSelectT = 0f; TankAudio.Sfx("ui");
            EnsureArena(menuLevel);
            SpawnAttract();
            fade = 0.55f;
        }

        public void StartMatch()
        {
            if (phase != TankData.Phase.Menu) return;
            TankAudio.Sfx("select");
            BeginMatch();
        }
        public void RetryMatch()
        {
            if (phase != TankData.Phase.MatchEnd) return;
            TankAudio.Sfx("select");
            BeginMatch();
        }
        public void BackToMenu() { EnterMenu(false); }
        public void PauseRestart()
        {
            if (phase == TankData.Phase.Menu) return;
            paused = false; Time.timeScale = 1f; slowT = 0f; TankAudio.SetDucked(false);
            TankAudio.Sfx("select");
            BeginMatch();
        }
        public void PauseToMenu()
        {
            paused = false; Time.timeScale = 1f; slowT = 0f; TankAudio.SetDucked(false);
            EnterMenu(false);
        }

        public void SetMusicGain(float v)
        {
            v = Mathf.Clamp01(v);
            TankAudio.SetMusicGain(v);
            PlayerPrefs.SetFloat("sv_music", v);
        }
        public void SetSfxGain(float v)
        {
            v = Mathf.Clamp01(v);
            TankAudio.SetSfxGain(v);
            PlayerPrefs.SetFloat("sv_sfx", v);
        }
        public float MusicGain => TankAudio.MusicGain;
        public float SfxGain => TankAudio.SfxGain;

        public TankUnit HumanTank(int human)
        {
            for (int i = 0; i < tanks.Count; i++)
                if (tanks[i].human == human && !tanks[i].dead) return tanks[i];
            return null;
        }
        public float HumanCharge(int human)
        {
            var t = HumanTank(human);
            return t != null && t.charging ? Mathf.Clamp01(t.charge) : 0f;
        }
        public bool HumanCharging(int human)
        {
            var t = HumanTank(human);
            return t != null && t.charging;
        }

        void BeginMatch()
        {
            curMode = Mathf.Clamp(menuMode, 0, TankData.Modes.Length - 1);
            if (smallScreen && TankData.Modes[curMode].humans > 1) curMode = 0;
            curDiff = Mathf.Clamp(menuDiff, 0, 2);
            curTank = Mathf.Clamp(menuTank, 0, 3);
            curLevel = Mathf.Clamp(menuLevel, 0, 2);
            EnsureArena(curLevel);
            roundNo = 1; roundWins[0] = roundWins[1] = 0; matchWon = false; roundWinner = 0;
            statShots = statHits = statDamage = 0;
            playTimeSec = 0;
            paused = false; slowT = 0f; Time.timeScale = 1f; TankAudio.SetDucked(false);
            fade = 0.9f; flash = 0f; goFlashT = 0f;
            roundEndT = 0f; matchEndT = 0f;
            ClearRoundObjects();
            StartRound();
        }

        void StartRound()
        {
            phase = TankData.Phase.RoundIntro;
            introT = 0f; roundEndT = 0f; goFlashT = 0f;
            ClearRoundObjects();
            SpawnRoundTanks();
            TankAudio.PlaySong(roundNo % 2 == 1 ? "battle_a" : "battle_b");
            TankAudio.Sfx("spawn");
            fade = 0.7f;
        }

        public void TogglePause()
        {
            if (phase == TankData.Phase.Menu || phase == TankData.Phase.MatchEnd) return;
            if (paused)
            {
                paused = false;
                Time.timeScale = slowT > 0f ? slowScale : 1f;
                TankAudio.SetDucked(false);
            }
            else
            {
                paused = true;
                Time.timeScale = 0f;
                TankAudio.SetDucked(true);
                TankAudio.StopLoops();
            }
            TankAudio.Sfx("ui");
        }

        void ClearRoundObjects()
        {
            for (int i = 0; i < tanks.Count; i++) if (tanks[i].root != null) Destroy(tanks[i].root.gameObject);
            tanks.Clear();
            attractRespawnT = 0f;
            for (int i = 0; i < shells.Count; i++)
            {
                var s = shells[i];
                if (s.go != null) s.go.SetActive(false);
                s.active = false; s.owner = null;
            }
            for (int i = 0; i < pickups.Count; i++) if (pickups[i].go != null) Destroy(pickups[i].go);
            pickups.Clear();
            floats.Clear();
            DeactivateAllParticles();
            if (!paused) Time.timeScale = 1f;
            slowT = 0f;
        }

        // ==================== 竞技场 / 镜头 / 灯光 ====================
        void EnsureArena(int idx)
        {
            idx = ((idx % TankData.Levels.Length) + TankData.Levels.Length) % TankData.Levels.Length;
            if (arena != null && arenaIndex == idx) return;
            if (arena != null && arena.root != null) Destroy(arena.root);
            for (int i = levelRoot.childCount - 1; i >= 0; i--) Destroy(levelRoot.GetChild(i).gameObject);
            arena = TankModels.BuildLevel(TankData.Levels[idx], levelRoot, idx);
            arenaIndex = idx;
            TankModels.ApplyLighting(TankData.Levels[idx], cam, sun);
        }

        void UpdateCamera(float dt, bool menuModeCamera)
        {
            float aspect = Screen.width / Mathf.Max(1f, Screen.height);
            float tanV = Mathf.Tan(CamFov * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * aspect;
            float fitMenu = Mathf.Max(54f, 58f / (0.6114f * Mathf.Max(0.42f, aspect)));
            float yaw = 45f, pitch = CamPitch;
            Vector3 focus = Vector3.zero;
            float distTarget = fitMenu;

            if (menuModeCamera)
            {
                yaw = 45f + Mathf.Sin(menuT * 0.22f) * 6f;
                pitch = 41f;
                distTarget = fitMenu * 1.03f;
                Vector3 mid = Vector3.zero; int n = 0;
                for (int i = 0; i < tanks.Count; i++) if (!tanks[i].dead) { mid += tanks[i].pos; n++; }
                if (n > 0)
                {
                    mid /= n;
                    focus = new Vector3(Mathf.Clamp(mid.x * 0.42f, -7f, 7f), 0f, Mathf.Clamp(mid.z * 0.42f, -5f, 5f));
                }
            }
            else
            {
                Vector3 mid = Vector3.zero; int n = 0;
                for (int i = 0; i < tanks.Count; i++) if (!tanks[i].dead) { mid += tanks[i].pos; n++; }
                if (n > 0)
                {
                    mid /= n;
                    focus = new Vector3(Mathf.Clamp(mid.x, -7.5f, 7.5f), 0f, Mathf.Clamp(mid.z, -5f, 5f));
                }
            }

            float kk = 1f - Mathf.Exp(-dt * 3.0f);
            camYaw = Mathf.LerpAngle(camYaw, yaw, 1f - Mathf.Exp(-dt * 2.2f));
            camFocus = Vector3.Lerp(camFocus, focus, 1f - Mathf.Exp(-dt * 3.6f));
            Quaternion rot = Quaternion.Euler(pitch, camYaw, 0f);
            Vector3 rAx = rot * Vector3.right, uAx = rot * Vector3.up, fAx = rot * Vector3.forward;
            Vector3 lookBase = camFocus + Vector3.up * 0.55f;

            if (!menuModeCamera)
            {
                // 逐坦克解析取景：保证所有存活坦克都在安全区内（避开顶部分数板与底部提示 / 控件）
                float mx = aspect < 1f ? 0.80f : 0.78f;
                float my = aspect < 1f ? 0.64f : 0.70f;
                float need = 34f;
                bool any = false;
                for (int i = 0; i < tanks.Count; i++)
                {
                    var t = tanks[i];
                    if (t.dead) continue;
                    any = true;
                    Vector3 p = new Vector3(t.pos.x, 1.5f, t.pos.z) + TanksExtraOffset(t) - lookBase;
                    float X = Mathf.Abs(Vector3.Dot(p, rAx)), Y = Mathf.Abs(Vector3.Dot(p, uAx)), Z = Vector3.Dot(p, fAx);
                    float dx = X / (mx * tanH) - Z;
                    float dy = Y / (my * tanV) - Z;
                    need = Mathf.Max(need, dx, dy);
                }
                if (any) distTarget = Mathf.Clamp(need + 4.2f, 34f, 170f);
                else distTarget = fitMenu * 1.03f;
            }
            camDist = camDist <= 0f ? distTarget : Mathf.Lerp(camDist, distTarget, kk);

            Vector3 lookPoint = lookBase;
            if (menuModeCamera)
            {
                float visW = 0.6114f * camDist * aspect;
                float frac = Mathf.Clamp01(menuCardRight);
                if (frac > 0.05f && frac < 0.72f)
                {
                    float shift = frac * 0.5f * visW;
                    lookPoint -= rot * Vector3.right * shift;
                }
                lookPoint += Vector3.up * 0.5f;
            }
            cam.transform.rotation = rot;
            cam.transform.position = lookPoint - rot * Vector3.forward * camDist + rot * new Vector3(shakeOff.x, shakeOff.y, 0f);
        }

        static Vector3 TanksExtraOffset(TankUnit t)
        {
            // 让弹道弧线也有余量：蓄力时视野略微上抬
            return t.charging ? new Vector3(0f, 0.4f, 0f) : Vector3.zero;
        }

        // ==================== 坦克创建 ====================
        TankUnit CreateTank(int cls, bool p2, int team, int human, float hpMul, float dmgMul)
        {
            var def = TankData.Tanks[cls];
            int livery = p2 ? 1 : (team == 1 ? 2 : 0);
            var pair = TankModels.GetTank(cls, livery);
            var rootGo = new GameObject("Tank_" + team + "_" + human + "_" + cls);
            rootGo.transform.SetParent(tankRoot, false);

            var hullGo = new GameObject("Hull");
            hullGo.transform.SetParent(rootGo.transform, false);
            hullGo.AddComponent<MeshFilter>().sharedMesh = pair.hull;
            var hr = hullGo.AddComponent<MeshRenderer>();
            hr.sharedMaterial = TankModels.MatToon;
            hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            hr.receiveShadows = false;

            var turGo = new GameObject("Turret");
            turGo.transform.SetParent(rootGo.transform, false);
            turGo.transform.localPosition = new Vector3(0f, 1.05f, 0.12f);
            turGo.AddComponent<MeshFilter>().sharedMesh = pair.turret;
            var tr = turGo.AddComponent<MeshRenderer>();
            tr.sharedMaterial = TankModels.MatToon;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;

            // 接触阴影
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(rootGo.transform, false);
            shadowGo.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            shadowGo.transform.localScale = new Vector3(3.0f, 1f, 3.5f);
            shadowGo.AddComponent<MeshFilter>().sharedMesh = TankModels.Disc;
            var sr = shadowGo.AddComponent<MeshRenderer>();
            sr.sharedMaterial = TankModels.MatGlow;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.receiveShadows = false;
            TankModels.SetGlowColor(sr, new Color(0f, 0f, 0f, 0.26f));

            // 阵营光环
            var ringGo = new GameObject("Ring");
            ringGo.transform.SetParent(rootGo.transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.075f, 0f);
            ringGo.transform.localScale = new Vector3(2.35f, 1f, 2.35f);
            ringGo.AddComponent<MeshFilter>().sharedMesh = TankModels.Ring;
            var rr = ringGo.AddComponent<MeshRenderer>();
            rr.sharedMaterial = TankModels.MatGlow;
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rr.receiveShadows = false;
            TankModels.SetGlowColor(rr, WithA(team == 0 ? TankData.TeamPlayerRing : TankData.TeamEnemyRing, 0.9f));

            // 护盾罩
            var shieldGo = new GameObject("Shield");
            shieldGo.transform.SetParent(rootGo.transform, false);
            shieldGo.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            shieldGo.transform.localScale = new Vector3(2.95f, 2.45f, 2.95f);
            shieldGo.AddComponent<MeshFilter>().sharedMesh = TankModels.SphereMesh;
            var shr = shieldGo.AddComponent<MeshRenderer>();
            shr.sharedMaterial = TankModels.MatGlow;
            shr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shr.receiveShadows = false;
            TankModels.SetGlowColor(shr, new Color(0.46f, 0.9f, 1f, 0.2f));
            shieldGo.SetActive(false);

            var t = new TankUnit
            {
                human = human, team = team, cls = cls, p2 = p2, livery = livery, def = def,
                hpMul = hpMul, dmgMul = dmgMul,
                maxHp = def.health * hpMul, hp = def.health * hpMul,
                root = rootGo.transform, hull = hullGo.transform, turret = turGo.transform,
                shadowGo = shadowGo, ringGo = ringGo, shieldGo = shieldGo, shieldR = shr, ringR = rr,
                spawnT = 0f, spawnDur = 0.6f,
                aiThinkT = 0f, aiFireT = 0.6f + Random.value * 0.8f,
            };
            return t;
        }

        void PlaceTank(TankUnit t, int slot)
        {
            Vector2 sp = TankData.SpawnPoints[slot];
            t.pos = new Vector3(sp.x, 0f, sp.y);
            t.yaw = Mathf.Atan2(-t.pos.x, -t.pos.z) * Mathf.Rad2Deg;
            t.spawnT = 0.5f + Random.value * 0.22f;
            t.spawnDur = t.spawnT;
            t.fireCd = 0.35f;
            t.speed = 0f; t.vel = Vector3.zero;
            ApplyTankTransform(t, 0f);
        }

        void SpawnRoundTanks()
        {
            var mode = TankData.Modes[Mathf.Clamp(curMode, 0, TankData.Modes.Length - 1)];
            var p1 = CreateTank(curTank, false, 0, 0, 1f, 1f);
            PlaceTank(p1, 0); tanks.Add(p1);

            var slots = new List<int> { 1, 2, 3 };
            if (mode.humans >= 2)
            {
                slots.Remove(3);
                var p2 = CreateTank(curTank, true, 0, 1, 1f, 1f);
                PlaceTank(p2, 3); tanks.Add(p2);
            }
            int[] classes = AiClasses[Mathf.Clamp(curMode, 0, AiClasses.Length - 1)];
            for (int i = 0; i < mode.ais && i < slots.Count; i++)
            {
                int cls = classes[Mathf.Min(i, classes.Length - 1)];
                if (curMode == 0) cls = curTank;
                else if (roundNo > 1) cls = classes[(i + roundNo - 1) % classes.Length];
                var ai = CreateTank(cls, false, 1, -1, mode.aiHealthMul, mode.aiDamageMul);
                PlaceTank(ai, slots[i]);
                tanks.Add(ai);
            }
        }

        void SpawnAttract()
        {
            if (phase != TankData.Phase.Menu) return;
            for (int i = 0; i < tanks.Count; i++) if (tanks[i].root != null) Destroy(tanks[i].root.gameObject);
            tanks.Clear();
            for (int i = 0; i < shells.Count; i++) { shells[i].active = false; if (shells[i].go != null) shells[i].go.SetActive(false); }
            floats.Clear();
            attractRespawnT = 0f;
            int a = Mathf.Clamp(menuTank, 0, 3);
            int b = (a + 1 + (menuTank % 2)) % 4;
            if (b == a) b = (a + 1) % 4;
            var ta = CreateTank(a, false, 0, -1, 1f, 1f);
            PlaceTank(ta, 0); ta.spawnT = 0.35f; ta.spawnDur = 0.35f; tanks.Add(ta);
            var tb = CreateTank(b, false, 1, -1, 1f, 1f);
            PlaceTank(tb, 1); tb.spawnT = 0.5f; tb.spawnDur = 0.5f; tanks.Add(tb);
        }

        // ==================== 主循环 ====================
        void Update()
        {
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            hudU = Mathf.Max(0.45f, Screen.height / 720f);
            vw = Screen.width / hudU;
            TankAudio.UpdateDuck(udt);
            menuT += udt;
            menuSelectT += udt;
            fade = Mathf.MoveTowards(fade, 0f, udt / 0.3f);
            flash = Mathf.MoveTowards(flash, 0f, udt / 0.42f);
            if (goFlashT > 0f) goFlashT = Mathf.Max(0f, goFlashT - udt);
            UpdateShake(udt);
            UpdateSlowmo(udt);
            if (Input.anyKeyDown || Input.GetMouseButtonDown(0) || Input.touchCount > 0) TankAudio.Nudge();
            PollTouch();

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                if (phase == TankData.Phase.MatchEnd)
                {
                    if (matchEndT > 0.45f) { BackToMenu(); return; }
                }
                else if (phase != TankData.Phase.Menu) TogglePause();
            }

            if (phase == TankData.Phase.Menu)
            {
                UpdateMenu(udt);
                return;
            }
            if (paused)
            {
                TankAudio.TickLoops(udt, 0f, false, 0f, false);
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            switch (phase)
            {
                case TankData.Phase.RoundIntro: UpdateRoundIntro(dt, udt); break;
                case TankData.Phase.Playing: UpdatePlaying(dt, udt); break;
                case TankData.Phase.RoundEnd: UpdateRoundEnd(udt); break;
                case TankData.Phase.MatchEnd: UpdateMatchEnd(dt, udt); break;
            }
            UpdateParticles(dt);
            UpdateFloats(dt);
            UpdateTankVisuals(dt);
            UpdatePickups(dt);
            UpdateCamera(dt, false);
            UpdateLoops(dt);
        }

        void UpdateShake(float udt)
        {
            if (shakeT > 0f)
            {
                shakeT = Mathf.Max(0f, shakeT - udt);
                float k = shakeT / Mathf.Max(0.01f, shakeDur);
                float a = shakeAmp * k * k * 1.55f;
                float tt = Time.unscaledTime * 33f;
                shakeOff = new Vector3((Mathf.PerlinNoise(tt, 0.31f) - 0.5f) * 2f * a, (Mathf.PerlinNoise(4.7f, tt) - 0.5f) * 2f * a, 0f);
            }
            else { shakeOff = Vector3.zero; shakeAmp = 0f; }
        }

        void UpdateSlowmo(float udt)
        {
            if (slowT > 0f)
            {
                slowT -= udt;
                if (slowT <= 0f)
                {
                    slowT = 0f;
                    if (!paused && phase != TankData.Phase.RoundIntro) Time.timeScale = 1f;
                }
            }
        }

        public void Shake(float amp, float dur)
        {
            if (amp >= shakeAmp * Mathf.Clamp01(shakeT / Mathf.Max(0.01f, shakeDur)))
            {
                shakeAmp = amp; shakeDur = dur; shakeT = dur;
            }
        }

        void SloMo(float scale, float dur)
        {
            if (paused) return;
            slowT = Mathf.Max(slowT, dur);
            slowScale = scale;
            Time.timeScale = Mathf.Min(Time.timeScale, scale);
        }

        // ---------- 菜单帧 ----------
        void UpdateMenu(float udt)
        {
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) { menuRow = (menuRow + 3) % 4; TankAudio.Sfx("ui"); }
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) { menuRow = (menuRow + 1) % 4; TankAudio.Sfx("ui"); }
            if (Input.GetKeyDown(KeyCode.Tab)) { menuRow = (menuRow + 1) % 4; TankAudio.Sfx("ui"); }
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) CycleMenuRow(menuRow, -1);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) CycleMenuRow(menuRow, 1);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            {
                StartMatch();
                if (phase != TankData.Phase.Menu) return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (attractRespawnT > 0f)
            {
                attractRespawnT -= udt;
                if (attractRespawnT <= 0f) SpawnAttract();
            }
            for (int i = 0; i < tanks.Count; i++)
            {
                var t = tanks[i];
                if (t.dead) continue;
                AiControl(t, dt, true);
            }
            UpdateShells(dt);
            UpdateParticles(dt);
            UpdateFloats(dt);
            UpdateTankVisuals(dt);
            UpdateCamera(udt, true);
            TankAudio.TickLoops(udt, 0f, false, 0f, false);

            if (phase == TankData.Phase.Menu && attractRespawnT <= 0f && tanks.Count >= 2)
            {
                if (CountAlive(0) == 0 || CountAlive(1) == 0) attractRespawnT = 1.5f;
            }
        }

        // ---------- 回合开场 ----------
        void UpdateRoundIntro(float dt, float udt)
        {
            introT += udt;
            for (int i = 0; i < tanks.Count; i++)
            {
                var t = tanks[i];
                if (!t.dead) ControlTank(t, 0f, 0f, false, dt, false, true);
            }
            if (introT >= 1.55f)
            {
                phase = TankData.Phase.Playing;
                goFlashT = 0.55f;
                flash = 0.22f;
                TankAudio.Sfx("go");
                for (int i = 0; i < tanks.Count; i++)
                {
                    if (tanks[i].human < 0) tanks[i].aiFireT = 0.95f + Random.value * 0.7f;
                    tanks[i].aiThinkT = 0f;
                }
            }
        }

        // ---------- 对战中 ----------
        void UpdatePlaying(float dt, float udt)
        {
            playTimeSec += Mathf.Max(0, Mathf.RoundToInt(dt));
            for (int i = 0; i < tanks.Count; i++)
            {
                var t = tanks[i];
                if (t.dead) continue;
                if (t.human >= 0) HumanControl(t, dt);
                else AiControl(t, dt, false);
            }
            UpdateShells(dt);
            CheckRoundState();
        }

        int CountAlive(int team)
        {
            int n = 0;
            for (int i = 0; i < tanks.Count; i++)
            {
                var t = tanks[i];
                if (!t.dead && t.team == team) n++;
            }
            return n;
        }

        void CheckRoundState()
        {
            if (phase != TankData.Phase.Playing) return;
            int a0 = CountAlive(0), a1 = CountAlive(1);
            if (a0 == 0 && a1 == 0) EndRound(1);
            else if (a1 == 0) EndRound(0);
            else if (a0 == 0) EndRound(1);
        }

        void EndRound(int winner)
        {
            if (phase != TankData.Phase.Playing) return;
            roundWinner = winner;
            roundWins[winner]++;
            phase = TankData.Phase.RoundEnd;
            roundEndT = 0f;
            for (int i = 0; i < shells.Count; i++) { if (shells[i].active) { shells[i].active = false; shells[i].go.SetActive(false); } }
            for (int i = 0; i < tanks.Count; i++) { tanks[i].charging = false; tanks[i].charge = 0f; }
            TankAudio.Sfx(winner == 0 ? "round_win" : "round_lose");
            SloMo(0.42f, 0.6f);
            if (winner == 0) flash = Mathf.Max(flash, 0.14f);
        }

        void UpdateRoundEnd(float udt)
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            for (int i = 0; i < tanks.Count; i++)
            {
                var t = tanks[i];
                if (!t.dead) ControlTank(t, 0f, 0f, false, dt, false, true);
            }
            roundEndT += udt;
            if (roundEndT >= 2.4f)
            {
                if (roundWins[roundWinner] >= TankData.RoundsToWin) EnterMatchEnd(roundWinner);
                else
                {
                    roundNo++;
                    StartRound();
                }
            }
        }

        void EnterMatchEnd(int winner)
        {
            phase = TankData.Phase.MatchEnd;
            matchEndT = 0f;
            matchWon = winner == 0;
            confettiT = 0f;
            Time.timeScale = 1f;
            slowT = 0f;
            TankAudio.StopMusic();
            TankAudio.Sfx(matchWon ? "match_win" : "match_lose");
            if (matchWon)
            {
                PlayerPrefs.SetInt("sv_wins", PlayerPrefs.GetInt("sv_wins", 0) + 1);
                PlayerPrefs.SetInt("sv_best_rounds", Mathf.Max(PlayerPrefs.GetInt("sv_best_rounds", 0), roundWins[0]));
                PlayerPrefs.Save();
            }
            for (int i = 0; i < tanks.Count; i++) { tanks[i].charging = false; tanks[i].charge = 0f; }
        }

        void UpdateMatchEnd(float dt, float udt)
        {
            matchEndT += udt;
            for (int i = 0; i < tanks.Count; i++)
            {
                var t = tanks[i];
                if (!t.dead) ControlTank(t, 0f, 0f, false, dt, false, true);
            }
            if (matchWon && matchEndT < 2.8f)
            {
                confettiT -= dt;
                int guard = 0;
                while (confettiT <= 0f && guard++ < 4)
                {
                    confettiT += 0.05f;
                    SpawnConfetti();
                }
            }
            if (matchEndT > 0.55f && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)))
            {
                RetryMatch();
            }
        }

        void SpawnConfetti()
        {
            Color[] cols =
            {
                new Color(1f, 0.82f, 0.3f), new Color(0.42f, 0.9f, 1f), new Color(1f, 0.5f, 0.58f),
                new Color(0.62f, 1f, 0.58f), new Color(0.78f, 0.62f, 1f), new Color(1f, 0.96f, 0.86f)
            };
            Color c = cols[Random.Range(0, cols.Length)];
            Vector3 p = new Vector3(R(-11f, 11f), R(7.5f, 10.5f), R(-7f, 7f));
            Vector3 v = new Vector3(R(-2.2f, 2.2f), R(-1.8f, -0.6f), R(-2.2f, 2.2f));
            Emit(1, p, v, 5.5f, 0.9f, R(1.6f, 2.4f), R(0.16f, 0.3f), 0.04f, c, MulC(c, 0.8f), 1f, 1f, true, R(220f, 520f));
        }

        // ==================== 坦克控制 ====================
        void ControlTank(TankUnit t, float fwd, float turn, bool fireHeld, float dt, bool attract, bool frozen = false)
        {
            if (t.dead) return;
            if (t.fireCd > 0f) t.fireCd = Mathf.Max(0f, t.fireCd - dt);
            if (t.shieldT > 0f) t.shieldT = Mathf.Max(0f, t.shieldT - dt);
            if (t.rapidT > 0f) t.rapidT = Mathf.Max(0f, t.rapidT - dt);
            if (t.speedT > 0f) t.speedT = Mathf.Max(0f, t.speedT - dt);
            if (t.hitT > 0f) t.hitT = Mathf.Max(0f, t.hitT - dt);
            if (t.recoil > 0f) t.recoil = Mathf.Max(0f, t.recoil - dt * 4.6f);

            bool locked = frozen || t.spawnT > 0f;
            if (t.spawnT > 0f) t.spawnT = Mathf.Max(0f, t.spawnT - dt);
            if (!attract && phase != TankData.Phase.Playing) locked = true;
            if (locked) { fwd = 0f; turn = 0f; fireHeld = false; }

            bool canFire = !locked;
            fwd = Mathf.Clamp(fwd, -1f, 1f);
            turn = Mathf.Clamp(turn, -1f, 1f);

            float maxSpd = t.def.speed * (t.speedT > 0f ? 1.38f : 1f);
            float turnRate = t.def.turn;
            if (t.charging) { maxSpd *= 0.64f; turnRate *= 0.84f; }

            t.yaw += turn * turnRate * dt;
            float targetSpeed = fwd * maxSpd * (fwd < 0f ? 0.62f : 1f);
            float accel = (fwd != 0f ? 16f : 12f) * (t.speedT > 0f ? 1.25f : 1f);
            t.speed = Mathf.MoveTowards(t.speed, targetSpeed, accel * dt);

            Vector3 dir = DirOf(t.yaw);
            Vector3 prevPos = t.pos;
            Vector3 np = t.pos + dir * (t.speed * dt);
            float r = TankData.TankRadius * 0.95f;
            np.x = Mathf.Clamp(np.x, -TankData.HalfX + r, TankData.HalfX - r);
            np.z = Mathf.Clamp(np.z, -TankData.HalfZ + r, TankData.HalfZ - r);
            if (arena != null)
            {
                for (int i = 0; i < arena.obstacles.Length; i++)
                    ResolveObstacle(ref np, r, arena.obstacles[i]);
            }
            for (int i = 0; i < tanks.Count; i++)
            {
                var o = tanks[i];
                if (o == t || o.dead) continue;
                float dx = np.x - o.pos.x, dz = np.z - o.pos.z;
                float min = r * 2.02f;
                float d2 = dx * dx + dz * dz;
                if (d2 < min * min)
                {
                    float d = Mathf.Sqrt(Mathf.Max(d2, 1e-4f));
                    float push = (min - d) * 0.5f;
                    np.x += dx / d * push; np.z += dz / d * push;
                    o.pos.x -= dx / d * push; o.pos.z -= dz / d * push;
                }
            }
            np.x = Mathf.Clamp(np.x, -TankData.HalfX + r, TankData.HalfX - r);
            np.z = Mathf.Clamp(np.z, -TankData.HalfZ + r, TankData.HalfZ - r);
            t.pos = np;
            if (dt > 1e-5f)
            {
                Vector3 vNow = (t.pos - prevPos) / dt;
                t.vel = Vector3.Lerp(t.vel, vNow, 0.35f);
            }

            // 蓄力与炮击
            if (fireHeld && canFire && t.fireCd <= 0f && !t.charging && t.spawnT <= 0f)
            {
                t.charging = true;
                t.charge = 0f;
            }
            if (t.charging)
            {
                if (fireHeld && canFire)
                {
                    t.charge = Mathf.Min(1f, t.charge + dt / Mathf.Max(0.05f, t.def.chargeTime));
                }
                else
                {
                    if (canFire && t.spawnT <= 0f) FireShell(t);
                    else { t.charging = false; t.charge = 0f; }
                }
            }

            // 履带尘烟
            float spdK = Mathf.Abs(t.speed) / Mathf.Max(1f, t.def.speed);
            if (spdK > 0.45f && t.spawnT <= 0f)
            {
                t.smokeT -= dt;
                if (t.smokeT <= 0f)
                {
                    t.smokeT = 0.09f;
                    Vector3 rear = t.pos - DirOf(t.yaw) * 1.55f + new Vector3(R(-0.4f, 0.4f), 0.3f, R(-0.4f, 0.4f));
                    Emit(0, rear, new Vector3(R(-0.3f, 0.3f), R(0.4f, 0.9f), R(-0.3f, 0.3f)), -0.25f, 1.6f, R(0.35f, 0.55f), 0.34f, 0.95f, new Color(0.82f, 0.8f, 0.72f, 0.32f), new Color(0.72f, 0.7f, 0.66f, 0f), 0.32f, 1.1f);
                }
            }
        }

        void ResolveObstacle(ref Vector3 p, float r, TankData.Obstacle o)
        {
            if (o.circle)
            {
                float dx = p.x - o.x, dz = p.z - o.z;
                float min = r + o.r;
                float d2 = dx * dx + dz * dz;
                if (d2 < min * min)
                {
                    float d = Mathf.Sqrt(Mathf.Max(d2, 1e-4f));
                    float push = min - d;
                    p.x += dx / d * push; p.z += dz / d * push;
                }
            }
            else
            {
                float ex = o.hx + r, ez = o.hz + r;
                float dx = p.x - o.x, dz = p.z - o.z;
                if (Mathf.Abs(dx) < ex && Mathf.Abs(dz) < ez)
                {
                    float px = ex - Mathf.Abs(dx), pz = ez - Mathf.Abs(dz);
                    if (px < pz) p.x += dx >= 0f ? px : -px;
                    else p.z += dz >= 0f ? pz : -pz;
                }
            }
        }

        bool BlockedPoint(Vector3 p, float pad = 0.9f)
        {
            if (arena == null) return false;
            if (Mathf.Abs(p.x) > TankData.HalfX - 0.4f || Mathf.Abs(p.z) > TankData.HalfZ - 0.4f) return true;
            for (int i = 0; i < arena.obstacles.Length; i++)
            {
                var o = arena.obstacles[i];
                if (o.circle)
                {
                    float dx = p.x - o.x, dz = p.z - o.z;
                    float min = o.r + pad;
                    if (dx * dx + dz * dz < min * min) return true;
                }
                else if (Mathf.Abs(p.x - o.x) < o.hx + pad && Mathf.Abs(p.z - o.z) < o.hz + pad) return true;
            }
            return false;
        }

        float ClearanceScore(TankUnit t, float side)
        {
            Vector3 d = DirOf(t.yaw + side * 42f);
            return BlockedPoint(t.pos + d * 4.4f, 0.7f) ? 0f : 1f;
        }

        // ---------- 人类玩家 ----------
        void HumanControl(TankUnit t, float dt)
        {
            float fwd = 0f, turn = 0f;
            bool fire = false;
            bool single = TankData.Modes[Mathf.Clamp(curMode, 0, TankData.Modes.Length - 1)].humans < 2;
            if (t.human == 0)
            {
                if (Input.GetKey(KeyCode.W)) fwd += 1f;
                if (Input.GetKey(KeyCode.S)) fwd -= 1f;
                if (Input.GetKey(KeyCode.A)) turn -= 1f;
                if (Input.GetKey(KeyCode.D)) turn += 1f;
                if (single)
                {
                    if (Input.GetKey(KeyCode.UpArrow)) fwd += 1f;
                    if (Input.GetKey(KeyCode.DownArrow)) fwd -= 1f;
                    if (Input.GetKey(KeyCode.LeftArrow)) turn -= 1f;
                    if (Input.GetKey(KeyCode.RightArrow)) turn += 1f;
                }
                fire = Input.GetKey(KeyCode.Space) || (single && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.RightControl)));
                if (smallScreen || touchDevice)
                {
                    fwd += touchFwd; turn += touchTurn;
                    if (touchFireHeld) fire = true;
                }
                fwd = Mathf.Clamp(fwd, -1f, 1f);
                turn = Mathf.Clamp(turn, -1f, 1f);
            }
            else
            {
                if (Input.GetKey(KeyCode.UpArrow)) fwd += 1f;
                if (Input.GetKey(KeyCode.DownArrow)) fwd -= 1f;
                if (Input.GetKey(KeyCode.LeftArrow)) turn -= 1f;
                if (Input.GetKey(KeyCode.RightArrow)) turn += 1f;
                fire = Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter) || Input.GetKey(KeyCode.RightControl);
            }
            ControlTank(t, fwd, turn, fire, dt, false);
        }

        // ---------- AI ----------
        TankUnit NearestEnemy(TankUnit t)
        {
            TankUnit best = null; float bd = 1e9f;
            for (int i = 0; i < tanks.Count; i++)
            {
                var o = tanks[i];
                if (o == t || o.dead || o.team == t.team || o.spawnT > 0f) continue;
                float dx = o.pos.x - t.pos.x, dz = o.pos.z - t.pos.z;
                float d = dx * dx + dz * dz;
                if (d < bd) { bd = d; best = o; }
            }
            return best;
        }

        Pickup BestPickup(TankUnit t)
        {
            Pickup best = null; float bd = 13f * 13f;
            for (int i = 0; i < pickups.Count; i++)
            {
                var p = pickups[i];
                if (!p.active) continue;
                if (p.type == TankData.PowerType.Heal && t.hp > t.maxHp * 0.8f) continue;
                if (p.type == TankData.PowerType.Shield && t.shieldT > 2.5f) continue;
                float dx = p.pos.x - t.pos.x, dz = p.pos.z - t.pos.z;
                float d = dx * dx + dz * dz;
                if (d < bd) { bd = d; best = p; }
            }
            return best;
        }

        void AiControl(TankUnit t, float dt, bool attract)
        {
            var df = TankData.Difficulties[Mathf.Clamp(curDiff, 0, 2)];
            if (attract)
                df = AttractDiff;
            if (t.aiWasCharging && !t.charging)
                t.aiFireT = df.fireDelayMul * (0.8f + Random.value * 0.85f);
            t.aiThinkT -= dt;
            t.aiFireT -= dt;
            var tgt = NearestEnemy(t);
            Pickup pk = attract ? null : BestPickup(t);
            float fwd = 0f, turn = 0f;
            bool fire = false;

            if (tgt != null)
            {
                Vector3 aim = tgt.pos + new Vector3(tgt.vel.x, 0f, tgt.vel.z) * (0.8f * df.lead);
                float dx = aim.x - t.pos.x, dz = aim.z - t.pos.z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                if (t.aiThinkT <= 0f)
                {
                    t.aiThinkT = 0.7f + Random.value * 0.9f;
                    t.aiAimErr = (Random.value * 2f - 1f) * df.aimErrorDeg;
                    t.aiStrafe = Random.value < 0.5f ? -1f : 1f;
                }
                float wantYaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg + t.aiAimErr;
                float dyaw = Mathf.DeltaAngle(t.yaw, wantYaw);
                turn = Mathf.Clamp(dyaw / 16f, -1f, 1f);
                t.aiYawErr = 0f;

                if (pk != null)
                {
                    float pdx = pk.pos.x - t.pos.x, pdz = pk.pos.z - t.pos.z;
                    float pdist = Mathf.Sqrt(pdx * pdx + pdz * pdz);
                    float pYaw = Mathf.Atan2(pdx, pdz) * Mathf.Rad2Deg;
                    float pDy = Mathf.DeltaAngle(t.yaw, pYaw);
                    if (pdist > 1.7f)
                    {
                        turn = Mathf.Clamp(pDy / 18f, -1f, 1f);
                        fwd = Mathf.Abs(pDy) < 42f ? 1f : 0.35f;
                    }
                    t.aiYawErr = pDy;
                }
                else
                {
                    float ideal = 10.5f;
                    if (dist > ideal + 2.5f) fwd = 1f;
                    else if (dist < 5.5f) fwd = -0.85f;
                    else fwd = 0.2f * t.aiStrafe;
                    if (Mathf.Abs(dyaw) > 62f) fwd *= 0.3f;
                }

                bool nearX = Mathf.Abs(t.pos.x) > TankData.HalfX - 2.4f;
                bool nearZ = Mathf.Abs(t.pos.z) > TankData.HalfZ - 2.4f;
                if (nearX || nearZ)
                {
                    float cYaw = Mathf.Atan2(-t.pos.x, -t.pos.z) * Mathf.Rad2Deg;
                    float cDy = Mathf.DeltaAngle(t.yaw, cYaw);
                    if (Mathf.Abs(cDy) > 50f)
                    {
                        turn = Mathf.Clamp(cDy / 18f, -1f, 1f);
                        fwd = Mathf.Abs(cDy) < 115f ? 0.7f : -0.55f;
                    }
                }
                if (fwd > 0.1f && BlockedPoint(t.pos + DirOf(t.yaw) * 2.6f, 0.85f))
                {
                    float l = ClearanceScore(t, 1f), r = ClearanceScore(t, -1f);
                    turn = l >= r ? 1f : -1f;
                    fwd = -0.55f;
                }

                float maxRange = t.def.maxForce * 0.8f;
                if (t.charging)
                {
                    t.aiHoldT += dt;
                    float holdNeeded = t.aiChargeTarget * t.def.chargeTime;
                    bool aligned = Mathf.Abs(Mathf.DeltaAngle(t.yaw, wantYaw)) < 20f && Mathf.Abs(t.aiYawErr) < 20f;
                    if (pk != null) fire = false;
                    else if (t.aiHoldT >= holdNeeded + 0.08f && aligned) fire = false;
                    else if (t.aiHoldT >= holdNeeded + 1.15f) fire = false;
                    else fire = true;
                }
                else if (pk == null && t.aiFireT <= 0f && t.fireCd <= 0f)
                {
                    float dy = Mathf.Abs(Mathf.DeltaAngle(t.yaw, wantYaw));
                    if (dy < 14f && dist > 2.8f && dist < maxRange * 0.96f)
                    {
                        float need = Mathf.InverseLerp(t.def.minForce, t.def.maxForce, dist / 0.8f) * df.chargeQuality;
                        need = Mathf.Clamp(need + Random.Range(-0.045f, 0.045f), 0.07f, 0.95f);
                        t.aiChargeTarget = need;
                        t.aiHoldT = 0f;
                        fire = true;
                    }
                }
            }
            else
            {
                t.aiYawErr = 0f;
            }

            turn *= df.turnMul;
            ControlTank(t, fwd, turn, fire, dt, attract);
            t.aiWasCharging = t.charging;
        }

        static readonly TankData.DifficultyDef AttractDiff = new TankData.DifficultyDef { aimErrorDeg = 4.2f, turnMul = 1f, chargeQuality = 0.9f, fireDelayMul = 0.8f, lead = 0.55f };

        // ==================== 炮击与爆炸 ====================
        void FireShell(TankUnit t)
        {
            float charge = Mathf.Clamp01(t.charge);
            float force = Mathf.Lerp(t.def.minForce, t.def.maxForce, charge);
            Vector3 dir = DirOf(t.yaw);
            var pair = TankModels.GetTank(t.cls, t.livery);
            Vector3 muzzle = t.pos + dir * (pair.muzzleLocal.z * 0.62f) + Vector3.up * pair.muzzleLocal.y;

            Shell sh = null;
            for (int i = 0; i < shells.Count; i++) if (!shells[i].active) { sh = shells[i]; break; }
            if (sh != null)
            {
                sh.active = true; sh.owner = t; sh.team = t.team;
                sh.pos = muzzle;
                sh.vel = dir * force + Vector3.up * TankData.ShellVy;
                sh.baseDmg = t.def.damage * t.dmgMul;
                sh.blast = t.def.blast;
                sh.charge = charge;
                sh.age = 0f; sh.life = 6f; sh.trailT = 0f; sh.radius = 0.5f + charge * 0.26f;
                sh.go.SetActive(true);
                sh.go.transform.position = sh.pos;
                sh.go.transform.localScale = Vector3.one * 0.62f;
                TankModels.SetGlowColor(sh.r, new Color(1f, 0.86f, 0.45f, 1f));
            }

            t.recoil = 0.7f + 0.5f * charge;
            t.fireCd = t.def.cooldown * (t.rapidT > 0f ? 0.42f : 1f);
            t.charging = false;
            t.charge = 0f;
            if (t.human == 0 && phase == TankData.Phase.Playing) statShots++;

            TankAudio.SfxPitched("cannon", 0.86f + charge * 0.42f, 0.55f + charge * 0.45f);
            Shake(0.22f + charge * 0.34f, 0.2f);
            Vector3 mpos = muzzle + dir * 0.35f;
            Emit(0, mpos, dir * (2f + charge * 5f), 0f, 2f, 0.11f, 0.55f + charge * 0.5f, 0.12f, new Color(1f, 0.95f, 0.72f, 1f), new Color(1f, 0.55f, 0.2f, 0f), 1f, 1.2f);
            Emit(0, mpos, dir * 1.2f, -0.4f, 2f, 0.3f, 0.5f, 0.95f, new Color(0.9f, 0.86f, 0.78f, 0.35f), new Color(0.7f, 0.68f, 0.64f, 0f), 0.35f, 1.2f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 d = (dir + new Vector3(R(-0.5f, 0.5f), R(-0.2f, 0.6f), R(-0.5f, 0.5f))).normalized;
                Emit(0, mpos, d * R(4f, 9f), 6f, 1.2f, R(0.16f, 0.3f), R(0.14f, 0.24f), 0.03f, new Color(1f, 0.86f, 0.5f, 1f), new Color(1f, 0.42f, 0.16f, 0f), 1f, 1.1f);
            }
        }

        void UpdateShells(float dt)
        {
            Color trailA = new Color(1f, 0.8f, 0.4f, 0.85f), trailB = new Color(1f, 0.45f, 0.18f, 0f);
            for (int i = 0; i < shells.Count; i++)
            {
                var sh = shells[i];
                if (!sh.active) continue;
                Vector3 prev = sh.pos;
                sh.age += dt;
                sh.vel.y -= TankData.ShellGravity * dt;
                sh.pos += sh.vel * dt;
                sh.trailT -= dt;
                if (sh.trailT <= 0f)
                {
                    sh.trailT = 0.024f;
                    Emit(0, prev, new Vector3(R(-0.3f, 0.3f), R(-0.1f, 0.4f), R(-0.3f, 0.3f)), -0.3f, 1f, 0.26f, 0.42f * (0.7f + sh.charge * 0.5f), 0.05f, trailA, trailB, 0.8f, 1.15f);
                }
                bool boom = false;
                Vector3 hitP = sh.pos;
                TankUnit direct = null;

                if (arena != null)
                {
                    for (int k = 0; k < arena.obstacles.Length; k++)
                    {
                        var o = arena.obstacles[k];
                        bool inside;
                        if (o.circle) { float ddx = sh.pos.x - o.x, ddz = sh.pos.z - o.z; float rr = o.r + 0.16f; inside = ddx * ddx + ddz * ddz < rr * rr; }
                        else inside = Mathf.Abs(sh.pos.x - o.x) < o.hx + 0.16f && Mathf.Abs(sh.pos.z - o.z) < o.hz + 0.16f;
                        if (inside && sh.pos.y < arena.heights[k] + 0.15f) { boom = true; break; }
                    }
                }
                if (!boom)
                {
                    for (int k = 0; k < tanks.Count; k++)
                    {
                        var t = tanks[k];
                        if (t.dead || t.spawnT > 0f) continue;
                        float ddx = t.pos.x - sh.pos.x, ddz = t.pos.z - sh.pos.z;
                        if (ddx * ddx + ddz * ddz < 1.25f * 1.25f && sh.pos.y > 0.05f && sh.pos.y < 2.15f)
                        {
                            boom = true; direct = t;
                            hitP = new Vector3(t.pos.x - ddx * 0.4f, Mathf.Max(0.2f, sh.pos.y), t.pos.z - ddz * 0.4f);
                            break;
                        }
                    }
                }
                if (!boom)
                {
                    if (sh.pos.y <= 0.12f) { boom = true; hitP = new Vector3(sh.pos.x, 0.1f, sh.pos.z); }
                    else if (sh.age > sh.life || Mathf.Abs(sh.pos.x) > TankData.HalfX + 2.4f || Mathf.Abs(sh.pos.z) > TankData.HalfZ + 2.4f) { boom = true; }
                }

                if (boom)
                {
                    sh.active = false;
                    if (sh.go != null) sh.go.SetActive(false);
                    if (direct == null) TankAudio.SfxPitched("explode_small", R(0.9f, 1.1f), 0.55f + 0.35f * sh.charge);
                    Explode(hitP, sh.blast, sh.baseDmg, sh.owner, direct);
                }
                else
                {
                    sh.go.transform.position = sh.pos;
                }
            }
        }

        void Explode(Vector3 p, float radius, float baseDmg, TankUnit owner, TankUnit directT)
        {
            p.y = Mathf.Max(0.08f, p.y);
            SpawnExplosionFx(p, radius);
            bool hitEnemy = false;
            bool fromHuman0 = owner != null && owner.human == 0 && phase == TankData.Phase.Playing;
            for (int i = tanks.Count - 1; i >= 0; i--)
            {
                var t = tanks[i];
                if (t.dead || t.spawnT > 0f) continue;
                float dx = t.pos.x - p.x, dz = t.pos.z - p.z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                float eff = Mathf.Max(0f, dist - 1.05f);
                if (eff > radius) continue;
                float k = 1f - 0.62f * (eff / radius);
                float dmg = baseDmg * k;
                if (t == directT) dmg *= 1.12f;
                if (owner != null && (t == owner || t.team == owner.team)) dmg *= 0.5f;
                dmg = Mathf.Max(5f, dmg);
                if (t.shieldT > 0f)
                {
                    SpawnShieldBlockFx(t);
                    TankAudio.SfxPitched("clank", R(1.05f, 1.25f), 0.8f);
                    continue;
                }
                if (fromHuman0 && t.team == 1)
                {
                    hitEnemy = true;
                    statDamage += Mathf.RoundToInt(Mathf.Min(dmg, Mathf.Max(0f, t.hp)));
                }
                ApplyDamage(t, dmg);
            }
            if (fromHuman0 && hitEnemy) statHits++;
        }

        void ApplyDamage(TankUnit t, float dmg)
        {
            if (t.dead) return;
            t.hp -= dmg;
            t.hitT = 0.2f;
            Color fc = t.team == 0 ? new Color(1f, 0.46f, 0.38f) : new Color(1f, 0.88f, 0.5f);
            AddFloat(t.pos + Vector3.up * 3.1f, "-" + Mathf.Max(1, Mathf.RoundToInt(dmg)), fc, 30, 0.9f);
            Emit(0, t.pos + Vector3.up * 1.4f, Vector3.up * 1.6f, 0f, 2f, 0.16f, 1.6f, 2.8f, new Color(1f, 0.82f, 0.5f, 0.75f), new Color(1f, 0.42f, 0.2f, 0f), 0.75f, 1.2f);
            if (t.hp <= 0f)
            {
                KillTank(t);
            }
            else
            {
                TankAudio.SfxPitched("hit", R(0.95f, 1.12f), 0.8f);
                for (int i = 0; i < 5; i++)
                    Emit(0, t.pos + Vector3.up * 1.2f, new Vector3(R(-4f, 4f), R(1.5f, 5f), R(-4f, 4f)), 9f, 0.8f, R(0.22f, 0.4f), R(0.16f, 0.26f), 0.03f, new Color(1f, 0.9f, 0.55f, 1f), new Color(1f, 0.45f, 0.18f, 0f), 1f, 1.1f);
            }
        }

        void SpawnShieldBlockFx(TankUnit t)
        {
            Emit(3, new Vector3(t.pos.x, 0.09f, t.pos.z), Vector3.zero, 0f, 0f, 0.35f, 1.6f, 3.6f, new Color(0.5f, 0.92f, 1f, 0.9f), new Color(0.5f, 0.92f, 1f, 0f), 0.9f, 1.1f);
            Emit(0, t.pos + Vector3.up * 1.2f, Vector3.up * 1.2f, 0f, 2f, 0.22f, 2.2f, 3.4f, new Color(0.6f, 0.95f, 1f, 0.7f), new Color(0.4f, 0.8f, 1f, 0f), 0.7f, 1.2f);
            AddFloatLabel(t.pos + Vector3.up * 3.1f, "shield_word", 1.0f);
        }

        void KillTank(TankUnit t)
        {
            if (t.dead) return;
            t.dead = true;
            t.hp = 0f;
            t.charging = false; t.charge = 0f;
            SpawnBigBoom(t.pos);
            TankAudio.SfxPitched("explosion", R(0.86f, 1.05f), 1f);
            Shake(0.8f, 0.5f);
            if (!paused && (phase == TankData.Phase.Playing || phase == TankData.Phase.Menu)) SloMo(0.32f, 0.16f);
            if (t.root != null) t.root.gameObject.SetActive(false);
            if (phase == TankData.Phase.Menu)
            {
                if (attractRespawnT <= 0f) attractRespawnT = 1.5f;
                return;
            }
            SpawnPickup(t.pos);
        }

        // ==================== 补给 ====================
        void SpawnPickup(Vector3 pos)
        {
            int count = 0;
            for (int i = 0; i < pickups.Count; i++) if (pickups[i].active) count++;
            if (count >= 3)
            {
                Pickup oldest = null;
                for (int i = 0; i < pickups.Count; i++)
                    if (pickups[i].active && (oldest == null || pickups[i].age > oldest.age)) oldest = pickups[i];
                if (oldest != null) { oldest.active = false; if (oldest.go != null) Destroy(oldest.go); }
            }
            float r = Random.value;
            TankData.PowerType type = r < 0.42f ? TankData.PowerType.Heal : (r < 0.62f ? TankData.PowerType.Shield : (r < 0.82f ? TankData.PowerType.Rapid : TankData.PowerType.Speed));
            var p = new Pickup { active = true, type = type, pos = new Vector3(pos.x, 0f, pos.z), age = 0f, life = 14f };
            p.go = TankModels.BuildPickupObject(type);
            p.go.transform.SetParent(pkRoot, false);
            p.go.transform.position = p.pos;
            pickups.Add(p);
            Emit(3, new Vector3(p.pos.x, 0.09f, p.pos.z), Vector3.zero, 0f, 0f, 0.45f, 0.6f, 2.4f, new Color(1f, 0.95f, 0.7f, 0.8f), new Color(1f, 0.85f, 0.5f, 0f), 0.8f, 1.1f);
        }

        void UpdatePickups(float dt)
        {
            float tnow = Time.time;
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                var p = pickups[i];
                if (!p.active) { pickups.RemoveAt(i); continue; }
                p.age += dt;
                if (p.age > p.life) { p.active = false; if (p.go != null) Destroy(p.go); pickups.RemoveAt(i); continue; }
                if (p.go == null) continue;
                float bob = 0.22f + Mathf.Sin(tnow * 3.2f + i) * 0.16f;
                float s = Mathf.Min(1f, p.age / 0.28f);
                if (p.life - p.age < 3f) s *= 0.86f + 0.14f * Mathf.Sin(tnow * 16f);
                if (s < 0.05f) s = 0.05f;
                p.go.transform.position = p.pos + Vector3.up * bob;
                p.go.transform.localScale = Vector3.one * (s * 0.92f);
                p.go.transform.rotation = Quaternion.Euler(0f, tnow * 80f, 0f);
                bool taken = false;
                for (int k = 0; k < tanks.Count; k++)
                {
                    var t = tanks[k];
                    if (t.dead || t.spawnT > 0f) continue;
                    float dx = t.pos.x - p.pos.x, dz = t.pos.z - p.pos.z;
                    if (dx * dx + dz * dz < 1.55f * 1.55f)
                    {
                        ApplyPickup(t, p.type);
                        p.active = false;
                        if (p.go != null) Destroy(p.go);
                        taken = true;
                        break;
                    }
                }
                if (taken) pickups.RemoveAt(i);
            }
        }

        void ApplyPickup(TankUnit t, TankData.PowerType type)
        {
            switch (type)
            {
                case TankData.PowerType.Heal:
                    t.hp = Mathf.Min(t.maxHp, t.hp + Mathf.Round(t.maxHp * 0.35f));
                    break;
                case TankData.PowerType.Shield: t.shieldT = 7f; break;
                case TankData.PowerType.Rapid: t.rapidT = 8f; break;
                case TankData.PowerType.Speed: t.speedT = 8f; break;
            }
            AddFloatLabel(t.pos + Vector3.up * 3.7f, TankData.Powers[(int)type].labelKey, 1.45f);
            Color c = TankData.Powers[(int)type].color;
            Emit(3, new Vector3(t.pos.x, 0.09f, t.pos.z), Vector3.zero, 0f, 0f, 0.42f, 0.8f, 3.0f, WithA(c, 0.9f), WithA(c, 0f), 0.9f, 1.1f);
            for (int i = 0; i < 8; i++)
            {
                Vector3 d = DirOf(i * 45f);
                Emit(0, t.pos + Vector3.up * 1.2f, d * 3.4f + Vector3.up * 1.8f, 0.5f, 1.4f, 0.5f, 0.42f, 0.05f, WithA(c, 1f), WithA(c, 0f), 1f, 1.2f);
            }
            TankAudio.Sfx("pickup");
        }

        // ==================== 特效 ====================
        void SpawnExplosionFx(Vector3 pos, float radius)
        {
            Vector3 gp = new Vector3(pos.x, 0.1f, pos.z);
            Color fireA = new Color(1f, 0.86f, 0.46f, 1f);
            Color fireB = new Color(1f, 0.42f, 0.14f, 0f);
            // 核心闪光（白黄 → 橙）
            Emit(0, pos + Vector3.up * 0.5f, Vector3.zero, 0f, 0f, 0.2f, radius * 0.55f, radius * 1.7f, new Color(1f, 0.98f, 0.84f, 1f), new Color(1f, 0.55f, 0.18f, 0f), 1f, 1.2f);
            Emit(0, pos + Vector3.up * 0.35f, Vector3.zero, 0f, 0f, 0.26f, radius * 0.35f, radius * 1.05f, new Color(1f, 0.98f, 0.9f, 1f), new Color(1f, 0.72f, 0.3f, 0f), 1f, 1.1f);
            // 地面冲击环 ×2 + 光斑
            Emit(3, gp, Vector3.zero, 0f, 0f, 0.3f, radius * 0.5f, radius * 1.7f, new Color(1f, 0.9f, 0.62f, 1f), new Color(1f, 0.5f, 0.2f, 0f), 1f, 1.0f);
            Emit(3, gp, Vector3.zero, 0f, 0f, 0.48f, radius * 0.3f, radius * 1.25f, new Color(1f, 0.72f, 0.36f, 0.65f), new Color(1f, 0.4f, 0.16f, 0f), 0.65f, 1.2f);
            Emit(2, new Vector3(pos.x, 0.08f, pos.z), Vector3.zero, 0f, 0f, 0.55f, radius * 0.4f, radius * 1.45f, new Color(1f, 0.72f, 0.34f, 0.55f), new Color(1f, 0.4f, 0.16f, 0f), 0.55f, 1.25f);
            // 火焰团（保持明亮橙黄，逐渐烧尽）
            int nf = 7 + Mathf.RoundToInt(radius * 1.5f);
            for (int i = 0; i < nf; i++)
            {
                Vector3 d = new Vector3(R(-1f, 1f), R(0.2f, 1.1f), R(-1f, 1f)).normalized;
                Emit(0, pos + Vector3.up * R(0.25f, 0.9f) + d * R(0f, radius * 0.28f), d * R(0.8f, radius * 1.5f) + Vector3.up * R(0.5f, 1.5f), -1.8f, 2.0f,
                    R(0.4f, 0.68f), radius * R(0.32f, 0.48f), radius * R(0.62f, 0.95f), fireA, fireB, 0.95f, 1.1f);
            }
            // 烟
            for (int i = 0; i < 5; i++)
            {
                Vector3 d = new Vector3(R(-1f, 1f), R(0.3f, 1f), R(-1f, 1f)).normalized;
                Emit(0, pos + Vector3.up * R(0.5f, 1.2f), d * R(0.4f, 1.4f) + Vector3.up * R(0.4f, 1f), -0.5f, 1.5f,
                    R(0.8f, 1.3f), radius * 0.26f, radius * 0.9f, new Color(0.52f, 0.5f, 0.52f, 0.4f), new Color(0.3f, 0.3f, 0.34f, 0f), 0.4f, 1.25f);
            }
            // 碎片
            int ns = 6 + Mathf.RoundToInt(radius * 1.7f);
            Color shardA = new Color(1f, 0.74f, 0.36f, 1f), shardB = new Color(0.36f, 0.32f, 0.3f, 1f);
            for (int i = 0; i < ns; i++)
            {
                Vector3 d = DirOf(R(0f, 360f));
                Emit(1, pos + Vector3.up * 0.5f, d * R(4f, 11f) + Vector3.up * R(4f, 10f), 19f, 0.5f, R(0.55f, 0.95f), R(0.26f, 0.46f), 0.04f,
                    Color.Lerp(shardA, shardB, Random.value), shardB, 1f, 1f, true, R(240f, 620f));
            }
            // 火星
            int nsp = 10 + Mathf.RoundToInt(radius);
            for (int i = 0; i < nsp; i++)
            {
                Vector3 d = new Vector3(R(-1f, 1f), R(0.3f, 1f), R(-1f, 1f)).normalized;
                Emit(0, pos + Vector3.up * 0.45f, d * R(6f, 16f), 12f, 0.5f, R(0.26f, 0.55f), R(0.18f, 0.32f), 0.03f, new Color(1f, 0.94f, 0.6f, 1f), new Color(1f, 0.5f, 0.18f, 0f), 1f, 1.05f);
            }
        }

        void SpawnBigBoom(Vector3 pos)
        {
            SpawnExplosionFx(pos + Vector3.up * 0.4f, 4.8f);
            Emit(0, pos + Vector3.up * 1.1f, Vector3.zero, 0f, 0f, 0.3f, 3.2f, 10f, new Color(1f, 0.97f, 0.86f, 1f), new Color(1f, 0.52f, 0.2f, 0f), 1f, 1.15f);
            for (int i = 0; i < 6; i++)
            {
                Vector3 o = new Vector3(R(-2.4f, 2.4f), R(0.4f, 1.8f), R(-2.4f, 2.4f));
                Vector3 d = new Vector3(R(-1f, 1f), R(0.3f, 1f), R(-1f, 1f)).normalized;
                Emit(0, pos + o, d * R(1f, 3.4f), -1.6f, 2f, R(0.45f, 0.78f), 1.6f, 3.6f, new Color(1f, 0.82f, 0.45f, 1f), new Color(1f, 0.38f, 0.14f, 0f), 0.9f, 1.1f);
            }
        }

        void UpdateParticles(float dt)
        {
            if (dt <= 0f) return;
            for (int tp = 0; tp < pools.Length; tp++)
            {
                var pool = pools[tp];
                for (int i = 0; i < pool.Count; i++)
                {
                    var p = pool[i];
                    if (!p.active) continue;
                    p.life -= dt;
                    if (p.life <= 0f) { p.active = false; p.go.SetActive(false); continue; }
                    float k = 1f - p.life / p.maxLife;
                    p.vel.y -= p.g * dt;
                    if (p.drag > 0f) p.vel *= Mathf.Max(0f, 1f - p.drag * dt);
                    p.pos += p.vel * dt;
                    if (p.floor && p.pos.y < 0.08f) { p.pos.y = 0.08f; p.vel.y = 0f; p.vel.x *= 0.7f; p.vel.z *= 0.7f; }
                    var tr = p.go.transform;
                    tr.position = p.pos;
                    float s = Mathf.Lerp(p.s0, p.s1, Ease.OutCubic(k));
                    if (p.type == 2 || p.type == 3) tr.localScale = new Vector3(s, 1f, s);
                    else tr.localScale = new Vector3(s, s, s);
                    if (p.spin != 0f) tr.Rotate(p.spinAx, p.spin * dt, Space.Self);
                    Color c = Color.Lerp(p.c0, p.c1, k);
                    c.a = Mathf.Lerp(p.c0.a, p.c1.a, k) * Mathf.Pow(1f - k, p.alphaPow) * p.a0;
                    p.mpb.SetColor("_Color", c);
                    p.r.SetPropertyBlock(p.mpb);
                }
            }
        }

        // ==================== 浮字 ====================
        void AddFloat(Vector3 pos, string text, Color color, float size, float dur)
        {
            floats.Add(new FloatFx { pos = pos, t = 0f, dur = dur, text = text, color = color, size = size, rise = 1.6f });
        }
        void AddFloatLabel(Vector3 pos, string labelKey, float dur)
        {
            floats.Add(new FloatFx { pos = pos, t = 0f, dur = dur, labelKey = labelKey, color = Color.white, size = 1f, rise = 1.2f });
        }
        void UpdateFloats(float dt)
        {
            for (int i = floats.Count - 1; i >= 0; i--)
            {
                floats[i].t += dt;
                if (floats[i].t >= floats[i].dur) floats.RemoveAt(i);
            }
        }

        // ==================== 坦克外观同步 ====================
        void ApplyTankTransform(TankUnit t, float dropY)
        {
            if (t.root == null) return;
            t.root.position = new Vector3(t.pos.x, dropY, t.pos.z);
            t.root.rotation = Quaternion.Euler(0f, t.yaw, 0f);
        }

        void UpdateTankVisuals(float dt)
        {
            float tnow = Time.unscaledTime;
            bool playing = phase == TankData.Phase.Playing;
            for (int i = 0; i < tanks.Count; i++)
            {
                var t = tanks[i];
                if (t.root == null || t.dead) continue;
                float dropY = 0f, scale = 1f;
                if (t.spawnT > 0f)
                {
                    float k = 1f - t.spawnT / Mathf.Max(0.01f, t.spawnDur);
                    dropY = (1f - Ease.OutCubic(k)) * 5.5f;
                    scale = 0.72f + 0.28f * Ease.OutBack(k);
                }
                t.trackPhase += Mathf.Abs(t.speed) * dt * 1.85f;
                float spdK = Mathf.Clamp01(Mathf.Abs(t.speed) / Mathf.Max(1f, t.def.speed));
                float pitch = t.speed * 0.42f + Mathf.Sin(t.trackPhase * 2.1f) * spdK * 1.2f;
                float roll = Mathf.Sin(t.trackPhase * 1.7f) * spdK * 0.75f;
                if (t.hull != null)
                {
                    t.hull.localRotation = Quaternion.Euler(pitch, 0f, roll);
                    t.hull.localPosition = new Vector3(0f, 0.03f + Mathf.Abs(Mathf.Sin(t.trackPhase * 3.2f)) * 0.05f * spdK, 0f);
                }
                if (t.turret != null)
                {
                    t.turret.localPosition = new Vector3(0f, 1.05f, 0.12f - t.recoil * 0.26f);
                    t.turret.localRotation = Quaternion.identity;
                }
                t.root.position = new Vector3(t.pos.x, dropY, t.pos.z);
                t.root.rotation = Quaternion.Euler(0f, t.yaw, 0f);
                t.root.localScale = new Vector3(scale, scale, scale);

                Color ringC = t.team == 0 ? TankData.TeamPlayerRing : TankData.TeamEnemyRing;
                if (t.human >= 0 && playing)
                {
                    float pulse = 0.78f + 0.22f * Mathf.Sin(tnow * 4.6f + t.human * 1.7f);
                    ringC = WithA(ringC, pulse);
                }
                else ringC = WithA(ringC, 0.72f);
                if (t.hitT > 0f) ringC = Color.Lerp(ringC, Color.white, Mathf.Clamp01(t.hitT / 0.2f) * 0.8f);
                if (t.ringR != null) TankModels.SetGlowColor(t.ringR, ringC);

                bool sh = t.shieldT > 0f;
                if (t.shieldGo != null && t.shieldGo.activeSelf != sh) t.shieldGo.SetActive(sh);
                if (sh && t.shieldR != null)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(tnow * 8f);
                    float a = 0.14f + 0.1f * pulse;
                    if (t.shieldT < 1.6f) a *= 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(tnow * 18f));
                    TankModels.SetGlowColor(t.shieldR, new Color(0.46f, 0.9f, 1f, a));
                    t.shieldGo.transform.localScale = new Vector3(2.95f + 0.06f * pulse, 2.45f + 0.05f * pulse, 2.95f + 0.06f * pulse);
                }
            }
        }

        // ==================== 音频循环 ====================
        void UpdateLoops(float dt)
        {
            TankUnit p = null;
            for (int i = 0; i < tanks.Count; i++)
                if (tanks[i].human == 0 && !tanks[i].dead && tanks[i].spawnT <= 0f) { p = tanks[i]; break; }
            if (p != null && phase == TankData.Phase.Playing)
            {
                float spd = Mathf.Clamp01(Mathf.Abs(p.speed) / Mathf.Max(1f, p.def.speed));
                TankAudio.TickLoops(dt, spd, p.charging, p.charge, true);
            }
            else TankAudio.TickLoops(dt, 0f, false, 0f, false);
        }

        // ==================== 触控 ====================
        void PollTouch()
        {
            touchFireHeld = false;
            touchFwd = 0f; touchTurn = 0f;
            if (!smallScreen && !touchDevice) { joyActive = false; joyFinger = -1; fireFinger = -1; joyKnob = Vector2.zero; return; }
            float u = hudU;
            float vwV = Screen.width / u, vhV = 720f;
            // 小屏（横屏手机 u 较小）时放大触控控件，保证实际像素尺寸适合拇指
            touchScale = Mathf.Clamp(0.98f / Mathf.Max(0.45f, u), 1f, 1.9f);
            float ts = touchScale;
            joyRadius = 58f * ts;
            fireRadius = 54f * ts;
            fireCenter = new Vector2(vwV - 96f * ts, vhV - 102f * ts);
            Vector2 joyDefault = new Vector2(104f * ts, vhV - 104f * ts);
            bool inGame = phase == TankData.Phase.Playing || phase == TankData.Phase.RoundIntro || phase == TankData.Phase.RoundEnd;
            bool joySeen = false, fireSeen = false;
            Vector2 takenKnob = Vector2.zero;
            Vector2 basePos = joyBase;

            for (int i = 0; i < Input.touchCount; i++)
            {
                var tc = Input.touches[i];
                Vector2 vp = new Vector2(tc.position.x / u, (Screen.height - tc.position.y) / u);
                int id = tc.fingerId;
                if (tc.phase == TouchPhase.Began)
                {
                    if (inGame && !paused)
                    {
                        if (joyFinger < 0 && vp.x < vwV * 0.5f && vp.y > vhV * 0.34f && vp.y < vhV - 12f)
                        {
                            joyFinger = id;
                            float minX = 76f * ts, maxY = vhV - 76f * ts;
                            joyBase = new Vector2(Mathf.Clamp(vp.x, minX, vwV * 0.5f - 20f), Mathf.Clamp(vp.y, 30f, Mathf.Max(30f, maxY)));
                            basePos = joyBase;
                        }
                        else if (fireFinger < 0 && Vector2.Distance(vp, fireCenter) <= fireRadius * 1.55f)
                        {
                            fireFinger = id;
                        }
                    }
                }
                if (id == joyFinger)
                {
                    if (tc.phase == TouchPhase.Ended || tc.phase == TouchPhase.Canceled) { joyFinger = -1; }
                    else
                    {
                        joySeen = true;
                        Vector2 d = vp - basePos;
                        float len = d.magnitude;
                        float dead = 9f;
                        if (len > dead)
                        {
                            Vector2 n = d / Mathf.Max(0.001f, len);
                            float amt = Mathf.Clamp01((len - dead) / (joyRadius * 0.82f));
                            touchTurn = n.x * amt;
                            touchFwd = -n.y * amt;
                            float show = Mathf.Clamp(len, 0f, joyRadius);
                            takenKnob = n * show;
                        }
                    }
                }
                if (id == fireFinger)
                {
                    if (tc.phase == TouchPhase.Ended || tc.phase == TouchPhase.Canceled) fireFinger = -1;
                    else fireSeen = true;
                }
            }
            if (joyFinger < 0) { joyKnob = Vector2.zero; joyActive = false; joyBase = joyDefault; }
            else { joyActive = joySeen; joyKnob = takenKnob; }
            touchFireHeld = fireSeen;
        }

        // ==================== 预测弹道（HUD 绘制） ====================
        public bool PredictArc(TankUnit t, List<Vector3> pts)
        {
            pts.Clear();
            if (t == null || !t.charging || t.dead) return false;
            float force = Mathf.Lerp(t.def.minForce, t.def.maxForce, Mathf.Clamp01(t.charge));
            Vector3 dir = DirOf(t.yaw);
            Vector3 p = t.pos + dir * 2.3f + Vector3.up * 1.55f;
            Vector3 v = dir * force + Vector3.up * TankData.ShellVy;
            const float step = 0.07f;
            for (int i = 0; i < 30; i++)
            {
                v.y -= TankData.ShellGravity * step;
                p += v * step;
                if (p.y <= 0.12f)
                {
                    p.y = 0.1f;
                    pts.Add(p);
                    break;
                }
                bool stop = Mathf.Abs(p.x) > TankData.HalfX + 1.2f || Mathf.Abs(p.z) > TankData.HalfZ + 1.2f;
                if (arena != null && !stop)
                {
                    for (int k = 0; k < arena.obstacles.Length; k++)
                    {
                        var o = arena.obstacles[k];
                        bool inside;
                        if (o.circle) { float ddx = p.x - o.x, ddz = p.z - o.z; float rr = o.r + 0.2f; inside = ddx * ddx + ddz * ddz < rr * rr; }
                        else inside = Mathf.Abs(p.x - o.x) < o.hx + 0.2f && Mathf.Abs(p.z - o.z) < o.hz + 0.2f;
                        if (inside && p.y < arena.heights[k] + 0.2f) { stop = true; pts.Add(p); break; }
                    }
                }
                if (stop) break;
                pts.Add(p);
            }
            return pts.Count > 0;
        }
    }
}

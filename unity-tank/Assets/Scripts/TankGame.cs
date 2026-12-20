using System.Collections.Generic;
using UnityEngine;
using TankKind = Marszm80.SteelVanguard.TankData.TankKind;
using PowerType = Marszm80.SteelVanguard.TankData.PowerType;

namespace Marszm80.SteelVanguard
{
    /// <summary>《钢铁防线》主控：菜单、关卡流程、玩家 / 敌军 AI、输入（键盘 + 多点触控）、暂停与结算。</summary>
    public partial class TankGame : MonoBehaviour
    {
        public TankData.Phase phase = TankData.Phase.Menu;
        public bool paused;
        public float pausedUiHint; // 仅用于防止未使用警告
        public bool smallScreen, touchDevice;
        public TankLayout layout;

        // 菜单
        public int menuMode;      // 0 单人 / 1 双人
        public int menuLevel = 1; // 难度 0..2
        public int menuRow;       // 0 模式 / 1 难度 / 2 开始
        public float menuT;
        public float menuSelectT;

        // 运行数据
        public int playerCount = 1;
        public int difficulty = 1;
        public int stage;             // 0 起
        public int score1, score2;
        public int hiScore;
        public int killsRun;
        public int[] lives = new int[2];
        public int[] runStars = new int[2];
        public bool newRecord;
        public int killsStage;
        public float stageTime;
        public bool perfectStage = true;
        public bool gameOverWinBase; // 基地被毁导致的失败

        // 地图
        public byte[,] tiles = new byte[TankData.Grid, TankData.Grid];
        public byte[,] quarters = new byte[TankData.Grid, TankData.Grid];
        public bool baseAlive = true;
        public bool baseAlerted;
        public float fortTime;
        public bool fortSteel;
        public TankArt art;
        public float artTime;

        // 实体
        public Tank[] players = new Tank[2];
        public List<Tank> enemies = new List<Tank>();
        public TankKind[] enemyQueue;
        public bool[] enemyBonus;
        public int spawnedCount;
        public int enemiesKilled;
        public float spawnTimer;
        public int spawnCursor;
        public bool finalWaveShown;
        public Bullet[] bullets = new Bullet[28];
        public PowerUp powerup;
        public float freezeTime;
        public float grenadePulse;

        // 计时 / 演出
        public float introT;
        public float clearT;
        public float gameOverT;
        public float dieTimer;
        public bool dying;
        public int loseReason; // 0 阵亡 / 1 基地失守
        public float flash;    // 白闪 0..1（未缩放衰减）
        public float fade;     // 过场暗场 0..1
        public float bannerTime, bannerDur;
        public string bannerKey = "";
        public float shakeTime, shakeDur, shakeAmp;
        public float shakeOx, shakeOy;
        public float hitStop;
        public float scorePopT0, scorePopT1;
        public float baseBreakT;

        // 粒子 / 浮字 / 爆炸 / 枪口焰
        public List<Particle> particles = new List<Particle>();
        public List<FloatText> floatTexts = new List<FloatText>();
        public List<ScorePop> scorePops = new List<ScorePop>();
        public List<ExplosionFx> explosions = new List<ExplosionFx>();
        public List<MuzzleFx> muzzles = new List<MuzzleFx>();

        // 输入状态
        int[] lastKeyDir = { -1, -1 };
        public int touchDir = -1;
        public bool touchFire;
        public bool dpadActive;
        public Vector2 dpadKnob = Vector2.zero;
        int dpadFinger = -1, fireFinger = -1;
        readonly Dictionary<int, TankArt> artCache = new Dictionary<int, TankArt>();
        bool inited;
        public TankHud hud;

        public class Tank
        {
            public bool active;
            public bool player;
            public int playerId;
            public TankKind kind;
            public float x, y;
            public TankData.Dir dir;
            public int hp, maxHp;
            public float speed, baseSpeed, bulletSpeed, fireCd, fireTimer;
            public float track;
            public float slide;
            public float invulnTime, shieldTime;
            public bool spawning;
            public float spawnTimer;
            public bool bonus;
            public bool dead;
            public float respawnTimer;
            public float thinkTimer, stuckTime;
            public int stars;
            public int spawnPoint;
            public float hitFlash;
        }
        public class Bullet
        {
            public bool active;
            public Tank owner;
            public bool fromPlayer;
            public int ownerId;
            public float x, y;
            public TankData.Dir dir;
            public float speed;
            public bool breaksSteel;
            public float trailT;
        }
        public class PowerUp
        {
            public bool active;
            public TankData.PowerType type;
            public float x, y, life, age;
        }
        public struct Particle
        {
            public float x, y, vx, vy, life, maxLife, size, gravity;
            public Color32 color;
        }
        public struct FloatText
        {
            public float x, y, t, dur;
            public string key;
        }
        public struct ScorePop
        {
            public float x, y, t, dur;
            public int amount;
            public int playerId;
        }
        public struct ExplosionFx
        {
            public float x, y, t, dur, scale;
            public bool big;
        }
        public struct MuzzleFx
        {
            public float x, y, t, dur;
            public TankData.Dir dir;
            public bool player;
        }

        public int TotalEnemies => enemyQueue != null ? enemyQueue.Length : TankData.EnemiesPerStage;
        public int RemainingEnemies => Mathf.Max(0, TotalEnemies - enemiesKilled);
        public bool FortWarning => fortSteel && fortTime > 0f && fortTime < 3f && ((int)(fortTime * 8f) & 1) == 0;

        void Awake()
        {
            Application.targetFrameRate = 60;
            TankAudio.Init(gameObject);
            smallScreen = TankBridgeSmallScreen() != 0;
            touchDevice = TankBridgeIsTouch() != 0;
            hiScore = PlayerPrefs.GetInt("sv_hi", 0);
            for (int i = 0; i < bullets.Length; i++) bullets[i] = new Bullet();
            EnsureArt(0);
            hud = new TankHud(this);
            EnterMenu(true);
        }

        private void OnGUI()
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

        public TankArt EnsureArt(int theme)
        {
            theme = ((theme % TankData.Themes.Length) + TankData.Themes.Length) % TankData.Themes.Length;
            if (!artCache.TryGetValue(theme, out var a))
            {
                a = new TankArt(TankData.Themes[theme]);
                artCache[theme] = a;
            }
            art = a;
            return a;
        }

        // ==================== 菜单 / 流程 ====================
        public void EnterMenu(bool first = false)
        {
            phase = TankData.Phase.Menu;
            paused = false;
            Time.timeScale = 1f;
            TankAudio.SetDucked(false);
            TankAudio.PlaySong("title");
            menuT = 0f;
            fade = first ? 1f : 0.9f;
            flash = 0f;
            if (!first) TankAudio.Sfx("ui");
            EnsureArt(0);
            BuildAttractMap();
            ClearFx();
            bannerKey = "";
        }

        public void CycleMenuMode(int dir)
        {
            if (smallScreen) { menuMode = 0; return; }
            menuMode = (menuMode + dir + 2) % 2;
            menuSelectT = 0f;
            TankAudio.Sfx("ui");
        }
        public void CycleMenuLevel(int dir)
        {
            menuLevel = (menuLevel + dir + 3) % 3;
            menuSelectT = 0f;
            TankAudio.Sfx("ui");
        }
        public void SelectMenuRow(int row)
        {
            if (menuRow != row) { menuRow = row; TankAudio.Sfx("ui"); }
        }

        public void StartRun()
        {
            TankAudio.Sfx("select");
            playerCount = smallScreen ? 1 : (menuMode == 0 ? 1 : 2);
            difficulty = Mathf.Clamp(menuLevel, 0, 2);
            score1 = score2 = 0;
            killsRun = 0;
            lives[0] = lives[1] = TankData.PlayerLives;
            runStars[0] = runStars[1] = 0;
            stage = 0;
            newRecord = false;
            scorePopT0 = scorePopT1 = 0f;
            StartStage(0);
        }

        void StartStage(int s)
        {
            stage = Mathf.Max(0, s);
            LoadStageData();
            phase = TankData.Phase.Intro;
            paused = false;
            Time.timeScale = 1f;
            introT = 0f;
            clearT = 0f; gameOverT = 0f; dieTimer = 0f; dying = false;
            bannerKey = "";
            fade = 0.85f;
            flash = 0f;
            EnsureArt(TankData.StageTheme(stage));
            TankAudio.PlaySong(stage % 2 == 0 ? "battle_a" : "battle_b");
            TankAudio.Sfx("spawn");
        }

        public void RetryRun()
        {
            TankAudio.Sfx("select");
            score1 = score2 = 0; killsRun = 0;
            lives[0] = lives[1] = TankData.PlayerLives;
            runStars[0] = runStars[1] = 0;
            stage = 0; newRecord = false;
            StartStage(0);
        }

        public void BackToMenu()
        {
            EnterMenu(false);
        }

        public void TogglePause()
        {
            if (phase != TankData.Phase.Playing && phase != TankData.Phase.Intro) return;
            if (dying) return;
            paused = !paused;
            Time.timeScale = paused ? 0f : 1f;
            TankAudio.SetDucked(paused);
            TankAudio.Sfx("ui");
        }

        public void Banner(string key, float dur)
        {
            bannerKey = key ?? "";
            bannerTime = dur;
            bannerDur = dur;
        }

        public void AddFlash(float v) { flash = Mathf.Max(flash, v); }
        public void Shake(float amp, float dur)
        {
            if (amp >= shakeAmp * Mathf.Clamp01(shakeTime / Mathf.Max(0.01f, shakeDur)))
            {
                shakeAmp = amp; shakeDur = dur; shakeTime = dur;
            }
        }

        // ==================== 地图加载 ====================
        void BuildAttractMap()
        {
            // 标题背景使用第 1 关地图 + 默认艺术资源
            LoadStageData(false);
        }

        void LoadStageData(bool resetEntities = true)
        {
            var def = TankData.StageAt(stage);
            for (int y = 0; y < TankData.Grid; y++)
                for (int x = 0; x < TankData.Grid; x++)
                {
                    tiles[y, x] = 0; quarters[y, x] = 0;
                    char ch = (y < def.rows.Length && x < def.rows[y].Length) ? def.rows[y][x] : '.';
                    switch (ch)
                    {
                        case 'B': tiles[y, x] = (byte)TankData.TileType.Brick; quarters[y, x] = 15; break;
                        case 'S': tiles[y, x] = (byte)TankData.TileType.Steel; break;
                        case 'W': tiles[y, x] = (byte)TankData.TileType.Water; break;
                        case 'T': tiles[y, x] = (byte)TankData.TileType.Trees; break;
                        case 'I': tiles[y, x] = (byte)TankData.TileType.Ice; break;
                    }
                }
            // 出生点清空
            foreach (var sp in TankData.EnemySpawns) ClearCellForSpawn(sp[0], sp[1]);
            for (int i = 0; i < 2; i++) ClearCellForSpawn((int)TankData.PlayerSpawns[i][0], (int)TankData.PlayerSpawns[i][1]);
            // 基地与砖墙
            var fort = TankData.FortCells;
            for (int i = 0; i < fort.Length; i++)
            {
                int fx = fort[i][0], fy = fort[i][1];
                tiles[fy, fx] = (byte)TankData.TileType.Brick; quarters[fy, fx] = 15;
            }
            tiles[TankData.BaseCellY, TankData.BaseCellX] = (byte)TankData.TileType.Base;
            quarters[TankData.BaseCellY, TankData.BaseCellX] = 0;

            baseAlive = true; baseAlerted = false; fortSteel = false; fortTime = 0f;
            freezeTime = 0f; grenadePulse = 0f; baseBreakT = 0f;
            enemies.Clear();
            for (int i = 0; i < bullets.Length; i++) bullets[i].active = false;
            powerup = new PowerUp { active = false };
            completedClear = false;
            if (!resetEntities) return;
            ClearFx();
            killsStage = 0; stageTime = 0f; perfectStage = true;
            enemyQueue = TankData.BuildEnemyQueue(stage, difficulty, out enemyBonus);
            spawnedCount = 0; enemiesKilled = 0; spawnTimer = 0.9f; spawnCursor = 0; finalWaveShown = false;
            lastKeyDir[0] = lastKeyDir[1] = -1;
            for (int i = 0; i < 2; i++)
            {
                if (i >= playerCount)
                {
                    players[i] = new Tank { active = false, player = true, playerId = i, dead = true };
                    continue;
                }
                var p = new Tank
                {
                    player = true, playerId = i, kind = i == 0 ? TankData.TankKind.Player1 : TankData.TankKind.Player2,
                    x = TankData.PlayerSpawns[i][0], y = TankData.PlayerSpawns[i][1], dir = TankData.Dir.Up,
                    active = true, dead = false, hp = 1, maxHp = 1, stars = runStars[i],
                    baseSpeed = TankData.PlayerSpeed, speed = TankData.PlayerSpeed, bulletSpeed = TankData.PlayerBulletSpeed,
                    invulnTime = 2.4f, shieldTime = 0f, fireTimer = 0.1f, slide = 0f, spawnTimer = 0f
                };
                players[i] = p;
            }
        }

        void ClearCellForSpawn(int x, int y)
        {
            if (x < 0 || y < 0 || x >= TankData.Grid || y >= TankData.Grid) return;
            if (x == TankData.BaseCellX && y == TankData.BaseCellY) return;
            tiles[y, x] = 0; quarters[y, x] = 0;
        }

        bool completedClear;

        // ==================== 主循环 ====================
        void Update()
        {
            if (!inited) { inited = true; }
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            TankAudio.UpdateDuck(udt);
            menuT += udt;
            artTime += udt;
            flash = Mathf.MoveTowards(flash, 0f, udt / 0.4f);
            fade = Mathf.MoveTowards(fade, 0f, udt / 0.32f);
            if (bannerTime > 0f) bannerTime = Mathf.Max(0f, bannerTime - udt);
            // 震屏（未缩放时间，仅用于画面）
            if (shakeTime > 0f)
            {
                shakeTime = Mathf.Max(0f, shakeTime - udt);
                float k = Mathf.Clamp01(shakeTime / Mathf.Max(0.01f, shakeDur));
                float amp = shakeAmp * k * k * 9f;
                float tt = Time.unscaledTime * 38f;
                shakeOx = (Mathf.PerlinNoise(tt, 0.31f) - 0.5f) * 2f * amp;
                shakeOy = (Mathf.PerlinNoise(4.7f, tt) - 0.5f) * 2f * amp;
            }
            else { shakeOx = shakeOy = 0f; shakeAmp = 0f; }

            if (Input.anyKeyDown || Input.GetMouseButtonDown(0)) TankAudio.Nudge();

            // 输入布局（同时供触控与渲染）
            layout = TankLayout.Compute(smallScreen);
            PollTouch();

            if (phase == TankData.Phase.Menu)
            {
                UpdateMenuInput();
                return;
            }

            if (paused)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) TogglePause();
                return;
            }

            if ((phase == TankData.Phase.Playing || phase == TankData.Phase.Intro) &&
                (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)))
            {
                TogglePause();
                return;
            }

            if (phase == TankData.Phase.GameOver)
            {
                gameOverT += udt;
                UpdateGameOverInput();
                UpdateFx(udt);
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (hitStop > 0f)
            {
                hitStop -= udt;
                if (hitStop <= 0f && !paused) Time.timeScale = 1f;
            }
            dt = Mathf.Min(Time.deltaTime, 0.05f);

            // 计分弹跳
            scorePopT0 += udt; scorePopT1 += udt;
            menuSelectT += udt;

            if (phase == TankData.Phase.Intro)
            {
                introT += dt;
                UpdateFx(dt);
                if (introT >= 1.75f)
                {
                    phase = TankData.Phase.Playing;
                    Banner("banner_go", 0.85f);
                    AddFlash(0.22f);
                    TankAudio.Sfx("select");
                }
                return;
            }

            if (phase == TankData.Phase.Clear)
            {
                clearT += dt;
                UpdateFx(dt);
                UpdatePowerupAndPickups(dt);
                if (clearT > 0.85f && bannerKey == "banner_clear") Banner("banner_perfect", 1.5f);
                if (clearT > 2.7f) StartStage(stage + 1);
                return;
            }

            // ------------------ Playing ------------------
            if (dying)
            {
                dieTimer -= dt;
                UpdateBullets(dt);
                UpdateFx(dt);
                if (dieTimer <= 0f) EnterGameOver();
                return;
            }

            stageTime += dt;
            if (fortTime > 0f)
            {
                fortTime -= dt;
                if (fortTime <= 0f)
                {
                    fortTime = 0f;
                    if (fortSteel)
                    {
                        fortSteel = false;
                        var fort = TankData.FortCells;
                        for (int i = 0; i < fort.Length; i++)
                        {
                            int fx = fort[i][0], fy = fort[i][1];
                            tiles[fy, fx] = (byte)TankData.TileType.Brick; quarters[fy, fx] = 15;
                        }
                        EmitRing(TankData.BaseX, TankData.BaseY, 10, 2.2f, new Color32[] { art.th.brickLight }, 2.5f, 0.5f);
                    }
                }
            }
            if (freezeTime > 0f) freezeTime = Mathf.Max(0f, freezeTime - dt);
            if (grenadePulse > 0f) grenadePulse = Mathf.Max(0f, grenadePulse - dt);

            // 玩家
            for (int i = 0; i < playerCount; i++)
            {
                var p = players[i];
                if (p == null) continue;
                var inp = ReadPlayerInput(i);
                UpdatePlayer(p, inp, dt);
            }
            // 敌军出生与 AI
            UpdateEnemySpawn(dt);
            UpdateEnemies(dt);
            UpdateBullets(dt);
            UpdatePowerupAndPickups(dt);
            UpdateFx(dt);

            // 通关判定
            if (!dying && !completedClear && enemiesKilled >= TotalEnemies)
            {
                completedClear = true;
                StartStageClear();
            }
        }

        // ==================== 菜单输入 ====================
        void UpdateMenuInput()
        {
            bool up = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
            bool down = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
            bool left = Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
            bool right = Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
            if (Input.GetKeyDown(KeyCode.Tab)) { menuRow = (menuRow + 1) % 3; TankAudio.Sfx("ui"); }
            if (up) { menuRow = (menuRow + 2) % 3; TankAudio.Sfx("ui"); }
            if (down) { menuRow = (menuRow + 1) % 3; TankAudio.Sfx("ui"); }
            if (left || right)
            {
                int d = right ? 1 : -1;
                if (menuRow == 0) CycleMenuMode(d);
                else if (menuRow == 1) CycleMenuLevel(d);
            }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
                StartRun();
        }

        void UpdateGameOverInput()
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
                RetryRun();
            if (Input.GetKeyDown(KeyCode.Escape)) BackToMenu();
        }

        void EnterGameOver()
        {
            phase = TankData.Phase.GameOver;
            gameOverT = 0f;
            paused = false;
            Time.timeScale = 1f;
            TankAudio.StopMusic();
            TankAudio.Sfx("gameOver");
            Banner(gameOverWinBase ? "banner_base_lost" : "banner_gameover", 1.6f);
            SaveHiScore();
        }

        public void SaveHiScore()
        {
            int run = Mathf.Max(score1, score2);
            if (run > hiScore)
            {
                hiScore = run;
                PlayerPrefs.SetInt("sv_hi", hiScore);
                PlayerPrefs.Save();
                newRecord = true;
            }
        }

        void StartStageClear()
        {
            phase = TankData.Phase.Clear;
            clearT = 0f;
            int bonus = 200 * (stage + 1) + (perfectStage ? 500 : 0);
            score1 += bonus;
            if (playerCount == 2) score2 += bonus;
            scorePopT0 = 0f;
            Banner("banner_clear", 1.5f);
            AddFlash(0.3f);
            Shake(0.12f, 0.3f);
            TankAudio.Sfx("stageClear");
            SaveHiScore();
            EmitRing(TankData.BaseX, TankData.BaseY, 26, 3.6f, new Color32[] { art.th.baseGold, art.th.baseLight, new Color32(0x9F, 0xF2, 0xFF, 255) }, 3.4f, 0.8f);
        }

        // ==================== 触控输入 ====================
        void PollTouch()
        {
            touchFire = false;
            if (!smallScreen && !touchDevice) { dpadActive = false; dpadFinger = -1; fireFinger = -1; return; }
            var lay = layout;
            dpadActive = false;
            bool fireHeld = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.touches[i];
                Vector2 vp = new Vector2(t.position.x / lay.u, (Screen.height - t.position.y) / lay.u);
                int id = t.fingerId;
                if (t.phase == TouchPhase.Began)
                {
                    if (dpadFinger < 0 && lay.showTouch && Vector2.Distance(vp, lay.dpad) <= lay.dpadR * 1.7f)
                    {
                        dpadFinger = id;
                    }
                    else if (fireFinger < 0 && lay.showTouch && Vector2.Distance(vp, lay.fire) <= lay.fireR * 1.5f)
                    {
                        fireFinger = id;
                    }
                }
                if (id == dpadFinger)
                {
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        dpadFinger = -1;
                    }
                    else
                    {
                        Vector2 d = vp - lay.dpad;
                        float len = d.magnitude;
                        float dead = lay.dpadR * 0.24f;
                        if (len > dead)
                        {
                            dpadActive = true;
                            if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) touchDir = d.x > 0 ? 1 : 3;
                            else touchDir = d.y > 0 ? 2 : 0;
                            Vector2 n = d / len;
                            dpadKnob = n * Mathf.Min(len, lay.dpadR * 0.58f);
                        }
                        else
                        {
                            dpadKnob = Vector2.zero;
                        }
                    }
                }
                if (id == fireFinger)
                {
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) fireFinger = -1;
                    else fireHeld = true;
                }
            }
            if (dpadFinger < 0) { dpadActive = false; dpadKnob = Vector2.zero; if (!KeyboardMoving()) touchDir = -1; }
            touchFire = fireHeld;
        }

        bool KeyboardMoving() { return false; }

        // ==================== 键盘输入 ====================
        struct PlayerInput { public int dir; public bool fire; }

        static bool KeyIn(KeyCode[] set, int dir)
        {
            return Input.GetKey(set[dir]);
        }
        static bool KeyDownIn(KeyCode[] set, int dir)
        {
            return Input.GetKeyDown(set[dir]);
        }
        static readonly KeyCode[] P1Arrows = { KeyCode.UpArrow, KeyCode.RightArrow, KeyCode.DownArrow, KeyCode.LeftArrow };
        static readonly KeyCode[] P1WASD = { KeyCode.W, KeyCode.D, KeyCode.S, KeyCode.A };
        static readonly KeyCode[] P2WASD = { KeyCode.W, KeyCode.D, KeyCode.S, KeyCode.A };

        int ReadDirFor(int pid)
        {
            // 方向顺序索引：0 上 1 右 2 下 3 左（对应 TankData.Dir）
            bool single = playerCount == 1;
            int found = -1;
            for (int d = 0; d < 4; d++)
            {
                bool down = pid == 0
                    ? (Input.GetKeyDown(P1Arrows[d]) || (single && Input.GetKeyDown(P1WASD[d])))
                    : Input.GetKeyDown(P2WASD[d]);
                if (down) lastKeyDir[pid] = d;
            }
            int ld = lastKeyDir[pid];
            if (ld >= 0)
            {
                bool held = pid == 0
                    ? (Input.GetKey(P1Arrows[ld]) || (single && Input.GetKey(P1WASD[ld])))
                    : Input.GetKey(P2WASD[ld]);
                if (held) found = ld;
            }
            if (found < 0)
            {
                for (int d = 0; d < 4; d++)
                {
                    bool held = pid == 0
                        ? (Input.GetKey(P1Arrows[d]) || (single && Input.GetKey(P1WASD[d])))
                        : Input.GetKey(P2WASD[d]);
                    if (held) { found = d; lastKeyDir[pid] = d; break; }
                }
            }
            if (found < 0) lastKeyDir[pid] = -1;
            return found;
        }

        PlayerInput ReadPlayerInput(int pid)
        {
            var inp = new PlayerInput { dir = -1, fire = false };
            bool canTouch = smallScreen || touchDevice;
            if (canTouch && pid == 0)
            {
                if (dpadActive && touchDir >= 0) inp.dir = touchDir;
                else if (touchDir >= 0 && dpadFinger >= 0) inp.dir = touchDir;
                inp.fire = touchFire;
            }
            int kd = ReadDirFor(pid);
            if (inp.dir < 0 && kd >= 0) inp.dir = kd;
            if (pid == 0)
            {
                if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.J)) inp.fire = true;
            }
            else
            {
                if (Input.GetKey(KeyCode.F) || Input.GetKey(KeyCode.RightShift)) inp.fire = true;
            }
            return inp;
        }

        // ==================== 玩家更新 ====================
        void UpdatePlayer(Tank t, PlayerInput inp, float dt)
        {
            if (t == null) return;
            if (!t.active)
            {
                if (t.dead && t.respawnTimer > 0f && lives[t.playerId] > 0)
                {
                    t.respawnTimer -= dt;
                    if (t.respawnTimer <= 0f) RespawnPlayer(t);
                }
                return;
            }
            if (t.hitFlash > 0f) t.hitFlash = Mathf.Max(0f, t.hitFlash - dt);
            if (t.invulnTime > 0f) t.invulnTime = Mathf.Max(0f, t.invulnTime - dt);
            if (t.shieldTime > 0f) t.shieldTime = Mathf.Max(0f, t.shieldTime - dt);
            if (t.fireTimer > 0f) t.fireTimer -= dt;

            bool onIce = TileAt(t.x, t.y) == TankData.TileType.Ice;
            bool moving = false;
            if (inp.dir >= 0)
            {
                t.dir = (TankData.Dir)inp.dir;
                moving = true;
                t.slide = 1f;
                MoveTank(t, t.dir, t.speed * dt, dt);
            }
            else if (onIce && t.slide > 0.06f)
            {
                t.slide -= dt * 2.1f;
                moving = true;
                MoveTank(t, t.dir, t.speed * Mathf.Max(0f, t.slide) * dt, dt);
            }
            else t.slide = 0f;

            if (moving) t.track += dt * 14f;
            if (inp.fire && t.fireTimer <= 0f) TryFire(t);
        }

        void RespawnPlayer(Tank t)
        {
            float sx = TankData.PlayerSpawns[t.playerId][0], sy = TankData.PlayerSpawns[t.playerId][1];
            if (TankBlocked(t, sx, sy)) { t.respawnTimer = 0.25f; return; }
            t.x = sx; t.y = sy; t.dir = TankData.Dir.Up; t.dead = false; t.active = true;
            t.invulnTime = 2.4f; t.shieldTime = 0f; t.slide = 0f; t.fireTimer = 0.2f;
            t.stars = runStars[t.playerId];
            EmitRing(t.x, t.y, 12, 1.8f, new Color32[] { art.th.baseLight, new Color32(0x9F, 0xF2, 0xFF, 255) }, 2.0f, 0.45f);
            TankAudio.Sfx("spawn");
        }

        void UpdatePlayerStars(Tank t)
        {
            runStars[t.playerId] = t.stars;
        }

        // ==================== 敌军出生 / AI ====================
        void UpdateEnemySpawn(float dt)
        {
            if (spawnedCount >= TotalEnemies) return;
            spawnTimer -= dt;
            if (spawnTimer > 0f) return;
            int aliveCount = 0;
            for (int i = 0; i < enemies.Count; i++) if (enemies[i] != null && !enemies[i].dead) aliveCount++;
            if (aliveCount >= TankData.MaxActiveEnemies) { spawnTimer = 0.25f; return; }
            for (int attempt = 0; attempt < 3; attempt++)
            {
                int ci = (spawnCursor + attempt) % TankData.EnemySpawns.Length;
                int cx = TankData.EnemySpawns[ci][0], cy = TankData.EnemySpawns[ci][1];
                float sx = cx + 0.5f, sy = cy + 0.5f;
                if (TankBlockedSpawn(sx, sy)) continue;
                var stat = TankData.StatOf(enemyQueue[spawnedCount]);
                var diff = TankData.Difficulties[Mathf.Clamp(difficulty, 0, 2)];
                float loopMul = 1f + Mathf.Min(0.26f, 0.055f * (stage / TankData.Stages.Length));
                float bsMul = 1f + Mathf.Min(0.14f, 0.028f * (stage / TankData.Stages.Length));
                var e = new Tank
                {
                    active = true, player = false, playerId = 2 + spawnedCount, kind = enemyQueue[spawnedCount],
                    x = sx, y = sy, dir = TankData.Dir.Down, spawning = true, spawnTimer = 1.0f,
                    hp = stat.hp, maxHp = stat.hp, speed = stat.speed * diff.enemySpeed * loopMul,
                    baseSpeed = stat.speed * diff.enemySpeed * loopMul,
                    fireCd = stat.fireCd * diff.fireCd, bulletSpeed = stat.bulletSpeed * diff.bulletSpeed * bsMul,
                    fireTimer = 0.6f + Random.value * 0.8f, thinkTimer = 0.35f + Random.value * 0.4f,
                    bonus = enemyBonus[spawnedCount], spawnPoint = ci, slide = 0f
                };
                enemies.Add(e);
                spawnedCount++;
                spawnCursor = (ci + 1) % TankData.EnemySpawns.Length;
                spawnTimer = diff.spawnGap * Random.Range(0.74f, 1.12f);
                TankAudio.Sfx("spawn");
                if (!finalWaveShown && spawnedCount >= TotalEnemies - 4)
                {
                    finalWaveShown = true;
                    Banner("banner_final", 1.35f);
                    TankAudio.Sfx("baseHit");
                }
                return;
            }
            spawnTimer = 0.4f;
        }

        void UpdateEnemies(float dt)
        {
            bool frozen = freezeTime > 0f;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e == null || e.dead) continue;
                if (e.hitFlash > 0f) e.hitFlash = Mathf.Max(0f, e.hitFlash - dt);
                if (e.spawning)
                {
                    e.spawnTimer -= dt;
                    if (e.spawnTimer <= 0f)
                    {
                        if (TankBlockedByTankOnly(e, e.x, e.y)) { e.spawnTimer = 0.25f; continue; }
                        e.spawning = false;
                        e.track = 0f;
                    }
                    continue;
                }
                if (frozen) { e.slide = 0f; continue; }
                if (e.fireTimer > 0f) e.fireTimer -= dt;
                e.thinkTimer -= dt;
                if (e.thinkTimer <= 0f) ChooseEnemyDir(e, false);

                // 尝试沿当前方向前进；被阻挡则重新决策
                bool onIce = TileAt(e.x, e.y) == TankData.TileType.Ice;
                float step = e.speed * dt;
                float before = e.x * 31f + e.y * 17f;
                MoveTank(e, e.dir, step, dt);
                float after = e.x * 31f + e.y * 17f;
                if (Mathf.Abs(after - before) < step * 0.2f)
                {
                    e.stuckTime += dt;
                    if (e.stuckTime > 0.1f) { ChooseEnemyDir(e, true); e.stuckTime = 0f; }
                }
                else e.stuckTime = 0f;
                if (onIce && e.thinkTimer > 0.9f) e.thinkTimer = 0.55f;
                e.track += dt * 13f;

                // 开火判断
                if (e.fireTimer <= 0f)
                {
                    bool aligned = EnemyAligned(e);
                    float chance = aligned ? 0.92f : 0.28f;
                    if (Random.value < chance)
                    {
                        if (TryFire(e)) { /* timer set in TryFire */ }
                        else e.fireTimer = Random.Range(0.2f, 0.45f);
                    }
                    else e.fireTimer = Random.Range(0.25f, 0.5f);
                }
            }
            // 清理阵亡敌军
            for (int i = enemies.Count - 1; i >= 0; i--)
                if (enemies[i] == null || enemies[i].dead) enemies.RemoveAt(i);
        }

        void ChooseEnemyDir(Tank e, bool stuck)
        {
            // 目标：基地或最近的玩家
            float tx = TankData.BaseX, ty = TankData.BaseY;
            var p = NearestPlayer(e.x, e.y);
            float targetPlayerProb = e.kind == TankData.TankKind.Fast ? 0.6f : e.kind == TankData.TankKind.Power ? 0.5f : 0.4f;
            if (p != null && Random.value < targetPlayerProb) { tx = p.x; ty = p.y; }
            else if (baseAlerted && Random.value < 0.35f && p != null) { tx = p.x; ty = p.y; }

            float bestScore = -9999f;
            TankData.Dir best = e.dir;
            bool any = false;
            float baseDist = Mathf.Abs(e.x - tx) + Mathf.Abs(e.y - ty);
            for (int d = 0; d < 4; d++)
            {
                var dir = (TankData.Dir)d;
                if (!CanMoveDir(e, dir)) continue;
                any = true;
                float nx = e.x + TankData.DirX[d] * 0.55f, ny = e.y + TankData.DirY[d] * 0.55f;
                // 目标距离使用曼哈顿 + 轻微欧氏混合，让 AI 既会追人也会绕墙
                float nd = Mathf.Abs(nx - tx) + Mathf.Abs(ny - ty);
                float score = (baseDist - nd) * 2.6f + Random.value * 1.6f;
                if ((int)dir == (int)TankData.Opposite(e.dir)) score -= stuck ? 0.4f : 1.1f;
                if ((int)dir == (int)e.dir) score += 0.55f;
                // 靠近玩家同轴时更愿意对齐
                if (p != null)
                {
                    bool colAlign = Mathf.Abs(nx - p.x) < 0.55f, rowAlign = Mathf.Abs(ny - p.y) < 0.55f;
                    if (colAlign || rowAlign) score += 0.5f;
                }
                if (e.bonus && Random.value < 0.25f) score += 0.6f;
                if (score > bestScore) { bestScore = score; best = dir; }
            }
            if (!any)
            {
                // 四周被堵：随机转头，等待下次重新决策
                best = (TankData.Dir)Random.Range(0, 4);
            }
            e.dir = best;
            e.thinkTimer = stuck ? Random.Range(0.25f, 0.5f) : Random.Range(0.55f, 1.35f);
        }

        bool CanMoveDir(Tank e, TankData.Dir d)
        {
            float nx = e.x + TankData.DirX[(int)d] * 0.42f, ny = e.y + TankData.DirY[(int)d] * 0.42f;
            float ox = e.x, oy = e.y;
            // 尝试对齐所在通道中心后再判断
            if (d == TankData.Dir.Up || d == TankData.Dir.Down)
            {
                float tx = Mathf.Floor(e.x) + 0.5f;
                nx = tx; ny = e.y + TankData.DirY[(int)d] * 0.42f;
                if (!TankBlocked(e, nx, ny)) return true;
                return !TankBlocked(e, e.x + TankData.DirX[(int)d] * 0.42f, e.y + TankData.DirY[(int)d] * 0.42f);
            }
            else
            {
                float ty = Mathf.Floor(e.y) + 0.5f;
                ny = ty; nx = e.x + TankData.DirX[(int)d] * 0.42f;
                if (!TankBlocked(e, nx, ny)) return true;
                return !TankBlocked(e, e.x + TankData.DirX[(int)d] * 0.42f, e.y + TankData.DirY[(int)d] * 0.42f);
            }
        }

        Tank NearestPlayer(float x, float y)
        {
            Tank best = null; float bd = 999f;
            for (int i = 0; i < playerCount; i++)
            {
                var p = players[i];
                if (p == null || !p.active || p.dead) continue;
                float d = Mathf.Abs(p.x - x) + Mathf.Abs(p.y - y);
                if (d < bd) { bd = d; best = p; }
            }
            return best;
        }

        bool EnemyAligned(Tank e)
        {
            float tol = 0.42f;
            for (int i = 0; i < playerCount; i++)
            {
                var p = players[i];
                if (p == null || !p.active || p.dead) continue;
                if (Mathf.Abs(p.x - e.x) < tol || Mathf.Abs(p.y - e.y) < tol) return true;
            }
            // 与基地或砖墙同轴：有概率朝基地开火
            if (Mathf.Abs(e.x - TankData.BaseX) < tol || Mathf.Abs(e.y - TankData.BaseY) < tol) return true;
            // 前方 1.2 格内是砖块也开火
            float fx = e.x + TankData.DirX[(int)e.dir] * 0.9f, fy = e.y + TankData.DirY[(int)e.dir] * 0.9f;
            if (TileAt(fx, fy) == TankData.TileType.Brick) return true;
            return false;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>比赛主控：菜单状态、发车、玩家 / AI 更新、追尾相机、道具拾取、音频与结算。</summary>
    public class GameManager : MonoBehaviour
    {
        public enum Phase { Menu, Countdown, Racing, Finished }

        public Phase phase = Phase.Menu;
        public bool paused;
        public InputManager input;
        public TrackBuilder trackBuilder;
        public Transform trackRoot;
        public readonly List<Kart> karts = new List<Kart>();
        public Kart player;
        public Camera cam;

        public int trackIndex = 0;
        public int mode = 0;          // 0 Quick Race / 1 Time Attack / 2 Grand Prix
        public int difficulty = 1;    // 0 Rookie / 1 Standard / 2 Ace
        public int selectedChar = 0;
        public int TotalLaps => mode == 2 ? 2 : 3;
        public float countdown;
        public float raceTime;
        public int playerRank = 1;
        public string bannerText = "";
        public string bannerKey = "";
        public float bannerTime;
        public float bannerDur;
        public string[] results;
        public class ResultRow { public int rank; public int driver; public bool player; public float time; }
        public ResultRow[] resultRows;
        public float bestLap;
        public bool gyroOn => input != null && input.smallScreen && input.gyroActive;

        /// <summary>拾取 / 里程碑时从车身上方飘起的中文反馈文字（世界坐标投影到 HUD）。</summary>
        public class FloatText { public Vector3 world; public string key; public float t; public float dur; }
        public readonly List<FloatText> floatTexts = new List<FloatText>();

        private HudUI hud;
        private int lastBeep = 99;
        private float hitCooldown;
        private float lapStart;
        private float camFov = 60f;
        private Light sunLight;
        private LobbyScene lobby;
        private bool snapCam = true;
        private bool prevDrifting;
        private float prevTier;
        private float prevBoost;
        // 手感层：命中顿帧 / 屏幕震动 / FOV 冲刺脉冲 / 环境浮尘
        private float hitStop, shakeTime, shakeDur, shakeAmp, fovKick;
        private bool energyWasFull;
        private ParticleSystem motes;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            SetupCameraAndLight();
            BuildMotes();
            AudioHooks.Init(gameObject);
            input = gameObject.AddComponent<InputManager>();
            hud = gameObject.AddComponent<HudUI>();
            RebuildTrack();
            SpawnKarts();
            lobby = new GameObject("LobbyScene").AddComponent<LobbyScene>();
            lobby.Build();
            lobby.RefreshActor(selectedChar);
            EnterMenuStage();
            AudioHooks.PlaySong("menu");
        }

        private void EnterMenuStage()
        {
            if (trackRoot != null) trackRoot.gameObject.SetActive(false);
            SetMotes(false, Color.white);
            SetKartsVisible(false);
            if (lobby != null) { lobby.Show(true); lobby.RefreshActor(selectedChar); }
            ApplyLobbyEnv();
        }

        private void SetKartsVisible(bool on)
        {
            bool timeAttack = mode == 1;
            for (int i = 0; i < karts.Count; i++)
            {
                var k = karts[i];
                if (k == null) continue;
                bool active = !(timeAttack && i > 0);
                k.gameObject.SetActive(on && active);
            }
        }

        private void ApplyLobbyEnv()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.6f, 0.74f, 0.88f);
            RenderSettings.fogStartDistance = 18f;
            RenderSettings.fogEndDistance = 82f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.56f, 0.58f, 0.68f);
            Shader.SetGlobalColor("_M80Ambient", RenderSettings.ambientLight);
            if (cam != null)
            {
                cam.backgroundColor = new Color(0.46f, 0.68f, 0.88f);
                cam.farClipPlane = 260f;
            }
            if (sunLight == null) sunLight = FindLight();
            if (sunLight != null)
            {
                sunLight.intensity = 0.8f;
                sunLight.color = new Color(1f, 0.95f, 0.88f);
                sunLight.transform.rotation = Quaternion.Euler(42f, -32f, 0f);
            }
        }

        private void SetupCameraAndLight()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = GameData.Tracks[0].sky;
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 430f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 80f;
            RenderSettings.fogEndDistance = 330f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.6f, 0.72f);
            Shader.SetGlobalColor("_M80Ambient", RenderSettings.ambientLight);
            if (FindLight() == null)
            {
                var lg = new GameObject("Sun");
                lg.transform.position = new Vector3(0f, 30f, 0f);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Directional; l.intensity = 0.8f; l.color = new Color(1f, 0.95f, 0.88f);
                lg.transform.rotation = Quaternion.Euler(44f, -32f, 0f);
            }
            sunLight = FindLight();
        }

        private static Light FindLight()
        {
            foreach (var l in FindObjectsOfType<Light>()) return l;
            return null;
        }

        // ==================== 环境浮尘（调色板重心的微光尘粒） ====================
        private void BuildMotes()
        {
            if (cam == null) return;
            var go = new GameObject("AmbientMotes");
            go.transform.SetParent(cam.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.2f, 7.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.22f);
            main.startColor = new Color(1f, 0.9f, 0.7f, 0.5f);
            main.maxParticles = 70;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.012f;
            var em = ps.emission; em.enabled = true; em.rateOverTime = 9f;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(26f, 9f, 22f); sh.position = new Vector3(0f, 1.6f, 12f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.22f), new GradientAlphaKey(1f, 0.72f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.22f; noise.frequency = 0.24f; noise.scrollSpeed = 0.14f;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader);
            mat.mainTexture = Resources.Load<Texture2D>("UI/glow_dot");
            rend.material = mat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            motes = ps;
            go.SetActive(false);
        }

        private void SetMotes(bool on, Color tint)
        {
            if (motes == null) return;
            motes.gameObject.SetActive(on);
            if (!on) { motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); return; }
            var main = motes.main;
            main.startColor = new Color(tint.r, tint.g, tint.b, 0.55f);
            motes.Clear(true);
            motes.Play(true);
        }

        // ==================== 手感 API ====================
        public void Shake(float amp, float dur)
        {
            if (amp >= shakeAmp * Mathf.Clamp01(shakeTime / Mathf.Max(0.01f, shakeDur)))
            {
                shakeAmp = amp; shakeDur = dur; shakeTime = dur;
            }
        }

        public void SpawnFloat(Vector3 world, string key, float dur = 0.85f)
        {
            if (floatTexts.Count >= 12) floatTexts.RemoveAt(0);
            floatTexts.Add(new FloatText { world = world, key = key, t = 0f, dur = dur });
        }

        public void TogglePause()
        {
            if (phase != Phase.Racing && phase != Phase.Countdown) return;
            paused = !paused;
            AudioHooks.Sfx("ui");
            if (paused)
            {
                Time.timeScale = 0f;
                AudioHooks.SetDucked(true);
            }
            else
            {
                Time.timeScale = hitStop > 0f ? 0.08f : 1f;
                AudioHooks.SetDucked(false);
            }
        }

        private void ApplyTheme(GameData.TrackDef def)
        {
            Color horizon = Color.Lerp(def.skyGround, def.skyTint, 0.72f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 78f;
            RenderSettings.fogEndDistance = 330f;
            RenderSettings.fogColor = Color.Lerp(def.skyGround, horizon, 0.88f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(new Color(0.74f, 0.72f, 0.84f), def.skyTint, 0.32f) * 0.9f;
            Shader.SetGlobalColor("_M80Ambient", RenderSettings.ambientLight);
            if (cam != null) { cam.backgroundColor = Color.Lerp(def.sky, def.skyTint, 0.22f); cam.farClipPlane = 430f; }
            if (sunLight == null) sunLight = FindLight();
            if (sunLight != null)
            {
                float exp = Mathf.Clamp(def.exposure, 0.9f, 1.3f);
                bool cold = def.id == "aurora";
                sunLight.intensity = (cold ? 0.62f : 0.8f) * exp;
                sunLight.color = cold ? new Color(0.82f, 0.92f, 1f) : Color.Lerp(new Color(1f, 0.96f, 0.9f), def.cloudColor, 0.28f);
                sunLight.transform.rotation = Quaternion.Euler(cold ? 40f : 46f, -34f + trackIndex * 26f, 0f);
            }
        }

        private void LateUpdate()
        {
            if (cam == null) return;
            if (trackBuilder != null && trackBuilder.skyDome != null)
                trackBuilder.skyDome.position = cam.transform.position;
            // 被超车的 AI 卡丁车贴近镜头时缩小，避免大头挡镜头
            for (int i = 0; i < karts.Count; i++)
            {
                var k = karts[i];
                if (k == null || k == player || !k.gameObject.activeSelf) continue;
                float d = Vector3.Distance(cam.transform.position, k.transform.position);
                k.cameraScale = d >= 8.8f ? 1f : Mathf.Lerp(0.18f, 1f, Mathf.Clamp01((d - 3.2f) / 5.6f));
            }
        }

        public void RebuildTrack()
        {
            if (trackRoot != null) Destroy(trackRoot.gameObject);
            var def = GameData.Tracks[Mathf.Clamp(trackIndex, 0, GameData.Tracks.Length - 1)];
            var rootGo = new GameObject("Track_" + def.name);
            trackRoot = rootGo.transform;
            trackBuilder = rootGo.AddComponent<TrackBuilder>();
            trackBuilder.Build(def, trackRoot);
            if (phase == Phase.Menu)
            {
                trackRoot.gameObject.SetActive(false);
                ApplyTheme(def);
                ApplyLobbyEnv();
            }
            else
            {
                ApplyTheme(def);
            }
            snapCam = true;
            AudioHooks.PlaySong(phase == Phase.Menu ? "menu" : def.id);
        }

        public void SpawnKarts()
        {
            foreach (var k in karts) if (k != null) Destroy(k.gameObject);
            karts.Clear();
            bool timeAttack = mode == 1;
            for (int i = 0; i < 6; i++)
            {
                var go = new GameObject("Kart_" + i);
                var k = go.AddComponent<Kart>();
                int modelIndex = (i == 0) ? selectedChar : i;
                k.Setup(this, trackBuilder, modelIndex, i == 0);
                k.gameObject.SetActive(!(timeAttack && i > 0));
                k.skill = (i == 0) ? 1f : GameData.Difficulty.Skill[difficulty] * (0.975f + (i % 3) * 0.015f);
                karts.Add(k);
                if (i == 0) player = k;
            }
            PlaceOnGrid();
            if (phase == Phase.Menu) SetKartsVisible(false);
        }

        private void PlaceOnGrid()
        {
            int slot = 0;
            for (int i = 1; i < karts.Count; i++) karts[i].ResetToGrid(slot++, TotalLaps);
            player.ResetToGrid(5, TotalLaps);
            playerRank = mode == 1 ? 1 : 6;
        }

        public void CycleTrack(int dir = 1)
        {
            AudioHooks.Sfx("ui");
            trackIndex = (trackIndex + dir + GameData.Tracks.Length) % GameData.Tracks.Length;
            RebuildTrack();
            SpawnKarts();
            camFov = 60f;
        }

        public void CycleMode(int dir = 1)
        {
            AudioHooks.Sfx("ui");
            mode = (mode + dir + 3) % 3;
            SpawnKarts();
        }

        public void CycleDifficulty(int dir = 1)
        {
            AudioHooks.Sfx("ui");
            difficulty = (difficulty + dir + 3) % 3;
        }

        public void CycleCharacter(int dir = 1)
        {
            AudioHooks.Sfx("ui");
            selectedChar = (selectedChar + dir + GameData.KartNames.Length) % GameData.KartNames.Length;
            SpawnKarts();
            if (lobby != null) lobby.RefreshActor(selectedChar);
        }

        public void BackToMenu()
        {
            AudioHooks.Sfx("ui");
            paused = false; hitStop = 0f; Time.timeScale = 1f; AudioHooks.SetDucked(false);
            fovKick = 0f; energyWasFull = false; floatTexts.Clear();
            phase = Phase.Menu;
            results = null; resultRows = null;
            countdown = 0f; hitCooldown = 0f;
            bannerText = ""; bannerKey = ""; bannerTime = 0f; bannerDur = 0f;
            if (hud != null) hud.Transition();
            PlaceOnGrid();
            camFov = 62f;
            snapCam = true;
            EnterMenuStage();
            AudioHooks.PlaySong("menu");
        }

        public void StartRace()
        {
            paused = false; hitStop = 0f; Time.timeScale = 1f; AudioHooks.SetDucked(false);
            fovKick = 0f; energyWasFull = false; floatTexts.Clear(); bannerDur = 0f;
            if (hud != null) hud.Transition();
            var def = GameData.Tracks[Mathf.Clamp(trackIndex, 0, GameData.Tracks.Length - 1)];
            AudioHooks.Sfx("ui");
            AudioHooks.PlaySong(def.id);
            if (lobby != null) lobby.Show(false);
            if (trackRoot != null) trackRoot.gameObject.SetActive(true);
            SetKartsVisible(true);
            ApplyTheme(def);
            SetMotes(true, Color.Lerp(def.accent, def.accent2, 0.5f));
            if (trackBuilder != null) trackBuilder.ResetCoins();
            PlaceOnGrid();
            countdown = 3.25f;
            raceTime = 0f; lapStart = 0f; bestLap = 0f; hitCooldown = 0f;
            lastBeep = 99; bannerText = ""; bannerKey = ""; bannerTime = 0f; bannerDur = 0f; results = null; resultRows = null;
            prevDrifting = false; prevTier = 0f; prevBoost = 0f;
            phase = Phase.Countdown;
        }

        private void ShowBanner(string text, string key, float time)
        {
            bannerText = text; bannerKey = key ?? ""; bannerTime = time; bannerDur = time;
        }

        private void Update()
        {
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            AudioHooks.UpdateDuck(udt);
            if (hitStop > 0f)
            {
                hitStop -= udt;
                if (hitStop <= 0f && !paused) Time.timeScale = 1f;
            }
            if (Input.anyKeyDown || Input.GetMouseButtonDown(0)) AudioHooks.Nudge();
            if ((phase == Phase.Racing || phase == Phase.Countdown) &&
                (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)))
            {
                TogglePause();
            }
            if (paused)
            {
                // 暂停：游戏时间冻结，仅用未缩放时间推进音频闪避与暂停面板
                float pSpd = player != null ? player.speed / GameData.MaxSpeed : 0f;
                bool pBoost = player != null && player.boostTime > 0f;
                bool pDrift = player != null && player.drifting;
                float pTier = player != null ? player.driftTier : 0f;
                AudioHooks.Tick(udt, pSpd, pBoost, pDrift, pTier, phase == Phase.Menu || phase == Phase.Countdown);
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (bannerTime > 0f)
            {
                bannerTime -= dt;
                if (bannerTime <= 0f) { bannerText = ""; bannerKey = ""; bannerDur = 0f; bannerTime = 0f; }
            }

            bool silentAudio = phase == Phase.Menu || phase == Phase.Countdown;
            AudioHooks.Tick(dt,
                player != null ? player.speed / GameData.MaxSpeed : 0f,
                player != null && player.boostTime > 0f,
                player != null && player.drifting,
                player != null ? player.driftTier : 0f,
                silentAudio);

            if (phase == Phase.Menu)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) StartRace();
                if (Input.GetKeyDown(KeyCode.Tab)) CycleTrack();
                if (Input.GetKeyDown(KeyCode.Alpha1)) { trackIndex = 0; RebuildTrack(); SpawnKarts(); if (lobby != null) lobby.RefreshActor(selectedChar); }
                if (Input.GetKeyDown(KeyCode.Alpha2)) { trackIndex = 1; RebuildTrack(); SpawnKarts(); if (lobby != null) lobby.RefreshActor(selectedChar); }
                if (Input.GetKeyDown(KeyCode.Alpha3)) { trackIndex = 2; RebuildTrack(); SpawnKarts(); if (lobby != null) lobby.RefreshActor(selectedChar); }
                if (Input.GetKeyDown(KeyCode.Alpha4)) { trackIndex = 3; RebuildTrack(); SpawnKarts(); if (lobby != null) lobby.RefreshActor(selectedChar); }
                if (lobby != null) lobby.UpdateCamera(cam, dt);
                UpdateRank();
                return;
            }

            if (phase == Phase.Finished)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) StartRace();
                if (Input.GetKeyDown(KeyCode.Escape)) BackToMenu();
                player.Tick(dt, 0f, 0.35f, false, false, false, false, 1f);
                foreach (var k in karts) if (k != player) k.Tick(dt, 0f, 0.3f, false, false, false, false, k.skill);
                UpdateCamera(dt, false);
                return;
            }

            if (phase == Phase.Countdown)
            {
                countdown -= dt;
                int n = Mathf.CeilToInt(countdown);
                if (n != lastBeep) { lastBeep = n; if (n > 0) AudioHooks.Sfx("count"); }
                if (countdown <= 0f)
                {
                    phase = Phase.Racing; raceTime = 0f; lapStart = 0f;
                    AudioHooks.Sfx("go");
                    if (hud != null) hud.Flash(0.4f);
                    player.Pop(0.2f);
                    player.Burst(22, new Color(1f, 0.88f, 0.42f), new Color(0.5f, 0.92f, 1f));
                    if (input.throttle > 0.1f)
                    {
                        float dur = (selectedChar == 0) ? 1.2f : 0.85f;
                        player.StartBoost(dur, 1.22f);
                        player.speed = GameData.MaxSpeed * 0.5f;
                        ShowBanner("PERFECT START", "perfect", 1.6f);
                        AudioHooks.Sfx("perfect");
                        Shake(0.08f, 0.2f);
                        fovKick = Mathf.Max(fovKick, 5f);
                        player.Pop(0.28f);
                        player.Burst(16, new Color(1f, 0.95f, 0.6f), new Color(1f, 0.55f, 0.8f));
                        prevBoost = player.boostTime;
                    }
                    foreach (var k in karts) if (k != player) k.speed = GameData.MaxSpeed * 0.34f * k.skill;
                }
                UpdateCamera(dt, true);
                return;
            }

            // Racing
            raceTime += dt;
            hitCooldown = Mathf.Max(0f, hitCooldown - dt);
            player.Tick(dt, input.steer, input.throttle, input.brake, input.driftHeld, input.nitroPressed, input.resetPressed, 1f);
            if (player.drifting && !prevDrifting) AudioHooks.Sfx("drift");
            if (player.driftTier > prevTier + 0.5f) AudioHooks.Sfx(player.driftTier >= 2f ? "tier2" : "tier1");
            if (player.boostTime > prevBoost + 0.2f) AudioHooks.Sfx(player.boostPower > 1.3f ? "nitro" : "boost");
            prevDrifting = player.drifting; prevTier = player.driftTier; prevBoost = player.boostTime;
            UpdateAI(dt);
            UpdatePickups();
            for (int i = floatTexts.Count - 1; i >= 0; i--)
            {
                floatTexts[i].t += dt;
                if (floatTexts[i].t >= floatTexts[i].dur) floatTexts.RemoveAt(i);
            }
            bool full = player.energy >= 100f && !player.finished;
            if (full && !energyWasFull)
            {
                AudioHooks.Sfx("nitrofull");
                player.Pop(0.14f);
                player.Burst(12, new Color(1f, 0.88f, 0.42f), new Color(0.45f, 0.92f, 1f));
                if (hud != null) hud.PulseNitro();
            }
            energyWasFull = full;
            UpdateCollisions(dt);
            CheckLaps(player);
            foreach (var k in karts) if (k != player && k.gameObject.activeSelf) CheckLaps(k);
            UpdateCamera(dt, false);
            UpdateRank();
        }

        private void UpdatePickups()
        {
            if (trackBuilder == null) return;
            for (int i = 0; i < karts.Count; i++)
            {
                var k = karts[i];
                if (k == null || !k.gameObject.activeSelf) continue;
                int pad = trackBuilder.PadIndexAt(k.s, k.x);
                if (pad >= 0 && pad != k.lastPad && !k.finished)
                {
                    k.StartBoost(1.05f, 1.24f);
                    k.Pop(0.2f);
                    k.Burst(8, new Color(1f, 0.9f, 0.42f), new Color(0.42f, 0.9f, 1f));
                    if (k == player)
                    {
                        AudioHooks.Sfx("pad");
                        Shake(0.05f, 0.16f);
                        fovKick = Mathf.Max(fovKick, 3.5f);
                        SpawnFloat(k.transform.position + Vector3.up * 2.7f, "pop_boost", 0.85f);
                    }
                }
                k.lastPad = pad;
            }
            int got = trackBuilder.CollectCoins(player.s, player.x);
            if (got > 0)
            {
                player.energy = Mathf.Min(100f, player.energy + 4f * got);
                player.coinCount += got;
                player.Pop(0.16f);
                player.Burst(Mathf.Min(16, 4 + got * 5), new Color(1f, 0.88f, 0.42f), new Color(1f, 0.6f, 0.78f));
                SpawnFloat(player.transform.position + Vector3.up * 2.5f, "pop_energy", 0.8f);
                AudioHooks.Sfx("coin");
            }
        }

        private void UpdateAI(float dt)
        {
            foreach (var ai in karts)
            {
                if (ai == player || !ai.gameObject.activeSelf) continue;
                float target = Mathf.Clamp(trackBuilder.AvgCurveAhead(ai.s, 26f) * 0.3f, -0.55f, 0.55f) + Mathf.Sin(Time.time * 0.6f + ai.aiWobble) * 0.08f;
                foreach (var other in karts)
                {
                    if (other == ai || !other.gameObject.activeSelf) continue;
                    float dz = other.s - ai.s;
                    if (Mathf.Abs(dz) < 6f && Mathf.Abs(other.x - ai.x) < 0.32f)
                        target += (Mathf.Sign(ai.x - other.x) == 0 ? 1f : Mathf.Sign(ai.x - other.x)) * (dz > 0 ? 0.24f : 0.12f);
                }
                ai.laneTarget = Mathf.MoveTowards(ai.laneTarget, Mathf.Clamp(target, -0.82f, 0.82f), dt * 1.6f);
                float steer = Mathf.Clamp((ai.laneTarget - ai.x) * 4.2f, -1f, 1f);
                float factor = ai.skill;
                float lead = player.s - ai.s;
                if (lead > 60f) factor *= 1f + Mathf.Min(0.055f, lead / 1100f);
                else if (lead < -80f) factor *= Mathf.Max(0.94f, 1f + (lead + 80f) / 1400f);
                ai.Tick(dt, steer, 1f, false, false, false, false, factor);
            }
        }

        private void UpdateCollisions(float dt)
        {
            if (raceTime < 2f || hitCooldown > 0f || player.finished) return;
            foreach (var ai in karts)
            {
                if (ai == player || !ai.gameObject.activeSelf) continue;
                if (Mathf.Abs(ai.s - player.s) < 2.4f && Mathf.Abs(ai.x - player.x) < 0.24f)
                {
                    float dir = player.x >= ai.x ? 1f : -1f;
                    player.x = Mathf.Clamp(player.x + dir * 0.16f, -1.4f, 1.4f);
                    ai.x = Mathf.Clamp(ai.x - dir * 0.12f, -0.86f, 0.86f);
                    bool nitro = player.boostTime > 0f && player.boostPower > 1.3f;
                    player.speed *= nitro ? 0.96f : 0.88f;
                    ai.speed *= 0.9f;
                    hitCooldown = 0.5f;
                    ShowBanner("HIT!", "hit", 0.7f);
                    AudioHooks.Sfx("hit");
                    Shake(0.22f, 0.32f);
                    hitStop = 0.065f;
                    Time.timeScale = 0.08f;
                    player.Pop(0.1f);
                    player.Burst(6, new Color(1f, 0.55f, 0.6f), new Color(1f, 0.92f, 0.6f));
                    break;
                }
            }
        }

        private void CheckLaps(Kart k)
        {
            if (k.finished) return;
            while (k.s >= k.nextLapMark)
            {
                if (k.lap >= TotalLaps)
                {
                    k.finished = true;
                    k.finishTime = raceTime;
                    if (k == player) FinishRace();
                    break;
                }
                k.lap++;
                k.nextLapMark += trackBuilder.Length;
                if (k == player)
                {
                    float lapTime = raceTime - lapStart; lapStart = raceTime;
                    if (bestLap <= 0f || lapTime < bestLap) bestLap = lapTime;
                    bool final = k.lap >= TotalLaps;
                    ShowBanner(final ? "FINAL LAP" : "LAP " + k.lap, final ? "final_lap" : "lap_" + k.lap, 1.7f);
                    AudioHooks.Sfx(final ? "final" : "lap");
                    if (hud != null) hud.Flash(final ? 0.3f : 0.16f);
                    if (final) { player.Pop(0.24f); player.Burst(18, new Color(1f, 0.86f, 0.4f), new Color(0.5f, 0.92f, 1f)); Shake(0.08f, 0.22f); }
                }
            }
        }

        private void FinishRace()
        {
            phase = Phase.Finished;
            var order = new List<Kart>(karts.FindAll(x => x.gameObject.activeSelf));
            order.Sort((a, b) =>
            {
                if (a.finished && b.finished) return a.finishTime.CompareTo(b.finishTime);
                if (a.finished) return -1;
                if (b.finished) return 1;
                return b.s.CompareTo(a.s);
            });
            results = new string[order.Count];
            resultRows = new ResultRow[order.Count];
            for (int i = 0; i < order.Count; i++)
            {
                var k = order[i];
                float t = k.finished ? k.finishTime : raceTime + Mathf.Max(0.4f, (TotalLaps * trackBuilder.Length - k.s) / (GameData.MaxSpeed * 0.85f));
                if (k == player) playerRank = i + 1;
                results[i] = (i + 1) + "   " + k.driverName + (k == player ? "  (YOU)" : "") + "    " + FormatTime(t);
                resultRows[i] = new ResultRow { rank = i + 1, driver = k.id % GameData.KartNames.Length, player = k == player, time = t };
            }
            ShowBanner("FINISH", "finish", 2.2f);
            AudioHooks.Sfx("finish");
            if (hud != null) hud.Flash(0.45f);
            player.Pop(0.3f);
            player.Burst(42, new Color(1f, 0.86f, 0.4f), new Color(1f, 0.55f, 0.8f));
            player.Burst(20, new Color(0.5f, 0.92f, 1f), new Color(0.55f, 1f, 0.8f));
            Shake(0.18f, 0.35f);
            floatTexts.Clear();
        }

        private void UpdateRank()
        {
            if (mode == 1) { playerRank = 1; return; }
            int ahead = 0;
            foreach (var k in karts)
            {
                if (k == player || !k.gameObject.activeSelf) continue;
                if (k.finished || (!player.finished && k.s > player.s)) ahead++;
            }
            playerRank = ahead + 1;
        }

        private void UpdateCamera(float dt, bool intro)
        {
            if (player == null || trackBuilder == null || cam == null) return;
            fovKick = Mathf.MoveTowards(fovKick, 0f, dt * 16f);
            float spd = Mathf.Clamp01(player.speed / GameData.MaxSpeed);
            // 相机抬高并后拉：被超越的 AI 车手只会从画面下方经过，不会挡住镜头
            float back = intro ? 9.2f : 7.25f + spd * 0.52f + (player.boostTime > 0f ? 0.45f : 0f);
            float height = intro ? 4.6f : 3.95f + spd * 0.2f;
            // 追尾方向 = 当前切线 与 前方切线 的混合：入弯前相机提前转向，卡丁车始终留在画面中央
            Vector3 fwd = trackBuilder.TangentAt(player.s);
            Vector3 aheadDir = trackBuilder.TangentAt(player.s + 15f);
            Vector3 dir = Vector3.Slerp(fwd, aheadDir, 0.55f);
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) dir = fwd;
            dir.Normalize();
            if (intro)
            {
                float orbit = Mathf.Sin(Time.time * 0.4f) * 24f;
                dir = Quaternion.Euler(0f, orbit, 0f) * dir;
            }
            Vector3 anchor = trackBuilder.PosAt(player.s, player.x * 0.82f, 0f);
            Vector3 wantPos = anchor - dir * back + Vector3.up * height;
            // 菜单 / 倒计时镜头把卡丁车放在画面右侧，左侧留给菜单面板
            Vector3 camRight = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 lookAt = intro ? anchor + Vector3.up * 0.85f - camRight * 2.7f : anchor + dir * 10f + Vector3.up * 1.0f;
            float kp = 1f - Mathf.Exp(-dt * (intro ? 3.2f : 15f));
            Vector3 nextPos = Vector3.Lerp(cam.transform.position, wantPos, kp);
            Vector3 toLook = lookAt - nextPos;
            if (toLook.sqrMagnitude < 0.01f) toLook = dir;
            Quaternion wantRot = Quaternion.LookRotation(toLook.normalized, Vector3.up);
            float curve = trackBuilder.CurveAt(player.s + 8f);
            float roll = intro ? 0f : Mathf.Clamp(-input.steer * 2.0f - curve * 1.8f - (player.drifting ? player.driftDir * 2.0f : 0f), -6f, 6f);
            wantRot *= Quaternion.Euler(0f, 0f, roll);
            float wantFov = (intro ? 62f : (player.boostTime > 0f ? 70f : 60f + spd * 3f)) + fovKick;
            // 屏幕震动：碰撞 / 落地 / 冲线时的衰减抖动（仅作用于相机，不污染逻辑）
            Vector3 shakeOff = Vector3.zero;
            float shakeRoll = 0f;
            if (shakeTime > 0f && !intro)
            {
                shakeTime = Mathf.Max(0f, shakeTime - dt);
                float k = Mathf.Clamp01(shakeTime / Mathf.Max(0.01f, shakeDur));
                float amp = shakeAmp * k * k;
                float tt = Time.time * 34f;
                shakeOff = new Vector3(Mathf.PerlinNoise(tt, 0.37f) - 0.5f, Mathf.PerlinNoise(1.71f, tt) - 0.5f, 0f) * (amp * 2.2f);
                shakeRoll = (Mathf.PerlinNoise(3.1f, tt * 0.9f) - 0.5f) * amp * 14f;
            }
            if (snapCam)
            {
                // 切换赛道 / 回到菜单时镜头直接就位，避免从上一张地图“飞”过来穿过布景
                snapCam = false;
                cam.transform.position = wantPos;
                cam.transform.rotation = wantRot;
                camFov = wantFov;
                cam.fieldOfView = camFov;
                return;
            }
            Vector3 shakenPos = nextPos + camRight * shakeOff.x + Vector3.up * shakeOff.y;
            cam.transform.position = shakenPos;
            Quaternion shakenRot = wantRot * Quaternion.Euler(0f, 0f, shakeRoll);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, shakenRot, 1f - Mathf.Exp(-dt * (intro ? 3.2f : 8.5f)));
            camFov = Mathf.Lerp(camFov, wantFov, 1f - Mathf.Exp(-dt * 4f));
            cam.fieldOfView = camFov;
        }

        public static string FormatTime(float t)
        {
            if (t < 0f) t = 0f;
            int m = (int)(t / 60f);
            float s = t - m * 60f;
            return m.ToString("00") + ":" + s.ToString("00.00");
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>比赛主控：菜单状态、发车、玩家 / AI 更新、相机、结算。</summary>
    public class GameManager : MonoBehaviour
    {
        public enum Phase { Menu, Countdown, Racing, Finished }

        public Phase phase = Phase.Menu;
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
        public float bannerTime;
        public string[] results;
        public float bestLap;
        public bool gyroOn => input != null && input.smallScreen && input.gyroActive;

        private int lastBeep = 99;
        private float hitCooldown;
        private float lapStart;
        private float camFov = 60f;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            SetupCameraAndLight();
            input = gameObject.AddComponent<InputManager>();
            gameObject.AddComponent<HudUI>();
            RebuildTrack();
            SpawnKarts();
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
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 420f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 280f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.6f, 0.72f);
            if (FindLight() == null)
            {
                var lg = new GameObject("Sun");
                var l = lg.AddComponent<Light>();
                l.type = LightType.Directional; l.intensity = 1.15f; l.color = new Color(1f, 0.95f, 0.88f);
                lg.transform.rotation = Quaternion.Euler(42f, -28f, 0f);
            }
        }

        private static Light FindLight()
        {
            foreach (var l in FindObjectsOfType<Light>()) return l;
            return null;
        }

        public void RebuildTrack()
        {
            if (trackRoot != null) Destroy(trackRoot.gameObject);
            var def = GameData.Tracks[Mathf.Clamp(trackIndex, 0, GameData.Tracks.Length - 1)];
            var rootGo = new GameObject("Track_" + def.name);
            trackRoot = rootGo.transform;
            trackBuilder = rootGo.AddComponent<TrackBuilder>();
            trackBuilder.Build(def, trackRoot);
            RenderSettings.fogColor = def.sky;
            if (cam != null) cam.backgroundColor = def.sky;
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
            trackIndex = (trackIndex + dir + GameData.Tracks.Length) % GameData.Tracks.Length;
            RebuildTrack();
            SpawnKarts();
            camFov = 60f;
        }

        public void CycleMode()
        {
            mode = (mode + 1) % 3;
            SpawnKarts();
        }

        public void CycleDifficulty() { difficulty = (difficulty + 1) % 3; }

        public void CycleCharacter()
        {
            selectedChar = (selectedChar + 1) % GameData.KartNames.Length;
            SpawnKarts();
        }

        public void BackToMenu()
        {
            phase = Phase.Menu;
            results = null;
            bannerText = ""; bannerTime = 0f;
            PlaceOnGrid();
            camFov = 62f;
        }

        public void StartRace()
        {
            PlaceOnGrid();
            countdown = 3.25f;
            raceTime = 0f; lapStart = 0f; bestLap = 0f; hitCooldown = 0f;
            lastBeep = 99; bannerText = ""; bannerTime = 0f; results = null;
            phase = Phase.Countdown;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (bannerTime > 0f) { bannerTime -= dt; if (bannerTime <= 0f) bannerText = ""; }

            if (phase == Phase.Menu)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) StartRace();
                if (Input.GetKeyDown(KeyCode.Tab)) CycleTrack();
                if (Input.GetKeyDown(KeyCode.Alpha1)) { trackIndex = 0; RebuildTrack(); SpawnKarts(); }
                if (Input.GetKeyDown(KeyCode.Alpha2)) { trackIndex = 1; RebuildTrack(); SpawnKarts(); }
                if (Input.GetKeyDown(KeyCode.Alpha3)) { trackIndex = 2; RebuildTrack(); SpawnKarts(); }
                if (Input.GetKeyDown(KeyCode.Alpha4)) { trackIndex = 3; RebuildTrack(); SpawnKarts(); }
                UpdateCamera(dt, true);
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
                if (n != lastBeep) { lastBeep = n; if (n > 0) AudioHooks.Beep(520f, 0.09f); }
                if (countdown <= 0f)
                {
                    phase = Phase.Racing; raceTime = 0f; lapStart = 0f;
                    AudioHooks.Beep(1040f, 0.2f);
                    if (input.throttle > 0.1f)
                    {
                        float dur = (selectedChar == 0) ? 1.2f : 0.85f;
                        player.StartBoost(dur, 1.22f);
                        player.speed = GameData.MaxSpeed * 0.5f;
                        bannerText = "PERFECT START!"; bannerTime = 1.5f;
                        AudioHooks.Beep(1320f, 0.18f);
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
            UpdateAI(dt);
            UpdateCollisions(dt);
            CheckLaps(player);
            foreach (var k in karts) if (k != player && k.gameObject.activeSelf) CheckLaps(k);
            UpdateCamera(dt, false);
            UpdateRank();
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
                    bannerText = "HIT!"; bannerTime = 0.7f;
                    AudioHooks.Beep(140f, 0.12f);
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
                    bannerText = (k.lap >= TotalLaps) ? "FINAL LAP!" : "LAP " + k.lap;
                    bannerTime = 1.6f;
                    AudioHooks.Beep(880f, 0.14f);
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
            for (int i = 0; i < order.Count; i++)
            {
                var k = order[i];
                float t = k.finished ? k.finishTime : raceTime + Mathf.Max(0.4f, (TotalLaps * trackBuilder.Length - k.s) / (GameData.MaxSpeed * 0.85f));
                if (k == player) playerRank = i + 1;
                results[i] = (i + 1) + "   " + k.driverName + (k == player ? "  (YOU)" : "") + "    " + FormatTime(t);
            }
            bannerText = "FINISH!"; bannerTime = 2f;
            AudioHooks.Beep(1240f, 0.45f);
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
            float back = intro ? 13.8f : 12.6f;
            float height = intro ? 6.0f : 5.7f;
            float orbit = intro ? Mathf.Sin(Time.time * 0.45f) * 2.2f : 0f;
            Vector3 wantPos = trackBuilder.PosAt(player.s - back, player.x * 0.6f + orbit * 0.12f, height);
            Vector3 lookAt = trackBuilder.PosAt(player.s + 10f, player.x * 0.85f, 1.05f);
            // 比赛时相机紧贴目标位置，避免加速时被甩开导致落后车辆挤进镜头前景
            float k = 1f - Mathf.Exp(-dt * (intro ? 5f : 22f));
            cam.transform.position = Vector3.Lerp(cam.transform.position, wantPos, k);
            Quaternion wantRot = Quaternion.LookRotation((lookAt - cam.transform.position).normalized, Vector3.up);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, wantRot, 1f - Mathf.Exp(-dt * (intro ? 5f : 18f)));
            float wantFov = player.boostTime > 0f ? 68f : 60f;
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

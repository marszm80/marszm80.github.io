using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>一辆 Q 版卡丁车：Kenney 车体 + 大头 Q 版车手、街机物理（漂移 / 小喷 / 氮气）、尾焰与粒子。</summary>
    public class Kart : MonoBehaviour
    {
        public int id;
        public string driverName;
        public bool isPlayer;
        public Color color;
        public float s;              // 沿赛道距离（m，未取模）
        public float x;              // 横向位置（-1..1 路面单位）
        public float speed;          // m/s
        public float steer;          // 平滑转向量
        public bool drifting;
        public int driftDir;
        public float driftTime;
        public float driftTier;
        public float energy;         // 0..100
        public float boostTime;
        public float boostPower = 1f;
        public bool offroad;
        public int lap = 1;
        public float nextLapMark;
        public bool finished;
        public float finishTime;
        public float topSpeed;
        public float driftYaw;       // 视觉漂移角
        public float laneTarget;     // AI 目标横向位置
        public float aiWobble;
        public float skill = 1f;     // AI 速度系数
        public float rubber = 1f;
        public int lastPad = -1;
        public int coinCount;
        public float cameraScale = 1f;

        private TrackBuilder track;
        private Transform visual;
        private Transform[] flames;
        private ParticleSystem smokePs, sparkPs, emberPs;
        private float smokeAcc, sparkAcc, emberAcc;
        private float bounceT;
        private float viewScale = 1f;
        private bool prevDriftHeld;

        public void Setup(GameManager gm, TrackBuilder trk, int index, bool player)
        {
            track = trk; id = index; isPlayer = player;
            driverName = GameData.KartNames[index % GameData.KartNames.Length];
            color = GameData.KartColors[index % GameData.KartColors.Length];
            BuildVisual();
            BuildParticles();
            laneTarget = 0f;
            aiWobble = index * 1.7f;
        }

        private static GameObject Part(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Color color, Quaternion? localRot = null, bool glow = false)
        {
            var go = TrackBuilder.MakePrimitive(type, "Part", parent, parent.TransformPoint(localPos), localScale, color, null, glow);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            go.transform.localScale = localScale;
            return go;
        }

        private void BuildVisual()
        {
            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            string modelName = GameData.KartModels[id % GameData.KartModels.Length];
            GameObject prefab = Resources.Load<GameObject>("Kenney/CarKit/" + modelName);
            GameObject model = null;
            float bodyTop = 1.05f;
            if (prefab != null)
            {
                model = Instantiate(prefab, visual);
                // 自动归一化尺寸并让车轮落在原点平面（兼容不同 FBX 导出比例）
                var rends = model.GetComponentsInChildren<Renderer>();
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    foreach (var r in rends) b.Encapsulate(r.bounds);
                    float longest = Mathf.Max(b.size.z, b.size.x, 0.05f);
                    float sc = 2.5f / longest;
                    model.transform.localScale = Vector3.one * sc;
                    model.transform.localPosition = new Vector3(-b.center.x * sc, -b.min.y * sc, -b.center.z * sc);
                    model.transform.localRotation = Quaternion.identity;
                    bodyTop = Mathf.Max(0.85f, (b.max.y - b.min.y) * sc);
                    // 重新绑定 Kenney colormap 贴图（Resources 加载 FBX 时外部贴图不会自动关联）
                    var colorMap = Resources.Load<Texture2D>("Kenney/CarKit/Textures/colormap");
                    if (colorMap != null)
                    {
                        foreach (var r in rends)
                        {
                            var mat = r.material;
                            if (mat.HasProperty("_MainTex")) mat.mainTexture = colorMap;
                            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", colorMap);
                        }
                    }
                    // 用角色主色轻轻染色：保留 Kenney 贴图细节，同时让 6 位车手一眼可辨
                    Color tint = Color.Lerp(Color.white, color, 0.46f);
                    tint.a = 1f;
                    foreach (var r in rends)
                    {
                        var mat = r.material;
                        if (mat.HasProperty("_Color")) mat.color = tint;
                        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
                    }
                }
            }
            if (model == null)
            {
                BuildFallbackKart();
                bodyTop = 0.85f;
            }
            BuildDriver(bodyTop);
            BuildExhaust(bodyTop);
        }

        private void BuildDriver(float bodyTop)
        {
            float hy = Mathf.Max(bodyTop * 0.86f, 0.7f) + 0.44f;
            var d = new GameObject("Driver").transform;
            d.SetParent(visual, false);
            d.localPosition = new Vector3(0f, hy, -0.08f);
            d.localScale = Vector3.one * 0.92f;
            Color skin = new Color(1f, 0.84f, 0.72f);
            Color helmet = color;
            Color accent = Color.Lerp(color, Color.white, 0.6f);
            // 大脑袋 + 头盔（后上方扣住，露出脸部）+ 赛车服身体 + 耳机
            Part(PrimitiveType.Sphere, d, new Vector3(0f, 0f, 0.02f), new Vector3(0.96f, 0.92f, 0.92f), skin);
            Part(PrimitiveType.Sphere, d, new Vector3(0f, 0.1f, -0.17f), new Vector3(1.1f, 1.04f, 1.08f), helmet);
            Part(PrimitiveType.Sphere, d, new Vector3(0f, 0.2f, -0.1f), new Vector3(0.5f, 0.34f, 0.9f), accent);
            Part(PrimitiveType.Sphere, d, new Vector3(0f, -0.52f, -0.12f), new Vector3(0.9f, 0.66f, 0.66f), Color.Lerp(color, new Color(0.24f, 0.18f, 0.42f), 0.45f));
            Part(PrimitiveType.Sphere, d, new Vector3(-0.54f, 0.04f, -0.06f), new Vector3(0.3f, 0.34f, 0.34f), accent);
            Part(PrimitiveType.Sphere, d, new Vector3(0.54f, 0.04f, -0.06f), new Vector3(0.3f, 0.34f, 0.34f), accent);
            // 护目镜 / 帽檐
            Part(PrimitiveType.Cube, d, new Vector3(0f, 0.44f, 0.3f), new Vector3(0.92f, 0.13f, 0.34f), accent, Quaternion.Euler(-16f, 0f, 0f));
            // 眼睛 + 高光 + 腮红
            foreach (float ex in new[] { -0.2f, 0.2f })
            {
                Part(PrimitiveType.Sphere, d, new Vector3(ex, 0.03f, 0.44f), new Vector3(0.19f, 0.24f, 0.14f), new Color(0.1f, 0.08f, 0.2f));
                Part(PrimitiveType.Sphere, d, new Vector3(ex + (ex < 0f ? 0.035f : -0.035f), 0.1f, 0.48f), Vector3.one * 0.075f, Color.white);
                Part(PrimitiveType.Sphere, d, new Vector3(ex * 1.72f, -0.15f, 0.37f), new Vector3(0.17f, 0.11f, 0.08f), new Color(1f, 0.58f, 0.66f));
            }
            // 天线 & 围巾
            Part(PrimitiveType.Cylinder, d, new Vector3(0f, 0.78f, -0.16f), new Vector3(0.06f, 0.2f, 0.06f), accent);
            Part(PrimitiveType.Sphere, d, new Vector3(0f, 1.02f, -0.16f), Vector3.one * 0.22f, accent, null, true);
            Part(PrimitiveType.Sphere, d, new Vector3(0f, -0.46f, -0.26f), new Vector3(0.86f, 0.34f, 0.56f), accent);
        }

        private void BuildExhaust(float bodyTop)
        {
            var holder = new GameObject("Exhaust").transform;
            holder.SetParent(visual, false);
            float fy = Mathf.Max(bodyTop * 0.42f, 0.36f);
            flames = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float fx = i == 0 ? -0.36f : 0.36f;
                var outer = TrackBuilder.Cone(holder, visual.TransformPoint(new Vector3(fx, fy, -1.12f)), new Vector3(0.44f, 1.2f, 0.44f), new Color(1f, 0.62f, 0.2f), Quaternion.Euler(-90f, 0f, 0f), true);
                outer.transform.localPosition = new Vector3(fx, fy, -1.12f);
                outer.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                outer.transform.localScale = new Vector3(0.44f, 1.2f, 0.44f);
                outer.SetActive(false);
                flames[i] = outer.transform;
            }
        }

        private void BuildFallbackKart()
        {
            Part(PrimitiveType.Cube, visual, new Vector3(0f, 0.55f, 0f), new Vector3(1.5f, 0.55f, 2.5f), color);
            Part(PrimitiveType.Cube, visual, new Vector3(0f, 0.48f, 1.3f), new Vector3(1.35f, 0.3f, 0.34f), Color.Lerp(color, Color.white, 0.5f));
            Part(PrimitiveType.Sphere, visual, new Vector3(0f, 0.95f, -0.7f), new Vector3(0.7f, 0.36f, 0.9f), Color.Lerp(color, Color.white, 0.35f));
            foreach (float wx in new[] { -0.88f, 0.88f })
                foreach (float wz in new[] { -0.82f, 0.82f })
                    Part(PrimitiveType.Cylinder, visual, new Vector3(wx, 0.36f, wz), new Vector3(0.72f, 0.18f, 0.72f), new Color(0.1f, 0.09f, 0.18f), Quaternion.Euler(0f, 0f, 90f));
        }

        private ParticleSystem MakeParticle(string tex, Color tint, float size, float life, int max)
        {
            var go = new GameObject("PS_" + tex);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.playOnAwake = false; main.startLifetime = life; main.startSpeed = 0f;
            main.startSize = size; main.startColor = tint; main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader);
            mat.mainTexture = Resources.Load<Texture2D>("Kenney/Particles/" + tex);
            rend.material = mat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play(true);
            return ps;
        }

        private void BuildParticles()
        {
            smokePs = MakeParticle("smoke_01", new Color(0.88f, 0.86f, 0.98f, 0.55f), 1.2f, 0.55f, 220);
            sparkPs = MakeParticle("spark_01", new Color(1f, 0.9f, 0.55f, 1f), 0.75f, 0.34f, 260);
            emberPs = MakeParticle("flame_01", new Color(1f, 0.65f, 0.25f, 1f), 0.65f, 0.3f, 220);
        }

        private static void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, float size, float life, Color c, float rot = 0f)
        {
            if (ps == null) return;
            var ep = new ParticleSystem.EmitParams
            {
                position = pos, velocity = vel, startSize = size, startLifetime = life, startColor = c, rotation = rot
            };
            ps.Emit(ep, 1);
        }

        public void ResetToGrid(int slot, int totalLaps)
        {
            s = -(slot + 1) * 4.6f;
            x = (slot % 2 == 0) ? -0.3f : 0.3f;
            laneTarget = x;
            speed = 0f; steer = 0f; drifting = false; driftDir = 0; driftTime = 0f; driftTier = 0f;
            energy = 0f; boostTime = 0f; boostPower = 1f; offroad = false; topSpeed = 0f;
            lap = 1; nextLapMark = track.Length; finished = false; finishTime = 0f; driftYaw = 0f;
            prevDriftHeld = false; smokeAcc = sparkAcc = emberAcc = 0f;
            lastPad = -1; coinCount = 0;
            if (visual != null) { visual.localRotation = Quaternion.identity; visual.localPosition = Vector3.zero; visual.localScale = Vector3.one; }
            cameraScale = 1f; viewScale = 1f;
            if (flames != null) foreach (var f in flames) if (f != null) f.gameObject.SetActive(false);
            SyncTransform();
        }

        public void StartBoost(float duration, float power)
        {
            boostTime = Mathf.Max(boostTime, duration);
            boostPower = Mathf.Max(boostPower, power);
            speed = Mathf.Max(speed, GameData.MaxSpeed * Mathf.Min(power, 1.1f) * 0.95f);
        }

        public void Tick(float dt, float steerInput, float throttle, bool brake, bool driftHeld, bool nitroPressed, bool resetPressed, float timeScaleSkill = 1f)
        {
            float baseMax = GameData.MaxSpeed * timeScaleSkill;
            const float minSpeed = 0.5f;
            float speedPct = speed / GameData.MaxSpeed;

            if (resetPressed && !finished)
            {
                x = 0f; speed = baseMax * 0.35f; drifting = false; driftTier = 0; driftTime = 0f;
                boostTime = 0f; boostPower = 1f; offroad = false; steer = 0f;
            }

            steer = Mathf.MoveTowards(steer, Mathf.Clamp(steerInput, -1f, 1f), dt * 9f);

            // 漂移生命周期
            if (drifting)
            {
                driftTime += dt;
                bool released = !driftHeld;
                bool invalid = released || speedPct < 0.22f || Mathf.Abs(x) > 1.34f || offroad || throttle < 0.05f;
                if (invalid)
                {
                    EndDrift(released && speedPct >= 0.22f && !offroad && Mathf.Abs(x) <= 1.34f);
                }
                else
                {
                    driftTier = driftTime >= 1.05f ? 2f : driftTime >= 0.45f ? 1f : 0f;
                    energy = Mathf.Min(100f, energy + 23f * (0.55f + 0.45f * Mathf.Min(1f, speedPct)) * dt);
                }
            }
            else if (!finished && driftHeld && !prevDriftHeld && speedPct > 0.32f && Mathf.Abs(steerInput) > 0.15f && !offroad)
            {
                drifting = true; driftDir = steerInput >= 0f ? 1 : -1; driftTime = 0f; driftTier = 0f;
            }
            prevDriftHeld = driftHeld;

            // 横向移动
            if (speed > minSpeed)
            {
                float lat = drifting ? (driftDir * 0.36f + steer * 0.56f) : steer;
                x += lat * 1.95f * speedPct * dt;
            }
            float curve = track.CurveAt(s);
            float centri = drifting ? 0.04f : 0.115f;
            x -= curve * speedPct * speedPct * 1.95f * centri * dt;
            if (Mathf.Abs(x) > 1.42f) { x = Mathf.Sign(x) * 1.42f; speed *= Mathf.Max(0f, 1f - 0.8f * dt); }
            offroad = Mathf.Abs(x) > 1.02f;

            float visualTarget = drifting ? driftDir * (0.34f + 0.1f * steer * driftDir) : Mathf.Clamp(steer * 0.05f, -0.06f, 0.06f);
            driftYaw = Mathf.MoveTowards(driftYaw, visualTarget, dt * 5.2f);

            // 氮气
            if (nitroPressed && !finished && energy >= 100f)
            {
                energy = 0f; boostTime = 3f; boostPower = 1.34f; speed = Mathf.Max(speed, baseMax * 1.04f);
            }
            if (boostTime > 0f)
            {
                boostTime -= dt;
                if (boostTime <= 0f) { boostTime = 0f; boostPower = 1f; }
            }

            // 纵向速度
            float accel = baseMax / 3.5f;
            if (finished)
            {
                speed = Mathf.MoveTowards(speed, baseMax * 0.45f, accel * 0.6f * dt);
            }
            else if (boostTime > 0f)
            {
                float target = baseMax * boostPower * (offroad ? 0.5f : 1f);
                speed = speed < target ? Mathf.Min(target, speed + accel * 1.75f * dt) : Mathf.Max(target, speed - baseMax * 0.3f * dt);
            }
            else if (throttle > 0.1f)
            {
                if (speed < baseMax) speed = Mathf.Min(baseMax, speed + accel * (drifting ? 0.93f : 1f) * dt);
                else speed = Mathf.Max(baseMax, speed - baseMax * 0.32f * dt);
            }
            else
            {
                speed = Mathf.Max(0f, speed - baseMax / 6f * dt);
            }
            if (brake) speed = Mathf.Max(0f, speed - baseMax / 1.8f * dt);
            if (offroad && speed > baseMax * 0.46f) speed = Mathf.Max(baseMax * 0.46f, speed - baseMax * 0.5f * dt);

            s += speed * dt;
            topSpeed = Mathf.Max(topSpeed, speed);
            SyncTransform();
            UpdateVisual(dt);
            EmitEffects(dt);
        }

        private void UpdateVisual(float dt)
        {
            if (visual == null) return;
            float spd = Mathf.Clamp01(speed / GameData.MaxSpeed);
            // 转弯 / 漂移时车身侧倾，Q 版卡丁车过弯更有弹性
            float lean = (-steer * 7f - (drifting ? driftDir * 5f : 0f)) * Mathf.Clamp01(0.25f + spd * 1.1f);
            bounceT += dt * (6f + spd * 26f);
            float bob = Mathf.Sin(bounceT) * 0.028f * spd;
            viewScale = Mathf.MoveTowards(viewScale, cameraScale, dt * 7f);
            visual.localScale = Vector3.one * viewScale;
            visual.localPosition = new Vector3(0f, bob, 0f);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.Euler(spd * -1.5f, 0f, lean), 1f - Mathf.Exp(-dt * 10f));
            if (flames != null)
            {
                bool boosting = boostTime > 0f;
                bool cyan = boostPower > 1.3f;
                Color fc = cyan ? new Color(0.45f, 0.92f, 1f) : new Color(1f, 0.62f, 0.2f);
                var fm = TrackBuilder.GlowMaterial(fc);
                for (int i = 0; i < flames.Length; i++)
                {
                    var f = flames[i];
                    if (f == null) continue;
                    if (f.gameObject.activeSelf != boosting) f.gameObject.SetActive(boosting);
                    if (!boosting) continue;
                    float pulse = 0.82f + 0.34f * Mathf.Sin(Time.time * 38f + i * 1.7f);
                    float len = (cyan ? 1.95f : 1.3f) * pulse;
                    float wid = cyan ? 0.52f : 0.44f;
                    f.localScale = new Vector3(wid, len, wid);
                    var mr = f.GetComponent<MeshRenderer>();
                    if (mr.sharedMaterial != fm) mr.sharedMaterial = fm;
                }
            }
        }

        private void EndDrift(bool allowMiniBoost)
        {
            float t = driftTime;
            drifting = false; driftTier = 0f;
            float tier = t >= 1.05f ? 2f : t >= 0.45f ? 1f : 0f;
            if (allowMiniBoost && tier > 0f)
            {
                float dur = tier >= 2f ? 0.95f : 0.55f;
                float power = tier >= 2f ? 1.25f : 1.17f;
                if (!(boostTime > 0.2f && boostPower > 1.3f))
                {
                    boostPower = Mathf.Max(boostPower, power);
                    boostTime = Mathf.Max(boostTime, dur);
                    speed = Mathf.Max(speed, GameData.MaxSpeed * Mathf.Min(power, 1.12f) * 0.97f);
                }
                energy = Mathf.Min(100f, energy + (tier >= 2f ? 7f : 4f));
            }
            driftTime = 0f;
        }

        private void EmitEffects(float dt)
        {
            float speedPct = speed / GameData.MaxSpeed;
            Vector3 behind = -transform.forward;
            if (drifting && speedPct > 0.22f)
            {
                Color sc = driftTier >= 2f ? new Color(1f, 0.55f, 0.88f) : driftTier >= 1f ? new Color(1f, 0.88f, 0.42f) : new Color(0.55f, 0.92f, 1f);
                smokeAcc += dt * 38f; sparkAcc += dt * 62f;
                while (smokeAcc >= 1f)
                {
                    smokeAcc -= 1f;
                    Vector3 p = transform.position - transform.right * driftDir * 1.0f + behind * 0.4f + Vector3.up * 0.25f;
                    Emit(smokePs, p, new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.5f, 1.4f), Random.Range(-0.8f, 0.8f)), Random.Range(0.9f, 1.8f), Random.Range(0.35f, 0.55f), new Color(0.88f, 0.86f, 0.98f, 0.5f), Random.Range(0f, 360f));
                }
                while (sparkAcc >= 1f)
                {
                    sparkAcc -= 1f;
                    Vector3 p = transform.position - transform.right * driftDir * 1.1f + Vector3.up * 0.15f;
                    Emit(sparkPs, p, (-transform.right * driftDir * Random.Range(2f, 5f) - behind * Random.Range(0.5f, 2f) + Vector3.up * Random.Range(1.5f, 4.5f)), Random.Range(0.35f, 0.75f), Random.Range(0.22f, 0.4f), sc, Random.Range(0f, 360f));
                }
            }
            if (boostTime > 0f)
            {
                emberAcc += dt * 48f;
                Color ec = boostPower > 1.3f ? new Color(0.6f, 0.95f, 1f, 1f) : new Color(1f, 0.75f, 0.3f, 1f);
                while (emberAcc >= 1f)
                {
                    emberAcc -= 1f;
                    Vector3 p = transform.position + behind * 1.25f + transform.right * Random.Range(-0.55f, 0.55f) + Vector3.up * 0.35f;
                    Emit(emberPs, p, behind * Random.Range(-1.5f, -0.4f) + Vector3.up * Random.Range(0.2f, 1.2f) + transform.right * Random.Range(-0.6f, 0.6f), Random.Range(0.4f, 0.9f), Random.Range(0.18f, 0.36f), ec, Random.Range(-30f, 30f));
                }
            }
        }

        private void SyncTransform()
        {
            if (track == null) return;
            Vector3 pos = track.PosAt(s, x, 0.04f);
            Quaternion rot = track.RotationAt(s) * Quaternion.Euler(0f, (driftYaw + steer * 0.06f) * Mathf.Rad2Deg * 0.8f, 0f);
            transform.SetPositionAndRotation(pos, rot);
        }
    }
}

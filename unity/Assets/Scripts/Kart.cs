using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>一辆 Q 版卡丁车：KartFactory 生成的圆润车体 + 大头车手、可转动车轮、尾焰、街机物理与粒子。</summary>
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
        private Transform[] wheels;
        private Transform[] frontPivots;
        private Transform[] flames;
        private KenneyLib.VehicleRig rig;
        private float exhaustY = 0.95f, exhaustZ = -1.33f;
        private float driverBaseY = 0f;
        private float wheelSpin;
        private float viewScale = 1f;
        private ParticleSystem smokePs, sparkPs, emberPs, starPs;
        private float smokeAcc, sparkAcc, emberAcc;
        private float bounceT;
        private bool prevDriftHeld;
        private int lastFlameState = 99;
        // Q 版弹性：拾取放大 + 车手随动（点头 / 侧倾 / 漂移甩头）
        private float popT = 9f, popDur = 0.24f, popAmp = 0.2f;
        private Transform driverT;
        private Vector3 driverBase;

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

        // ==================== 模型 ====================
        private void BuildVisual()
        {
            // 脚下柔和椭圆阴影（增强落地感与 Q 版立体感）
            var shGo = new GameObject("Shadow");
            shGo.transform.SetParent(transform, false);
            shGo.transform.localPosition = new Vector3(0f, 0.035f, 0f);
            shGo.transform.localScale = new Vector3(1.05f, 1f, 1.5f);
            shGo.AddComponent<MeshFilter>().sharedMesh = MeshKit.Lathe("flatdisc", new[] { new Vector2(0.0006f, 0f), new Vector2(1f, 0f) }, 26, 1);
            var smr = shGo.AddComponent<MeshRenderer>();
            smr.sharedMaterial = TrackBuilder.SpriteMaterial(null, new Color(0.04f, 0.05f, 0.12f, 0.3f));
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            smr.receiveShadows = false;

            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);

            // 1) Kenney Toy Car Kit 玩具车（CC0）+ 车轮独立枢轴
            var vd = KartFactory.VehicleAt(id);
            Color tint = Color.Lerp(Color.white, vd.tintCol, vd.tint);
            rig = KenneyLib.SpawnVehicle(vd.model, vd.tex, visual, tint, vd.length);
            if (rig != null && rig.root != null)
            {
                // 2) 程序化 Q 版大头车手坐在驾驶位
                var drv = new GameObject("Driver");
                drv.transform.SetParent(visual, false);
                drv.AddComponent<MeshFilter>().sharedMesh = KartFactory.BuildDriver(color);
                var dmr = drv.AddComponent<MeshRenderer>();
                dmr.sharedMaterial = TrackBuilder.ToonVertexMat();
                dmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                dmr.receiveShadows = false;
                driverBaseY = rig.height * 0.95f - 1.5f;
                drv.transform.localPosition = new Vector3(0f, driverBaseY, 0.18f);
                driverBase = drv.transform.localPosition;
                driverT = drv.transform;
                drv.transform.localScale = Vector3.one * 1.12f;
                exhaustY = rig.height * 0.58f + 0.1f;
                exhaustZ = -rig.length * 0.5f + 0.06f;
            }
            else
            {
                // 回退：程序化车体 + 车轮（Kenney 资源缺失时）
                rig = null;
                var body = new GameObject("Body");
                body.transform.SetParent(visual, false);
                body.AddComponent<MeshFilter>().sharedMesh = KartFactory.BuildBody(color);
                var mr = body.AddComponent<MeshRenderer>();
                mr.sharedMaterial = TrackBuilder.ToonVertexMat();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                var wheelMesh = KartFactory.BuildWheel(color);
                var wheelMat = TrackBuilder.ToonVertexMat();
                float[] wx = { -0.86f, 0.86f, -0.92f, 0.92f };
                float[] wy = { 0.416f, 0.416f, 0.5f, 0.5f };
                float[] wz = { 0.92f, 0.92f, -0.85f, -0.85f };
                float[] ws = { 1.08f, 1.08f, 1.3f, 1.3f };
                wheels = new Transform[4];
                frontPivots = new Transform[2];
                for (int i = 0; i < 4; i++)
                {
                    var pivot = new GameObject("WheelPivot_" + i).transform;
                    pivot.SetParent(visual, false);
                    pivot.localPosition = new Vector3(wx[i], wy[i], wz[i]);
                    var spin = new GameObject("Wheel_" + i).transform;
                    spin.SetParent(pivot, false);
                    spin.gameObject.AddComponent<MeshFilter>().sharedMesh = wheelMesh;
                    var wr = spin.gameObject.AddComponent<MeshRenderer>();
                    wr.sharedMaterial = wheelMat;
                    wr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    wr.receiveShadows = false;
                    spin.localScale = Vector3.one * ws[i];
                    spin.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    wheels[i] = spin;
                    if (i < 2) frontPivots[i] = pivot;
                }
            }
            BuildExhaust();
        }

        private void BuildExhaust()
        {
            var holder = new GameObject("Exhaust").transform;
            holder.SetParent(visual, false);
            var flameMesh = KartFactory.BuildFlame();
            flames = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float fx = i == 0 ? -0.27f : 0.27f;
                var go = new GameObject("Flame_" + i);
                go.transform.SetParent(holder, false);
                go.AddComponent<MeshFilter>().sharedMesh = flameMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = TrackBuilder.GlowMaterial(new Color(1f, 0.62f, 0.2f));
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                go.transform.localPosition = new Vector3(fx * (rig != null ? 0.95f : 1f), exhaustY, exhaustZ);
                go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                go.transform.localScale = new Vector3(0.5f, 1.3f, 0.5f);
                go.SetActive(false);
                flames[i] = go.transform;
            }
        }

        private ParticleSystem MakeParticle(string tex, Color tint, float size, float life, int max, float gravity = 0f)
        {
            var go = new GameObject("PS_" + tex);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.playOnAwake = false; main.startLifetime = life; main.startSpeed = 0f;
            main.startSize = size; main.startColor = tint; main.maxParticles = max;
            main.gravityModifier = gravity;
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
            starPs = MakeParticle("star_01", new Color(1f, 0.9f, 0.5f, 1f), 0.5f, 0.65f, 320, 1.9f);
        }

        /// <summary>拾取反馈：车身 1→1.25→1 的弹性放大（OutBack 手感）。</summary>
        public void Pop(float amp = 0.22f)
        {
            popAmp = Mathf.Max(popAmp, amp);
            popT = 0f;
        }

        /// <summary>调色板粒子爆发（星屑 + 金粉，带重力下落），用于拾取 / Perfect / 冲线庆祝。</summary>
        public void Burst(int count, Color c1, Color c2)
        {
            if (starPs == null) return;
            Vector3 basePos = transform.position + Vector3.up * 1.05f;
            for (int i = 0; i < count; i++)
            {
                float a = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + Random.Range(-0.22f, 0.22f);
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float sp = Random.Range(2.4f, 5.2f);
                Color c = (i & 1) == 0 ? c1 : c2;
                Emit(starPs, basePos + dir * 0.35f, dir * sp + Vector3.up * Random.Range(2.6f, 5.0f), Random.Range(0.38f, 0.78f), Random.Range(0.5f, 0.85f), c, Random.Range(0f, 360f));
            }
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

        // ==================== 状态 ====================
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
            cameraScale = 1f; viewScale = 1f; wheelSpin = 0f; lastFlameState = 99;
            popT = 9f; popAmp = 0.2f;
            if (driverT != null)
            {
                driverT.localPosition = driverBase;
                driverT.localRotation = Quaternion.identity;
            }
            if (visual != null)
            {
                visual.localRotation = Quaternion.identity;
                visual.localPosition = Vector3.zero;
                visual.localScale = Vector3.one;
            }
            if (frontPivots != null) foreach (var p in frontPivots) if (p != null) p.localRotation = Quaternion.identity;
            if (rig != null)
            {
                if (rig.steer != null) foreach (var t in rig.steer) if (t != null) t.localRotation = Quaternion.identity;
                if (rig.spin != null) foreach (var t in rig.spin) if (t != null) t.localRotation = Quaternion.identity;
            }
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
            float lean = (-steer * 7f - (drifting ? driftDir * 4.5f : 0f)) * Mathf.Clamp01(0.25f + spd * 1.1f);
            bounceT += dt * (6f + spd * 26f);
            float bob = Mathf.Sin(bounceT) * 0.026f * spd;
            viewScale = Mathf.MoveTowards(viewScale, cameraScale, dt * 7f);
            popT += dt;
            float popK = popT < popDur ? Mathf.Sin(popT / popDur * Mathf.PI) * popAmp : 0f;
            visual.localScale = Vector3.one * (viewScale * (1f + popK));
            visual.localPosition = new Vector3(0f, bob, 0f);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.Euler(spd * -1.2f, 0f, lean), 1f - Mathf.Exp(-dt * 10f));

            // 车手随动（次要动作）：加速点头、过弯侧倾、漂移甩头、拾取弹起
            if (driverT != null)
            {
                float nod = Mathf.Sin(bounceT * 1.35f) * 2.6f * spd;
                float bobY = Mathf.Abs(Mathf.Sin(bounceT * 1.35f)) * 0.035f * spd + popK * 0.35f;
                float tilt = -steer * 9f * (0.35f + 0.65f * spd) - (drifting ? driftDir * 10f : 0f);
                float twistDeg = -driftYaw * 0.9f * Mathf.Rad2Deg + steer * 6f * spd;
                driverT.localPosition = driverBase + new Vector3(0f, bobY, 0f);
                driverT.localRotation = Quaternion.Euler(nod, twistDeg, tilt);
            }

            // 车轮滚动 + 前轮转向
            wheelSpin += speed * dt / 0.385f * Mathf.Rad2Deg;
            if (rig != null && rig.spin != null && rig.spin.Length > 0)
            {
                for (int i = 0; i < rig.spin.Length; i++)
                    if (rig.spin[i] != null) rig.spin[i].localRotation = Quaternion.Euler(wheelSpin, 0f, 0f);
                if (rig.steer != null)
                    for (int i = 0; i < rig.steer.Length; i++)
                        if (rig.steer[i] != null) rig.steer[i].localRotation = Quaternion.Euler(0f, steer * 26f, 0f);
            }
            else
            {
                if (wheels != null)
                {
                    for (int i = 0; i < wheels.Length; i++)
                    {
                        if (wheels[i] == null) continue;
                        wheels[i].localRotation = Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(0f, wheelSpin * (i >= 2 ? 0.78f : 1f), 0f);
                    }
                }
                if (frontPivots != null)
                {
                    for (int i = 0; i < frontPivots.Length; i++)
                    {
                        if (frontPivots[i] == null) continue;
                        frontPivots[i].localRotation = Quaternion.Euler(0f, steer * 24f, 0f);
                    }
                }
            }

            // 尾焰
            if (flames != null)
            {
                int state = boostTime > 0f ? (boostPower > 1.3f ? 2 : 1) : 0;
                for (int i = 0; i < flames.Length; i++)
                {
                    var f = flames[i];
                    if (f == null) continue;
                    bool on = state != 0;
                    if (f.gameObject.activeSelf != on) f.gameObject.SetActive(on);
                    if (!on) continue;
                    if (state != lastFlameState)
                    {
                        Color fc = state == 2 ? new Color(0.45f, 0.92f, 1f) : new Color(1f, 0.62f, 0.2f);
                        var mr = f.GetComponent<MeshRenderer>();
                        mr.sharedMaterial = TrackBuilder.GlowMaterial(fc);
                    }
                    float pulse = 0.82f + 0.3f * Mathf.Sin(Time.time * 38f + i * 1.7f);
                    float len = (state == 2 ? 2.05f : 1.35f) * pulse;
                    float wid = state == 2 ? 0.6f : 0.5f;
                    f.localScale = new Vector3(wid, len, wid);
                }
                lastFlameState = state;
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

using System.Collections.Generic;
using UnityEngine;
using PowerType = Marszm80.SteelVanguard.TankData.PowerType;

namespace Marszm80.SteelVanguard
{
    /// <summary>战斗层：瓦片 / 坦克碰撞、子弹、破坏、击杀、道具、粒子与演出。</summary>
    public partial class TankGame
    {
        // ==================== 瓦片查询 ====================
        public TankData.TileType TileAt(float x, float y)
        {
            int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
            if (cx < 0 || cy < 0 || cx >= TankData.Grid || cy >= TankData.Grid) return TankData.TileType.Steel;
            return (TankData.TileType)tiles[cy, cx];
        }
        public TankData.TileType TileAtCell(int cx, int cy)
        {
            if (cx < 0 || cy < 0 || cx >= TankData.Grid || cy >= TankData.Grid) return TankData.TileType.Steel;
            return (TankData.TileType)tiles[cy, cx];
        }
        public byte QuartersAtCell(int cx, int cy)
        {
            if (cx < 0 || cy < 0 || cx >= TankData.Grid || cy >= TankData.Grid) return 0;
            return quarters[cy, cx];
        }
        public bool IsFortCell(int cx, int cy)
        {
            var fort = TankData.FortCells;
            for (int i = 0; i < fort.Length; i++) if (fort[i][0] == cx && fort[i][1] == cy) return true;
            return false;
        }

        bool SolidForTank(int cx, int cy)
        {
            if (cx < 0 || cy < 0 || cx >= TankData.Grid || cy >= TankData.Grid) return true;
            switch ((TankData.TileType)tiles[cy, cx])
            {
                case TankData.TileType.Brick: return quarters[cy, cx] != 0;
                case TankData.TileType.Steel:
                case TankData.TileType.Water:
                case TankData.TileType.Base: return true;
                default: return false;
            }
        }

        public bool TankBlocked(Tank self, float nx, float ny)
        {
            float h = TankData.TankHalf - 0.015f;
            if (nx - h < 0.01f || ny - h < 0.01f || nx + h > TankData.Grid - 0.01f || ny + h > TankData.Grid - 0.01f) return true;
            int x0 = Mathf.FloorToInt(nx - h), x1 = Mathf.FloorToInt(nx + h - 0.0001f);
            int y0 = Mathf.FloorToInt(ny - h), y1 = Mathf.FloorToInt(ny + h - 0.0001f);
            for (int cy = y0; cy <= y1; cy++)
                for (int cx = x0; cx <= x1; cx++)
                    if (SolidForTank(cx, cy)) return true;
            // 其他坦克
            for (int i = 0; i < playerCount; i++)
            {
                var o = players[i];
                if (o == null || o == self || !o.active || o.dead) continue;
                if (Mathf.Abs(o.x - nx) < 0.78f && Mathf.Abs(o.y - ny) < 0.78f) return true;
            }
            for (int i = 0; i < enemies.Count; i++)
            {
                var o = enemies[i];
                if (o == null || o == self || o.dead || o.spawning) continue;
                if (Mathf.Abs(o.x - nx) < 0.78f && Mathf.Abs(o.y - ny) < 0.78f) return true;
            }
            return false;
        }

        public bool TankBlockedSpawn(float x, float y)
        {
            for (int i = 0; i < playerCount; i++)
            {
                var o = players[i];
                if (o == null || !o.active || o.dead) continue;
                if (Mathf.Abs(o.x - x) < 0.85f && Mathf.Abs(o.y - y) < 0.85f) return true;
            }
            for (int i = 0; i < enemies.Count; i++)
            {
                var o = enemies[i];
                if (o == null || o.dead) continue;
                if (Mathf.Abs(o.x - x) < 0.85f && Mathf.Abs(o.y - y) < 0.85f) return true;
            }
            return false;
        }

        bool TankBlockedByTankOnly(Tank self, float x, float y)
        {
            for (int i = 0; i < playerCount; i++)
            {
                var o = players[i];
                if (o == null || o == self || !o.active || o.dead) continue;
                if (Mathf.Abs(o.x - x) < 0.78f && Mathf.Abs(o.y - y) < 0.78f) return true;
            }
            for (int i = 0; i < enemies.Count; i++)
            {
                var o = enemies[i];
                if (o == null || o == self || o.dead || o.spawning) continue;
                if (Mathf.Abs(o.x - x) < 0.78f && Mathf.Abs(o.y - y) < 0.78f) return true;
            }
            return false;
        }

        /// <summary>沿当前方向移动 + 垂直方向自动对齐最近通道中心（转角辅助）。</summary>
        void MoveTank(Tank t, TankData.Dir dir, float dist, float dt)
        {
            int d = (int)dir;
            float nx = t.x + TankData.DirX[d] * dist, ny = t.y + TankData.DirY[d] * dist;
            if (!TankBlocked(t, nx, ny))
            {
                t.x = nx; t.y = ny;
            }
            // 通道对齐（只做垂直轴，速度 6 格/秒，被墙阻挡则停止）
            float snapStep = TankData.SnapSpeed * dt;
            if (dir == TankData.Dir.Up || dir == TankData.Dir.Down)
            {
                float target = Mathf.Floor(t.x) + 0.5f;
                float diff = target - t.x;
                if (Mathf.Abs(diff) > 0.006f)
                {
                    float sx = t.x + Mathf.Clamp(diff, -snapStep, snapStep);
                    if (!TankBlocked(t, sx, t.y)) t.x = sx;
                }
            }
            else
            {
                float target = Mathf.Floor(t.y) + 0.5f;
                float diff = target - t.y;
                if (Mathf.Abs(diff) > 0.006f)
                {
                    float sy = t.y + Mathf.Clamp(diff, -snapStep, snapStep);
                    if (!TankBlocked(t, t.x, sy)) t.y = sy;
                }
            }
        }

        // ==================== 开火 ====================
        Bullet FreeBullet()
        {
            for (int i = 0; i < bullets.Length; i++) if (!bullets[i].active) return bullets[i];
            return null;
        }

        bool TryFire(Tank t)
        {
            int maxBullets = t.player ? (t.stars >= 2 ? 2 : 1) : 1;
            int count = 0;
            for (int i = 0; i < bullets.Length; i++)
                if (bullets[i].active && bullets[i].owner == t) count++;
            if (count >= maxBullets) return false;
            var b = FreeBullet();
            if (b == null) return false;
            int d = (int)t.dir;
            b.active = true; b.owner = t; b.fromPlayer = t.player; b.ownerId = t.player ? t.playerId : (2 + t.spawnPoint);
            b.x = t.x + TankData.DirX[d] * 0.52f; b.y = t.y + TankData.DirY[d] * 0.52f;
            b.dir = t.dir;
            b.speed = t.player ? TankData.PlayerBulletSpeed * (t.stars >= 1 ? 1.22f : 1f) : t.bulletSpeed;
            b.breaksSteel = t.player && t.stars >= 3;
            b.trailT = 0f;
            muzzles.Add(new MuzzleFx { x = b.x + TankData.DirX[d] * 0.12f, y = b.y + TankData.DirY[d] * 0.12f, dir = t.dir, t = 0f, dur = 0.09f, player = t.player });
            t.fireTimer = t.player ? 0.2f : Mathf.Max(0.35f, t.fireCd * Random.Range(0.82f, 1.26f));
            TankAudio.Sfx(t.player ? "shoot" : "eshoot");
            if (t.player) EmitBurst(b.x, b.y, 2, new Color32[] { new Color32(255, 224, 150, 255), new Color32(255, 160, 60, 255) }, 1.6f, 0.16f, 0.16f, 0f);
            return true;
        }

        void UpdateBullets(float dt)
        {
            for (int i = 0; i < bullets.Length; i++)
            {
                var b = bullets[i];
                if (!b.active) continue;
                float move = b.speed * dt;
                int guard = 0;
                int d = (int)b.dir;
                while (move > 0f && b.active && guard++ < 10)
                {
                    float s = Mathf.Min(0.12f, move);
                    move -= s;
                    b.x += TankData.DirX[d] * s;
                    b.y += TankData.DirY[d] * s;
                    if (BulletCollide(b)) { b.active = false; break; }
                }
            }
        }

        bool BulletCollide(Bullet b)
        {
            float bx0 = b.x - 0.09f, bx1 = b.x + 0.09f, by0 = b.y - 0.09f, by1 = b.y + 0.09f;
            // 越界
            if (b.x < 0.05f || b.x > TankData.Grid - 0.05f || b.y < 0.05f || b.y > TankData.Grid - 0.05f)
            {
                EmitBurst(Mathf.Clamp(b.x, 0.1f, 12.9f), Mathf.Clamp(b.y, 0.1f, 12.9f), 4, new Color32[] { new Color32(255, 224, 150, 255), new Color32(255, 150, 70, 255) }, 2.0f, 0.16f, 0.25f, 4f);
                return true;
            }
            // 子弹互相抵消（敌我）
            for (int i = 0; i < bullets.Length; i++)
            {
                var o = bullets[i];
                if (!o.active || o == b || o.fromPlayer == b.fromPlayer) continue;
                if (Mathf.Abs(o.x - b.x) < 0.22f && Mathf.Abs(o.y - b.y) < 0.22f)
                {
                    o.active = false;
                    EmitBurst(b.x, b.y, 6, new Color32[] { new Color32(255, 248, 220, 255), new Color32(159, 242, 255, 255) }, 2.4f, 0.18f, 0.28f, 2f);
                    TankAudio.Sfx("steel");
                    return true;
                }
            }
            // 瓦片
            int cx = Mathf.FloorToInt(b.x), cy = Mathf.FloorToInt(b.y);
            var tile = TileAtCell(cx, cy);
            if (tile == TankData.TileType.Brick)
            {
                byte q = quarters[cy, cx];
                byte nq = q;
                bool hit = false;
                for (int sub = 0; sub < 4; sub++)
                {
                    if ((nq & (1 << sub)) == 0) continue;
                    float qx = cx + (sub & 1) * 0.5f, qy = cy + (sub >> 1) * 0.5f;
                    if (bx1 > qx && bx0 < qx + 0.5f && by1 > qy && by0 < qy + 0.5f)
                    {
                        nq &= (byte)~(1 << sub);
                        hit = true;
                    }
                }
                if (hit)
                {
                    quarters[cy, cx] = nq;
                    if (nq == 0) tiles[cy, cx] = 0;
                    EmitBurst(b.x - TankData.DirX[(int)b.dir] * 0.1f, b.y - TankData.DirY[(int)b.dir] * 0.1f, 7,
                        new Color32[] { art.th.brick, art.th.brickLight, art.th.brickDark, art.th.mortar }, 3.2f, 0.2f, 0.5f, 7f);
                    TankAudio.Sfx("brick");
                    Shake(0.035f, 0.12f);
                    if (baseAlive && !baseAlerted && IsFortCell(cx, cy))
                    {
                        baseAlerted = true;
                        Banner("banner_base_alert", 1.35f);
                        TankAudio.Sfx("baseHit");
                        AddFlash(0.14f);
                    }
                    return true;
                }
            }
            else if (tile == TankData.TileType.Steel)
            {
                if (b.breaksSteel)
                {
                    tiles[cy, cx] = 0;
                    EmitBurst(b.x, b.y, 10, new Color32[] { art.th.steelLight, art.th.steel, art.th.steelDark, new Color32(255, 224, 150, 255) }, 3.6f, 0.22f, 0.55f, 7f);
                    AddFlash(0.1f);
                    Shake(0.08f, 0.18f);
                    TankAudio.Sfx("steel");
                    return true;
                }
                EmitBurst(b.x - TankData.DirX[(int)b.dir] * 0.1f, b.y - TankData.DirY[(int)b.dir] * 0.1f, 5,
                    new Color32[] { art.th.steelLight, new Color32(255, 255, 255, 255), art.th.steel }, 3.0f, 0.16f, 0.28f, 5f);
                TankAudio.Sfx("steel");
                return true;
            }
            else if (tile == TankData.TileType.Base)
            {
                if (baseAlive) DestroyBase();
                else EmitBurst(b.x, b.y, 4, new Color32[] { new Color32(255, 224, 150, 255) }, 2f, 0.16f, 0.25f, 4f);
                return true;
            }
            // 坦克
            if (!b.fromPlayer)
            {
                for (int i = 0; i < playerCount; i++)
                {
                    var p = players[i];
                    if (p == null || !p.active || p.dead) continue;
                    if (bx1 > p.x - 0.4f && bx0 < p.x + 0.4f && by1 > p.y - 0.4f && by0 < p.y + 0.4f)
                    {
                        if (p.invulnTime > 0f || p.shieldTime > 0f)
                        {
                            EmitBurst(b.x, b.y, 5, new Color32[] { new Color32(159, 242, 255, 255), new Color32(255, 255, 255, 255) }, 2.4f, 0.16f, 0.26f, 2f);
                            TankAudio.Sfx("steel");
                            return true;
                        }
                        KillPlayer(p);
                        return true;
                    }
                }
            }
            else
            {
                for (int i = 0; i < enemies.Count; i++)
                {
                    var e = enemies[i];
                    if (e == null || e.dead || e.spawning) continue;
                    if (bx1 > e.x - 0.4f && bx0 < e.x + 0.4f && by1 > e.y - 0.4f && by0 < e.y + 0.4f)
                    {
                        int pid = b.ownerId;
                        Tank killer = (pid == 0 || pid == 1) ? players[pid] : b.owner;
                        if (e.hp > 1)
                        {
                            e.hp--;
                            e.hitFlash = 0.14f;
                            EmitBurst(b.x, b.y, 7, new Color32[] { new Color32(255, 224, 150, 255), TankData.ArmorHp[Mathf.Clamp(e.hp, 1, 4) - 1].body }, 2.8f, 0.18f, 0.35f, 3f);
                            TankAudio.Sfx("steel");
                            Shake(0.05f, 0.14f);
                        }
                        else
                        {
                            KillEnemy(e, killer, pid == 0 || pid == 1, pid == 0 || pid == 1 ? pid : -1, true);
                        }
                        return true;
                    }
                }
            }
            return false;
        }

        // ==================== 击杀 / 基地 / 计分 ====================
        void AddScore(int pid, int amount)
        {
            if (amount <= 0) return;
            if (pid == 0) { score1 += amount; scorePopT0 = 0f; }
            else if (pid == 1) { score2 += amount; scorePopT1 = 0f; }
            if (!newRecord && Mathf.Max(score1, score2) > hiScore && hiScore > 0)
            {
                newRecord = true;
                Banner("new_record", 1.25f);
                TankAudio.Sfx("life");
            }
        }

        void KillEnemy(Tank e, Tank killer, bool byPlayer, int scorePid, bool playAudio = true)
        {
            if (e == null || e.dead) return;
            e.dead = true; e.active = false;
            explosions.Add(new ExplosionFx { x = e.x, y = e.y, t = 0f, dur = 0.5f, scale = 1.05f, big = true });
            EmitBurst(e.x, e.y, 14, new Color32[] { new Color32(255, 248, 220, 255), new Color32(255, 224, 102, 255), new Color32(255, 154, 46, 255), new Color32(242, 78, 46, 255) }, 4.6f, 0.3f, 0.75f, 5.2f);
            Shake(0.13f, 0.24f);
            hitStop = 0.04f;
            Time.timeScale = 0.1f;
            AddFlash(0.08f);
            enemiesKilled++; killsStage++; killsRun++;
            int score = Mathf.RoundToInt(TankData.StatOf(e.kind).score);
            if (byPlayer && scorePid >= 0)
            {
                AddScore(scorePid, score);
                scorePops.Add(new ScorePop { x = e.x, y = e.y - 0.15f, t = 0f, dur = 1.0f, amount = score, playerId = scorePid });
            }
            if (e.bonus) SpawnPowerup(e.x, e.y);
            if (playAudio) TankAudio.Sfx("explodeL");
        }

        void KillPlayer(Tank p)
        {
            if (p == null || !p.active || p.dead) return;
            p.dead = true; p.active = false; p.stars = 0; p.shieldTime = 0f; p.slide = 0f;
            runStars[p.playerId] = 0;
            perfectStage = false;
            lives[p.playerId] = Mathf.Max(0, lives[p.playerId] - 1);
            explosions.Add(new ExplosionFx { x = p.x, y = p.y, t = 0f, dur = 0.55f, scale = 1.15f, big = true });
            EmitBurst(p.x, p.y, 18, new Color32[] { new Color32(255, 248, 220, 255), new Color32(255, 224, 102, 255), new Color32(255, 154, 46, 255), new Color32(242, 78, 46, 255), art.th.steelLight }, 5.0f, 0.32f, 0.8f, 5.5f);
            Shake(0.28f, 0.38f);
            hitStop = 0.055f;
            Time.timeScale = 0.08f;
            AddFlash(0.24f);
            TankAudio.Sfx("explodeL");
            if (lives[p.playerId] > 0)
            {
                p.respawnTimer = 1.25f;
            }
            else
            {
                p.respawnTimer = 0f;
                bool anyLeft = false;
                for (int i = 0; i < playerCount; i++)
                    if (lives[i] > 0) anyLeft = true;
                if (!anyLeft && !dying)
                {
                    dying = true; dieTimer = 0.95f; loseReason = 0; gameOverWinBase = false;
                }
            }
        }

        void DestroyBase()
        {
            if (!baseAlive) return;
            baseAlive = false; baseBreakT = 0f;
            perfectStage = false;
            explosions.Add(new ExplosionFx { x = TankData.BaseX, y = TankData.BaseY, t = 0f, dur = 0.7f, scale = 1.6f, big = true });
            explosions.Add(new ExplosionFx { x = TankData.BaseX - 0.4f, y = TankData.BaseY - 0.2f, t = 0.08f, dur = 0.55f, scale = 1.0f, big = true });
            EmitBurst(TankData.BaseX, TankData.BaseY, 30, new Color32[] { art.th.baseGold, art.th.baseLight, new Color32(255, 154, 46, 255), new Color32(242, 78, 46, 255), new Color32(90, 98, 112, 255) }, 6.0f, 0.34f, 1.0f, 5.0f);
            Shake(0.55f, 0.65f);
            hitStop = 0.08f;
            Time.timeScale = 0.06f;
            AddFlash(0.55f);
            TankAudio.Sfx("explodeL");
            TankAudio.Sfx("baseHit");
            Banner("banner_base_lost", 1.7f);
            if (!dying)
            {
                dying = true; dieTimer = 1.3f; loseReason = 1; gameOverWinBase = true;
            }
        }

        // ==================== 道具 ====================
        void SpawnPowerup(float x, float y)
        {
            if (powerup == null) powerup = new PowerUp();
            int avoid = powerup.active ? (int)powerup.type : -1;
            uint seed = (uint)(stage * 977 + enemiesKilled * 131 + spawnedCount * 53 + 19 + (int)(stageTime * 13f));
            var type = TankData.RollPower(ref seed, avoid);
            powerup.active = true; powerup.type = type; powerup.life = 16f; powerup.age = 0f;
            powerup.x = Mathf.Clamp(x, 0.75f, TankData.Grid - 0.75f);
            powerup.y = Mathf.Clamp(y, 0.75f, TankData.Grid - 0.75f);
            TankAudio.Sfx("spawn");
            EmitRing(powerup.x, powerup.y, 8, 1.5f, new Color32[] { TankData.Powers[(int)type].color }, 2.0f, 0.42f);
        }

        void ApplyPowerup(Tank p, PowerType type)
        {
            string label = "pu_star";
            for (int i = 0; i < TankData.Powers.Length; i++)
                if (TankData.Powers[i].type == type) { label = TankData.Powers[i].labelKey; break; }
            Color32 col = TankData.Powers[(int)type].color;
            switch (type)
            {
                case PowerType.Star:
                    p.stars = Mathf.Min(3, p.stars + 1);
                    runStars[p.playerId] = p.stars;
                    TankAudio.Sfx("pickup");
                    EmitRing(p.x, p.y, 14, 2.4f, new Color32[] { col, new Color32(255, 255, 255, 255), new Color32(255, 224, 102, 255) }, 2.2f, 0.55f);
                    AddFlash(0.14f);
                    break;
                case PowerType.Helmet:
                    p.shieldTime = 10f;
                    TankAudio.Sfx("shield");
                    EmitRing(p.x, p.y, 16, 2.4f, new Color32[] { col, new Color32(255, 255, 255, 255) }, 2.2f, 0.55f);
                    break;
                case PowerType.Clock:
                    freezeTime = 8f;
                    TankAudio.Sfx("freeze");
                    EmitRing(p.x, p.y, 16, 2.6f, new Color32[] { col, new Color32(255, 255, 255, 255) }, 2.2f, 0.55f);
                    AddFlash(0.12f);
                    break;
                case PowerType.Shovel:
                    fortSteel = true; fortTime = 15f;
                    var fort = TankData.FortCells;
                    for (int i = 0; i < fort.Length; i++)
                    {
                        tiles[fort[i][1], fort[i][0]] = (byte)TankData.TileType.Steel;
                        quarters[fort[i][1], fort[i][0]] = 0;
                    }
                    TankAudio.Sfx("pickup");
                    EmitRing(TankData.BaseX, TankData.BaseY, 14, 2.4f, new Color32[] { col, art.th.steelLight }, 2.2f, 0.55f);
                    break;
                case PowerType.Grenade:
                    {
                        var copy = new List<Tank>(enemies);
                        foreach (var e in copy)
                            if (e != null && !e.dead && !e.spawning) KillEnemy(e, p, true, p.playerId, false);
                        TankAudio.Sfx("grenade");
                        AddFlash(0.45f);
                        Shake(0.38f, 0.5f);
                        break;
                    }
                case PowerType.Tank:
                    lives[p.playerId] = Mathf.Min(9, lives[p.playerId] + 1);
                    TankAudio.Sfx("life");
                    EmitRing(p.x, p.y, 14, 2.2f, new Color32[] { col, new Color32(255, 255, 255, 255) }, 2.2f, 0.55f);
                    break;
            }
            floatTexts.Add(new FloatText { x = p.x, y = p.y - 0.5f, t = 0f, dur = 1.15f, key = label });
            powerup.active = false;
        }

        void UpdatePowerupAndPickups(float dt)
        {
            if (powerup == null || !powerup.active) return;
            powerup.age += dt; powerup.life -= dt;
            if (powerup.life <= 0f) { powerup.active = false; return; }
            for (int i = 0; i < playerCount; i++)
            {
                var p = players[i];
                if (p == null || !p.active || p.dead) continue;
                if (Mathf.Abs(p.x - powerup.x) < 0.72f && Mathf.Abs(p.y - powerup.y) < 0.72f)
                {
                    ApplyPowerup(p, powerup.type);
                    return;
                }
            }
        }

        // ==================== 粒子 / 特效 ====================
        void ClearFx()
        {
            particles.Clear();
            floatTexts.Clear();
            scorePops.Clear();
            explosions.Clear();
            muzzles.Clear();
        }

        void EmitBurst(float x, float y, int count, Color32[] colors, float speed, float size, float life, float gravity)
        {
            if (colors == null || colors.Length == 0) return;
            for (int i = 0; i < count; i++)
            {
                float ang = Random.value * Mathf.PI * 2f;
                float sp = speed * Random.Range(0.25f, 1.05f);
                var c = colors[Random.Range(0, colors.Length)];
                particles.Add(new Particle
                {
                    x = x, y = y, vx = Mathf.Cos(ang) * sp, vy = Mathf.Sin(ang) * sp - speed * 0.18f,
                    life = life * Random.Range(0.55f, 1.05f), maxLife = life,
                    size = size * Random.Range(0.55f, 1.15f), color = c, gravity = gravity
                });
            }
            if (particles.Count > 320) particles.RemoveRange(0, particles.Count - 320);
        }

        void EmitRing(float x, float y, int count, float speed, Color32[] colors, float size, float life)
        {
            if (colors == null || colors.Length == 0) return;
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.15f, 0.15f);
                float sp = speed * Random.Range(0.7f, 1.15f);
                particles.Add(new Particle
                {
                    x = x, y = y, vx = Mathf.Cos(ang) * sp, vy = Mathf.Sin(ang) * sp,
                    life = life * Random.Range(0.75f, 1.1f), maxLife = life,
                    size = size * Random.Range(0.7f, 1.1f), color = colors[i % colors.Length], gravity = 1.2f
                });
            }
            if (particles.Count > 320) particles.RemoveRange(0, particles.Count - 320);
        }

        void UpdateFx(float dt)
        {
            for (int i = explosions.Count - 1; i >= 0; i--)
            {
                var ex = explosions[i];
                ex.t += dt;
                if (ex.t >= ex.dur) explosions.RemoveAt(i);
                else explosions[i] = ex;
            }
            for (int i = muzzles.Count - 1; i >= 0; i--)
            {
                var m = muzzles[i];
                m.t += dt;
                if (m.t >= m.dur) muzzles.RemoveAt(i);
                else muzzles[i] = m;
            }
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var p = particles[i];
                p.x += p.vx * dt; p.y += p.vy * dt;
                p.vy += p.gravity * dt;
                p.vx *= 1f - Mathf.Min(0.9f, dt * 2.2f);
                p.life -= dt;
                if (p.life <= 0f) particles.RemoveAt(i);
                else particles[i] = p;
            }
            for (int i = floatTexts.Count - 1; i >= 0; i--)
            {
                var f = floatTexts[i];
                f.t += dt;
                if (f.t >= f.dur) floatTexts.RemoveAt(i);
                else floatTexts[i] = f;
            }
            for (int i = scorePops.Count - 1; i >= 0; i--)
            {
                var sp = scorePops[i];
                sp.t += dt;
                if (sp.t >= sp.dur) scorePops.RemoveAt(i);
                else scorePops[i] = sp;
            }
        }
    }
}

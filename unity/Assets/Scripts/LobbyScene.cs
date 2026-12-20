using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>
    /// 大厅 3D 舞台（参考《跑跑卡丁车：漂移》的明亮樱花广场）：
    /// 柔和晴空 + 粉色樱花树 + 花坛 / 栅栏 / 路灯 / 遮阳伞 + 远景城市 + 角色与卡丁车停在青色光环上 + 飘落花瓣。
    /// </summary>
    public class LobbyScene : MonoBehaviour
    {
        public Transform root;
        private Transform actorRoot;
        private Transform character;
        private float baseCharYaw = 26f;
        private float t;
        private bool built;

        private static Color C(float r, float g, float b) => new Color(r, g, b, 1f);
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static void P(MeshBuilder mb, Matrix4x4 f, Mesh shape, float x, float y, float z, float sx, float sy, float sz, Color col, float rx = 0f, float ry = 0f, float rz = 0f)
        {
            mb.AddRaw(shape, f * Matrix4x4.TRS(V(x, y, z), Quaternion.Euler(rx, ry, rz), V(sx, sy, sz)), col);
        }

        private static void Tube(MeshBuilder mb, Matrix4x4 f, Color col, float radius, params Vector3[] pts)
        {
            var sm = MeshKit.Curve(pts, 4);
            var wp = new Vector3[sm.Length];
            for (int i = 0; i < sm.Length; i++) wp[i] = f.MultiplyPoint3x4(sm[i]);
            mb.AddTube(wp, new[] { radius }, 9, col, true);
        }

        public void Build()
        {
            if (built) return;
            built = true;
            root = new GameObject("LobbyRoot").transform;
            root.SetParent(transform, false);
            BuildStatic();
            BuildPetals();
            Show(false);
        }

        public void Show(bool on)
        {
            if (root != null) root.gameObject.SetActive(on);
        }

        // ==================== 场景搭建 ====================
        private void BuildStatic()
        {
            var toon = new MeshBuilder();
            var glow = new MeshBuilder();
            Color trunk = C(0.4f, 0.25f, 0.22f), trunkD = C(0.3f, 0.19f, 0.19f);
            Color[] pinks = { C(0.98f, 0.58f, 0.76f), C(1f, 0.7f, 0.82f), C(0.95f, 0.48f, 0.7f), C(1f, 0.64f, 0.78f) };

            // 草地 + 圆形广场
            var disc = MeshKit.Lathe("flatdisc", new[] { new Vector2(0.0006f, 0f), new Vector2(1f, 0f) }, 44, 1);
            var blob = MeshKit.Blob();
            toon.AddRaw(disc, Matrix4x4.TRS(V(0f, -0.04f, -4f), Quaternion.identity, new Vector3(46f, 1f, 42f)), C(0.4f, 0.64f, 0.42f));
            toon.AddRaw(disc, Matrix4x4.TRS(V(0.06f, 0f, 0.15f), Quaternion.identity, new Vector3(8.6f, 1f, 8.6f)), C(0.44f, 0.5f, 0.66f));
            toon.AddRaw(disc, Matrix4x4.TRS(V(0.06f, 0.012f, 0.15f), Quaternion.identity, new Vector3(7.0f, 1f, 7.0f)), C(0.56f, 0.62f, 0.78f));
            // 路缘
            P(toon, Matrix4x4.identity, MeshKit.Torus(8.6f, 0.12f, 44, 8), 0.06f, 0.09f, 0.15f, 1f, 1f, 1f, C(0.82f, 0.84f, 0.92f));
            P(toon, Matrix4x4.identity, MeshKit.Torus(7.0f, 0.06f, 40, 6), 0.06f, 0.05f, 0.15f, 1f, 1f, 1f, C(0.4f, 0.78f, 0.92f));

            // 角色 / 卡丁车脚下的青色光环
            P(glow, Matrix4x4.identity, MeshKit.Torus(2.35f, 0.055f, 44, 8), 0.06f, 0.045f, 0.18f, 1f, 1f, 1f, C(0.32f, 0.9f, 1f));
            P(glow, Matrix4x4.identity, MeshKit.Torus(2.75f, 0.025f, 44, 6), 0.06f, 0.04f, 0.18f, 1f, 1f, 1f, C(0.5f, 0.95f, 1f));

            // 樱花树（近景 2 棵大树 + 中景若干）
            BlossomTree(toon, V(-6.2f, 0f, -3.8f), 1.22f, 1, pinks, trunk, trunkD);
            BlossomTree(toon, V(6.6f, 0f, -4.8f), 1.05f, 3, pinks, trunk, trunkD);
            BlossomTree(toon, V(-10.2f, 0f, -6.6f), 1.18f, 5, pinks, trunk, trunkD);
            BlossomTree(toon, V(10.4f, 0f, -7.4f), 1.08f, 2, pinks, trunk, trunkD);
            BlossomTree(toon, V(0.6f, 0f, -11.4f), 0.92f, 4, pinks, trunk, trunkD);
            BlossomTree(toon, V(-5.4f, 0f, -12.0f), 0.88f, 0, pinks, trunk, trunkD);
            BlossomTree(toon, V(7.0f, 0f, -12.8f), 0.84f, 6, pinks, trunk, trunkD);

            // 花坛小花（草地边缘）
            for (int i = 0; i < 46; i++)
            {
                float a = i * 2.399f;
                float r = 9.6f + (i % 5) * 0.72f;
                float x = 0.06f + Mathf.Cos(a) * r, z = 0.15f + Mathf.Sin(a) * r * 0.85f;
                if (z > 2.6f) continue;
                Color[] fc = { C(1f, 0.98f, 0.95f), C(1f, 0.72f, 0.82f), C(1f, 0.9f, 0.5f), C(0.86f, 0.76f, 1f) };
                float s = 0.2f + (i % 4) * 0.07f;
                P(toon, Matrix4x4.identity, blob, x, 0.12f, z, s * 1.5f, s, s * 1.5f, C(0.4f, 0.68f, 0.42f));
                P(toon, Matrix4x4.identity, blob, x, 0.3f, z, s, s * 0.8f, s, fc[i % fc.Length]);
            }

            // 白色云朵（高处）
            var cloudCol = C(0.9f, 0.93f, 0.99f);
            Vector3[] cloudPos = { V(-18f, 13f, -30f), V(15f, 15f, -31f), V(-2f, 17f, -34f), V(-28f, 15f, -33f), V(28f, 12f, -28f) };
            for (int i = 0; i < cloudPos.Length; i++)
            {
                float s = 5.5f + (i % 3) * 1.8f;
                P(toon, Matrix4x4.identity, blob, cloudPos[i].x, cloudPos[i].y, cloudPos[i].z, s * 1.9f, s * 0.82f, s, cloudCol);
                P(toon, Matrix4x4.identity, blob, cloudPos[i].x + s * 0.9f, cloudPos[i].y + 0.4f, cloudPos[i].z, s * 1.1f, s * 0.66f, s * 0.8f, cloudCol);
                P(toon, Matrix4x4.identity, blob, cloudPos[i].x - s * 0.9f, cloudPos[i].y - 0.2f, cloudPos[i].z, s * 1.0f, s * 0.6f, s * 0.8f, cloudCol);
            }
            Spawn("LobbyToon", toon, TrackBuilder.ToonVertexMat());
            Spawn("LobbyGlow", glow, TrackBuilder.GlowVertexMat());

            // 光环下的柔光圆盘（半透明）
            var discMb = new MeshBuilder();
            discMb.AddRaw(disc, Matrix4x4.TRS(V(0.06f, 0.03f, 0.18f), Quaternion.identity, new Vector3(2.75f, 1f, 2.75f)), Color.white);
            var dgo = new GameObject("RingGlow");
            dgo.transform.SetParent(root, false);
            dgo.AddComponent<MeshFilter>().sharedMesh = discMb.Build("RingGlow");
            var dmr = dgo.AddComponent<MeshRenderer>();
            dmr.sharedMaterial = TrackBuilder.SpriteMaterial(null, new Color(0.38f, 0.9f, 1f, 0.16f));
            dmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dmr.receiveShadows = false;

            // 远景城市天际线（Kenney City Kit，淡蓝雾化）
            string[] bModels = { "building-n", "building-e", "building-skyscraper-a", "building-k", "building-skyscraper-c", "building-h", "building-skyscraper-b", "building-fin", "building-d", "building-skyscraper-e", "building-b", "building-g" };
            string[] bTex = { "colormap.png", "variation-a.png", "variation-b.png" };
            Color cityTint = new Color(1.28f, 1.32f, 1.42f, 1f);
            for (int i = 0; i < 14; i++)
            {
                string mdl = bModels[i % bModels.Length].Replace("building-fin", "building-f");
                float x = -33f + i * 5.0f + (i % 2) * 1.3f;
                float z = -36f - (i * 7 % 10);
                float size = 11f + (i * 5 % 12);
                float rotY = 180f + ((i * 37) % 26) - 13f;
                KenneyLib.Spawn("City", mdl, root, new Vector3(x, 0f, z), Quaternion.Euler(0f, rotY, 0f), size, bTex[i % bTex.Length], cityTint, 0.18f, 0.22f);
            }

            // Kenney 道具：路灯 / 遮阳伞 / 摊位 / 旗帜
            KenneyLib.Spawn("Town", "lantern", root, new Vector3(-5.4f, 0f, -2.2f), Quaternion.Euler(0f, 24f, 0f), 3.6f, "colormap.png", null, 0.3f, 0.22f);
            KenneyLib.Spawn("Town", "lantern", root, new Vector3(5.2f, 0f, -3.0f), Quaternion.Euler(0f, -18f, 0f), 3.6f, "colormap.png", null, 0.3f, 0.22f);
            KenneyLib.Spawn("City", "detail-parasol-a", root, new Vector3(4.4f, 0f, -6.6f), Quaternion.Euler(0f, 20f, 0f), 2.4f, "variation-a.png", null, 0.3f, 0.22f);
            KenneyLib.Spawn("City", "detail-parasol-a", root, new Vector3(-6.8f, 0f, -6.2f), Quaternion.Euler(0f, -15f, 0f), 2.4f, "variation-b.png", null, 0.3f, 0.22f);
            KenneyLib.Spawn("Town", "stall-red", root, new Vector3(9.8f, 0f, -11.2f), Quaternion.Euler(0f, -30f, 0f), 3.2f, "colormap.png", null, 0.3f, 0.22f);
            KenneyLib.Spawn("Racing", "flagRed", root, new Vector3(-8.2f, 0f, -3.2f), Quaternion.Euler(0f, 24f, 0f), 3.8f);
            KenneyLib.Spawn("Racing", "flagGreen", root, new Vector3(8.4f, 0f, -4.0f), Quaternion.Euler(0f, -24f, 0f), 3.8f);
        }

        private void BlossomTree(MeshBuilder mb, Vector3 basePos, float scale, int seed, Color[] pinks, Color trunk, Color trunkD)
        {
            var f = Matrix4x4.TRS(basePos, Quaternion.Euler(0f, seed * 47f, 0f), Vector3.one * scale);
            Tube(mb, f, trunk, 0.44f, V(0f, 0f, 0f), V(0.18f, 1.0f, 0.04f), V(0.5f, 2.0f, 0.1f), V(1.0f, 2.85f, 0.2f));
            Tube(mb, f, trunk, 0.22f, V(0.42f, 1.9f, 0.08f), V(1.3f, 2.7f, 0.4f), V(2.1f, 3.25f, 0.5f));
            Tube(mb, f, trunk, 0.2f, V(-0.05f, 2.05f, 0.05f), V(-0.9f, 2.85f, -0.2f), V(-1.6f, 3.55f, -0.3f));
            Tube(mb, f, trunk, 0.18f, V(0.55f, 2.3f, 0.1f), V(0.5f, 3.3f, 0.3f), V(0.35f, 4.1f, 0.4f));
            Tube(mb, f, trunkD, 0.09f, V(1.25f, 2.65f, 0.38f), V(1.7f, 2.55f, 0.9f), V(2.05f, 2.75f, 1.15f));
            // 花团
            Puff(mb, f, 2.35f, 3.75f, 0.55f, 3.3f, pinks[seed % 4]);
            Puff(mb, f, -1.75f, 4.05f, -0.25f, 3.0f, pinks[(seed + 1) % 4]);
            Puff(mb, f, 0.35f, 4.75f, 0.4f, 3.5f, pinks[(seed + 2) % 4]);
            Puff(mb, f, 1.05f, 3.85f, 1.35f, 2.6f, pinks[(seed + 3) % 4]);
            Puff(mb, f, -0.55f, 3.55f, 1.15f, 2.7f, pinks[seed % 4]);
            Puff(mb, f, 2.95f, 3.2f, -0.2f, 2.2f, pinks[(seed + 1) % 4]);
            Puff(mb, f, -0.9f, 4.9f, -0.6f, 2.3f, pinks[(seed + 2) % 4]);
        }

        private void Puff(MeshBuilder mb, Matrix4x4 f, float x, float y, float z, float s, Color c)
        {
            P(mb, f, MeshKit.Blob(), x, y, z, s * 1.15f, s * 0.9f, s * 1.1f, c);
            P(mb, f, MeshKit.Blob(), x - s * 0.28f, y + s * 0.24f, z + s * 0.18f, s * 0.62f, s * 0.52f, s * 0.6f, Color.Lerp(c, Color.white, 0.42f));
            P(mb, f, MeshKit.Blob(), x + s * 0.38f, y + s * 0.1f, z - s * 0.15f, s * 0.55f, s * 0.46f, s * 0.55f, Color.Lerp(c, Color.white, 0.2f));
        }

        private void Spawn(string name, MeshBuilder mb, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.Build(name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private void BuildPetals()
        {
            var go = new GameObject("Petals");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, 4.6f, 0.5f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5.5f, 8.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.22f);
            main.startColor = new Color(1f, 0.78f, 0.88f, 0.95f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 90;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.012f;
            var em = ps.emission; em.enabled = true; em.rateOverTime = 8f;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(16f, 2f, 9f); sh.position = new Vector3(0f, 1.6f, -1.5f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.55f; noise.frequency = 0.22f; noise.scrollSpeed = 0.25f; noise.damping = true;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = 1.1f;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.mainTexture = Resources.Load<Texture2D>("UI/petal");
            rend.material = mat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            rend.sortMode = ParticleSystemSortMode.Distance;
            ps.Play(true);
        }

        // ==================== 角色与卡丁车 ====================
        public void RefreshActor(int charIndex)
        {
            if (root == null) return;
            if (actorRoot != null) Destroy(actorRoot.gameObject);
            actorRoot = new GameObject("Actor").transform;
            actorRoot.SetParent(root, false);
            actorRoot.localPosition = new Vector3(0.06f, 0f, 0.2f);
            Color team = GameData.KartColors[charIndex % GameData.KartColors.Length];

            // 全身 Q 版角色
            var cgo = new GameObject("Chibi");
            cgo.transform.SetParent(actorRoot, false);
            cgo.transform.localPosition = new Vector3(-0.72f, 0f, 0.42f);
            cgo.transform.localRotation = Quaternion.Euler(0f, baseCharYaw, 0f);
            cgo.transform.localScale = Vector3.one * 0.84f;
            cgo.AddComponent<MeshFilter>().sharedMesh = KartFactory.BuildChibi(team);
            var cmr = cgo.AddComponent<MeshRenderer>();
            cmr.sharedMaterial = TrackBuilder.ToonDriverMat();
            cmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cmr.receiveShadows = false;
            character = cgo.transform;

            // 卡丁车（Kenney Toy Car Kit，与比赛内同款配色）
            var vd = KartFactory.VehicleAt(charIndex);
            Color tint = Color.Lerp(Color.white, vd.tintCol, vd.tint);
            var rig = KenneyLib.SpawnVehicle(vd.model, vd.tex, actorRoot, tint, vd.length * 1.02f);
            if (rig != null && rig.root != null)
            {
                rig.root.transform.localPosition = new Vector3(0.84f, 0f, -0.06f);
                rig.root.transform.localRotation = Quaternion.Euler(0f, -32f, 0f);
            }
            else
            {
                var kgo = new GameObject("KartFallback");
                kgo.transform.SetParent(actorRoot, false);
                kgo.transform.localPosition = new Vector3(0.84f, 0f, -0.06f);
                kgo.transform.localRotation = Quaternion.Euler(0f, -32f, 0f);
                kgo.AddComponent<MeshFilter>().sharedMesh = KartFactory.BuildBody(team);
                var kmr = kgo.AddComponent<MeshRenderer>();
                kmr.sharedMaterial = TrackBuilder.ToonVertexMat();
                kmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                kmr.receiveShadows = false;
            }
        }

        public void UpdateCamera(Camera cam, float dt)
        {
            if (cam == null) return;
            t += dt;
            float sway = Mathf.Sin(t * 0.33f) * 0.16f;
            float swayY = Mathf.Sin(t * 0.47f) * 0.05f;
            Vector3 pos = new Vector3(2.0f + sway, 2.38f + swayY, 8.7f);
            Vector3 target = new Vector3(-1.6f, 1.02f, -0.5f);
            cam.transform.position = pos;
            Quaternion want = Quaternion.LookRotation(target - pos, Vector3.up);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, want, 1f - Mathf.Exp(-dt * 4f));
            cam.fieldOfView = 39f;
        }

        private void Update()
        {
            if (root == null || !root.gameObject.activeSelf) return;
            if (character != null)
            {
                float b = Mathf.Sin(Time.time * 1.8f);
                character.localPosition = new Vector3(-0.72f, 0.012f + b * 0.022f, 0.42f);
                character.localRotation = Quaternion.Euler(0f, baseCharYaw + Mathf.Sin(Time.time * 0.8f) * 5f, Mathf.Sin(Time.time * 1.1f) * 1.4f);
            }
        }
    }
}

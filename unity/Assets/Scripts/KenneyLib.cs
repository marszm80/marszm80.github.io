using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>
    /// Kenney.nl 免费 CC0 3D 资源加载器：统一归一化尺寸与落地偏移、替换为 Toon 材质（贴图套件 / 多材质取色套件），
    /// 并为玩具车模型建立可独立滚动 / 转向的车轮枢轴。
    /// </summary>
    public static class KenneyLib
    {
        public class VehicleRig
        {
            public GameObject root;
            public Transform[] spin;
            public Transform[] steer;
            public float length, width, height;
        }

        private static readonly Dictionary<string, Texture2D> TexCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Color> MatColors = BuildColorTable();

        private static Dictionary<string, Color> BuildColorTable()
        {
            // 多材质套件（Racing Kit）材质名 → 颜色（取自套件 MTL 的 Kd）
            return new Dictionary<string, Color>
            {
                { "grey", new Color(0.945f, 0.949f, 0.965f) }, { "red", new Color(0.91f, 0.333f, 0.325f) },
                { "white", new Color(1f, 1f, 1f) }, { "road", new Color(0.267f, 0.267f, 0.267f) },
                { "cartire", new Color(0.267f, 0.31f, 0.4f) }, { "glass", new Color(0.298f, 0.376f, 0.467f) },
                { "grass", new Color(0.302f, 0.561f, 0.431f) }, { "bark", new Color(0.831f, 0.655f, 0.424f) },
                { "pylon", new Color(0.961f, 0.725f, 0.259f) }, { "net", new Color(0.94f, 0.94f, 0.97f) },
                { "checkers", new Color(0.97f, 0.97f, 0.98f) }, { "tankco", new Color(0.94f, 0.94f, 0.97f) },
                { "wall", new Color(1f, 0.949f, 0.871f) }, { "sand", new Color(0.783f, 0.719f, 0.587f) },
                { "_defaultmat", new Color(0.9f, 0.9f, 0.93f) }
            };
        }

        private static string ColorKey(Color c)
        {
            return ((int)(Mathf.Clamp01(c.r) * 255f)).ToString("X2") + ((int)(Mathf.Clamp01(c.g) * 255f)).ToString("X2")
                 + ((int)(Mathf.Clamp01(c.b) * 255f)).ToString("X2");
        }

        public static Texture2D KitTex(string kit, string file)
        {
            string k = kit + "/" + file;
            if (TexCache.TryGetValue(k, out var t)) return t;
            string res = "Kenney3D/" + k;
            int dot = res.LastIndexOf('.');
            if (dot > res.LastIndexOf('/')) res = res.Substring(0, dot);   // Resources.Load 路径不带扩展名
            t = Resources.Load<Texture2D>(res);
            TexCache[k] = t;
            return t;
        }

        public static Color ColorFor(string matName, Color fallback)
        {
            if (string.IsNullOrEmpty(matName)) return fallback;
            string n = matName.ToLowerInvariant();
            int cut = n.IndexOf(" (");
            if (cut > 0) n = n.Substring(0, cut);
            return MatColors.TryGetValue(n, out var c) ? c : fallback;
        }

        private static Material KitMaterial(string kit, string texFile, Color tint, float spec, float rim)
        {
            var tex = KitTex(kit, texFile);
            if (tex == null) return null;
            return TrackBuilder.ToonTexture(tex, tint, "k3d_" + kit + "_" + texFile, spec, rim);
        }

        private static void ApplyMaterial(GameObject go, string kit, string texFile, Color tint, float spec, float rim)
        {
            var kitMat = KitMaterial(kit, texFile, tint, spec, rim);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (kitMat != null)
                {
                    var m = r.sharedMaterials;
                    for (int i = 0; i < m.Length; i++) m[i] = kitMat;
                    r.sharedMaterials = m;
                }
                else
                {
                    var m = r.sharedMaterials;
                    for (int i = 0; i < m.Length; i++)
                    {
                        string mn = m[i] != null ? m[i].name : "";
                        Color c = ColorFor(mn, new Color(0.82f, 0.82f, 0.88f));
                        m[i] = TrackBuilder.ToonMaterial(c, spec, rim);
                    }
                    r.sharedMaterials = m;
                }
            }
        }

        private static VehicleRig SpawnInternal(GameObject prefab, string kit, string model, Transform parent, Vector3 pos, Quaternion rot,
            float targetSize, string texFile, Color tint, float spec, float rim, float flipYaw, float yOffset, bool vehicle)
        {
            var rig = new VehicleRig();
            var root = new GameObject(model);
            var go = Object.Instantiate(prefab);
            go.name = model + "_m";
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0f, flipYaw, 0f);
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0)
            {
                Object.Destroy(go);
                rig.root = root;
                return rig;
            }
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            float dim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            float sc = targetSize / Mathf.Max(0.0001f, dim);
            go.transform.SetParent(root.transform, false);
            go.transform.localRotation = Quaternion.Euler(0f, flipYaw, 0f);
            go.transform.localScale = Vector3.one * sc;
            go.transform.localPosition = new Vector3(-b.center.x * sc, -b.min.y * sc + yOffset, -b.center.z * sc);
            rig.root = root;
            rig.length = b.size.z * sc;
            rig.width = b.size.x * sc;
            rig.height = b.size.y * sc;

            ApplyMaterial(go, kit, texFile, tint, spec, rim);

            if (vehicle)
            {
                var wheelRs = new List<Renderer>();
                foreach (var r in rs)
                    if (r.name.ToLowerInvariant().Contains("wheel")) wheelRs.Add(r);
                var spins = new List<Transform>();
                var steers = new List<Transform>();
                foreach (var wr in wheelRs)
                {
                    Vector3 wc = wr.bounds.center; // root 尚未移动且无旋转，世界坐标即 root 局部坐标
                    var steer = new GameObject("SteerPivot").transform;
                    steer.SetParent(root.transform, false);
                    steer.localPosition = wc;
                    var spin = new GameObject("SpinPivot").transform;
                    spin.SetParent(steer, false);
                    spin.localPosition = Vector3.zero;
                    wr.transform.SetParent(spin, true);
                    spins.Add(spin);
                    if (wc.z > 0f) steers.Add(steer);
                }
                rig.spin = spins.ToArray();
                rig.steer = steers.ToArray();
            }

            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = rot;
            return rig;
        }

        /// <summary>生成一个 Kenney 模型并按 targetSize（最长边）归一化；返回根物体，outHeight 为实际高度。</summary>
        public static GameObject Spawn(string kit, string model, Transform parent, Vector3 pos, Quaternion rot, float targetSize,
            out float outHeight, string texFile = "colormap.png", Color? tint = null, float spec = 0.34f, float rim = 0.22f, float flipYaw = 0f, float yOffset = 0f)
        {
            outHeight = 0f;
            var prefab = Resources.Load<GameObject>("Kenney3D/" + kit + "/" + model);
            if (prefab == null) return null;
            var rig = SpawnInternal(prefab, kit, model, parent, pos, rot, targetSize, texFile, tint ?? Color.white, spec, rim, flipYaw, yOffset, false);
            outHeight = rig.height;
            return rig.root;
        }

        public static GameObject Spawn(string kit, string model, Transform parent, Vector3 pos, Quaternion rot, float targetSize,
            string texFile = "colormap.png", Color? tint = null, float spec = 0.34f, float rim = 0.22f, float flipYaw = 0f, float yOffset = 0f)
        {
            return Spawn(kit, model, parent, pos, rot, targetSize, out _, texFile, tint, spec, rim, flipYaw, yOffset);
        }

        /// <summary>生成玩具车并建立车轮枢轴（朝向自动翻转 180° 以匹配 +Z 前进）。</summary>
        public static VehicleRig SpawnVehicle(string model, string texFile, Transform parent, Color tint, float targetLength, float spec = 0.42f, float rim = 0.24f)
        {
            var prefab = Resources.Load<GameObject>("Kenney3D/ToyCar/" + model);
            if (prefab == null) return null;
            return SpawnInternal(prefab, "ToyCar", model, parent, Vector3.zero, Quaternion.identity, targetLength, texFile, tint, spec, rim, 180f, 0f, true);
        }
    }
}

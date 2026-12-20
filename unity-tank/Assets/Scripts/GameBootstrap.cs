using UnityEngine;

namespace Marszm80.SteelVanguard
{
    /// <summary>无需配置场景：任意空场景运行时都会自动创建完整的游戏对象。</summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Object.FindObjectOfType<TankGame>() != null) return;
            var go = new GameObject("SteelVanguard_Game");
            go.AddComponent<TankGame>();
        }
    }
}

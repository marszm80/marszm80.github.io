using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>无需配置场景：任意空场景运行时都会自动创建完整的游戏对象。</summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Object.FindObjectOfType<GameManager>() != null) return;
            var go = new GameObject("StarSugarRush_Game");
            go.AddComponent<GameManager>();
        }
    }
}

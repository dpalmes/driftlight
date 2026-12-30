using UnityEngine;

namespace Driftlight
{
    /// <summary>
    /// Every tuning number in one asset, so balance changes never touch code.
    /// Lives at Assets/Resources/GameConfig.asset; edit it in the Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "Driftlight/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("Player movement")]
        public float moveSpeed = 9f;
        public float acceleration = 55f;
        public float dashSpeed = 28f;
        public float dashDuration = 0.16f;
        public float dashCooldown = 0.85f;

        [Header("Light (your health)")]
        public float maxLight = 100f;
        public float startLight = 85f;
        [Tooltip("Light lost per second just by existing.")]
        public float drainPerSecond = 3.5f;
        public float emberLight = 13f;
        public float shadeHitDrain = 24f;
        [Tooltip("Light gained for dashing through a shade: rewards aggression over kiting.")]
        public float dashKillLight = 3f;
        [Tooltip("Invulnerability after being hit, in seconds.")]
        public float hitGrace = 0.8f;
        public float minLightRadius = 3f;
        public float maxLightRadius = 12f;

        [Header("Arena")]
        public float arenaRadius = 22f;

        [Header("Embers")]
        public int maxEmbers = 7;
        public float emberSpawnInterval = 1.3f;

        [Header("Shades")]
        public int shadePoolSize = 90;
        public float shadeBaseSpeed = 3.8f;
        public float shadeSpeedPerMinute = 2.2f;
        public float shadeRadius = 0.6f;
        public float separationRadius = 1.5f;
    }
}

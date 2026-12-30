using UnityEngine;

namespace Driftlight
{
    /// <summary>
    /// Pure game rules with no scene dependencies, so they can be reasoned about
    /// (and unit tested) apart from MonoBehaviours.
    /// </summary>
    public static class Difficulty
    {
        /// <summary>Seconds between shade spawns: starts relaxed, floors at a frantic 0.22s.</summary>
        public static float SpawnInterval(float elapsed) => Mathf.Max(0.22f, 2.0f - elapsed * 0.028f);

        public static float ShadeSpeed(GameConfig c, float elapsed) =>
            c.shadeBaseSpeed + c.shadeSpeedPerMinute * (elapsed / 60f);

        /// <summary>Shades arrive in small packs later on, so the arena fills in bursts, not a trickle.</summary>
        public static int PackSize(float elapsed) => 1 + Mathf.FloorToInt(elapsed / 40f);
    }

    /// <summary>The player's light: it is both health and how far you can see.</summary>
    public sealed class LightMeter
    {
        readonly GameConfig _c;
        public float Value { get; private set; }

        public LightMeter(GameConfig config)
        {
            _c = config;
            Value = config.startLight;
        }

        public float Normalized => Value / _c.maxLight;
        public bool IsOut => Value <= 0f;

        /// <summary>Radius eases in, so the last third of your light feels claustrophobic.</summary>
        public float Radius => Mathf.Lerp(_c.minLightRadius, _c.maxLightRadius, Mathf.Sqrt(Normalized));

        public void Add(float amount) => Value = Mathf.Clamp(Value + amount, 0f, _c.maxLight);
    }
}

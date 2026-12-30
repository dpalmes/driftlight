using UnityEngine;

namespace Driftlight
{
    public sealed class Player : MonoBehaviour
    {
        GameConfig _c;
        Vector3 _velocity;
        Vector3 _dashDir;
        float _dashTimer;
        float _cooldownTimer;
        float _graceTimer;
        Light _light;
        Renderer _core;

        public LightMeter Meter { get; private set; }
        public bool IsDashing => _dashTimer > 0f;
        public bool IsVulnerable => !IsDashing && _graceTimer <= 0f;
        public float DashReady01 => 1f - Mathf.Clamp01(_cooldownTimer / _c.dashCooldown);
        public float Radius => 0.5f;

        public void Init(GameConfig config, Light light, Renderer core)
        {
            _c = config;
            _light = light;
            _core = core;
            ResetState();
        }

        public void ResetState()
        {
            transform.position = Vector3.zero;
            _velocity = Vector3.zero;
            _dashTimer = _cooldownTimer = _graceTimer = 0f;
            Meter = new LightMeter(_c);
        }

        public void Tick(float dt, Vector2 move, bool dashPressed)
        {
            var wish = new Vector3(move.x, 0f, move.y);
            if (wish.sqrMagnitude > 1f) wish.Normalize();

            _cooldownTimer -= dt;
            _graceTimer -= dt;

            if (dashPressed && _cooldownTimer <= 0f)
            {
                // Dash where you're steering; if idle, dash the way you were drifting.
                _dashDir = wish.sqrMagnitude > 0.01f ? wish.normalized
                         : _velocity.sqrMagnitude > 0.01f ? _velocity.normalized
                         : Vector3.forward;
                _dashTimer = _c.dashDuration;
                _cooldownTimer = _c.dashCooldown;
            }

            if (IsDashing)
            {
                _dashTimer -= dt;
                _velocity = _dashDir * _c.dashSpeed;
                if (!IsDashing) _velocity = _dashDir * _c.moveSpeed; // carry momentum out of the dash
            }
            else
            {
                _velocity = Vector3.MoveTowards(_velocity, wish * _c.moveSpeed, _c.acceleration * dt);
            }

            var pos = transform.position + _velocity * dt;
            // Soft arena wall: clamp to the circle and kill outward velocity.
            float limit = _c.arenaRadius - Radius;
            if (pos.sqrMagnitude > limit * limit)
            {
                var n = pos.normalized;
                pos = n * limit;
                _velocity -= n * Mathf.Max(0f, Vector3.Dot(_velocity, n));
            }
            transform.position = pos;

            Meter.Add(-_c.drainPerSecond * dt);
            UpdateVisuals();
        }

        public void TakeHit()
        {
            Meter.Add(-_c.shadeHitDrain);
            _graceTimer = _c.hitGrace;
        }

        void UpdateVisuals()
        {
            float flicker = 1f + Mathf.Sin(Time.time * 23f) * 0.02f + Mathf.Sin(Time.time * 7f) * 0.03f;
            _light.range = Meter.Radius * 1.5f * flicker;
            _light.intensity = Mathf.Lerp(1.2f, 3.2f, Meter.Normalized);

            // Blink while invulnerable after a hit; stretch while dashing.
            _core.enabled = _graceTimer <= 0f || Mathf.Repeat(_graceTimer, 0.12f) > 0.06f;
            transform.localScale = IsDashing ? new Vector3(0.7f, 0.7f, 1.4f) : Vector3.one;
            if (_velocity.sqrMagnitude > 0.1f) transform.rotation = Quaternion.LookRotation(_velocity);
        }
    }
}

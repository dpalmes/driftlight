using System.Collections.Generic;
using UnityEngine;

namespace Driftlight
{
    /// <summary>A shadow creature: seeks the player, keeps its distance from its pack.</summary>
    public sealed class Shade : MonoBehaviour
    {
        Vector3 _velocity;
        float _phase;

        public void Spawn(Vector3 position)
        {
            transform.position = position;
            _velocity = Vector3.zero;
            _phase = Random.value * 10f;
        }

        public void Tick(float dt, Vector3 target, float speed, IReadOnlyList<Shade> pack, float separationRadius)
        {
            var pos = transform.position;
            var seek = target - pos;
            seek.y = 0f;
            var desired = seek.normalized * speed;

            // Separation keeps the pack from collapsing into one blob, which is
            // what makes them read as a crowd and lets the player thread gaps.
            Vector3 push = Vector3.zero;
            float r2 = separationRadius * separationRadius;
            for (int i = 0; i < pack.Count; i++)
            {
                var other = pack[i];
                if (other == this) continue;
                var away = pos - other.transform.position;
                away.y = 0f;
                float d2 = away.sqrMagnitude;
                if (d2 < r2 && d2 > 0.0001f) push += away / d2;
            }

            desired += push * speed;
            _velocity = Vector3.Lerp(_velocity, desired, 3.5f * dt);
            pos += _velocity * dt;
            pos.y = 0.5f + Mathf.Sin(Time.time * 3f + _phase) * 0.12f;
            transform.position = pos;
            if (_velocity.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(new Vector3(_velocity.x, 0f, _velocity.z));
        }
    }
}

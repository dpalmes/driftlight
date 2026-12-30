using UnityEngine;

namespace Driftlight
{
    public sealed class Ember : MonoBehaviour
    {
        float _phase;

        public void Spawn(Vector3 position)
        {
            transform.position = position;
            _phase = Random.value * 10f;
        }

        void Update()
        {
            var p = transform.position;
            p.y = 0.6f + Mathf.Sin(Time.time * 2.5f + _phase) * 0.15f;
            transform.position = p;
            transform.Rotate(40f * Time.deltaTime, 90f * Time.deltaTime, 0f);
        }
    }
}

using UnityEngine;

namespace Driftlight
{
    /// <summary>
    /// Builds the whole scene from code and runs the game loop.
    ///
    /// There is no hand-authored scene content: the build's scene is empty and
    /// this bootstraps itself after it loads. That keeps the project diff-able
    /// in Git and means nothing breaks from a mis-wired Inspector reference.
    /// </summary>
    public sealed class Game : MonoBehaviour
    {
        enum Phase { Title, Playing, Over }

        const string BestKey = "driftlight.best";

        GameConfig _c;
        Phase _phase = Phase.Title;
        Player _player;
        Camera _cam;
        ObjectPool<Shade> _shades;
        ObjectPool<Ember> _embers;

        float _elapsed, _shadeTimer, _emberTimer, _shake, _overTimer;
        int _kills, _embersTaken, _best;

        public int Score => Mathf.FloorToInt(_elapsed * 10f) + _kills * 25 + _embersTaken * 5;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindAnyObjectByType<Game>() == null) new GameObject("Driftlight").AddComponent<Game>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            _c = Resources.Load<GameConfig>("GameConfig");
            if (_c == null) _c = ScriptableObject.CreateInstance<GameConfig>();
            _best = PlayerPrefs.GetInt(BestKey, 0);
            BuildWorld();
        }

        // ---------------------------------------------------------------- world

        static Material Mat(string name, Color fallback)
        {
            var m = Resources.Load<Material>("Materials/" + name);
            if (m != null) return m;
            // Editor play mode before the setup menu has run.
            m = new Material(Shader.Find("Standard")) { color = fallback };
            return m;
        }

        /// <summary>
        /// A mesh + renderer only. GameObject.CreatePrimitive would also add a
        /// collider, which drags in the physics module; collisions here are
        /// plain distance checks, so the build strips physics out entirely.
        /// Meshes come from Resources/Meshes, written by the editor setup step.
        /// </summary>
        static GameObject Primitive(PrimitiveType type, string name, Material mat, Transform parent = null)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = Resources.Load<Mesh>("Meshes/" + type);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        void BuildWorld()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.02f, 0.02f, 0.035f);
            // No sky reflections: the arena should be black wherever your light isn't.
            RenderSettings.reflectionIntensity = 0f;

            _cam = new GameObject("Camera").AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.016f, 0.016f, 0.03f);
            _cam.fieldOfView = 45f;
            _cam.transform.position = new Vector3(0f, 26f, -15f);
            _cam.transform.LookAt(Vector3.zero);

            var floor = Primitive(PrimitiveType.Cylinder, "Floor", Mat("Floor", new Color(0.12f, 0.12f, 0.16f)));
            floor.transform.localScale = new Vector3(_c.arenaRadius * 2f, 0.05f, _c.arenaRadius * 2f);
            floor.transform.position = new Vector3(0f, -0.05f, 0f);

            // Glowing posts on the rim: the only landmarks you can see in the dark.
            var rim = Mat("Rim", new Color(0.2f, 0.8f, 0.9f));
            const int posts = 56;
            for (int i = 0; i < posts; i++)
            {
                float a = i / (float)posts * Mathf.PI * 2f;
                var post = Primitive(PrimitiveType.Cube, "Post", rim);
                post.transform.position = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (_c.arenaRadius + 0.3f);
                post.transform.localScale = new Vector3(0.18f, i % 4 == 0 ? 0.9f : 0.4f, 0.18f);
            }

            var playerGo = new GameObject("Player");
            var core = Primitive(PrimitiveType.Sphere, "Core", Mat("Player", Color.white), playerGo.transform);
            core.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(playerGo.transform, false);
            light.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.82f, 0.55f);
            light.shadows = LightShadows.None;
            _player = playerGo.AddComponent<Player>();
            _player.Init(_c, light, core.GetComponent<Renderer>());

            var shadeMat = Mat("Shade", new Color(0.05f, 0.04f, 0.08f));
            var eyeMat = Mat("Eye", new Color(1f, 0.2f, 0.5f));
            _shades = new ObjectPool<Shade>(_c.shadePoolSize, () =>
            {
                var root = new GameObject("Shade");
                var body = Primitive(PrimitiveType.Sphere, "Body", shadeMat, root.transform);
                body.transform.localScale = new Vector3(1.1f, 1f, 1.25f);
                // Eyes glow even outside your light, so you can see them coming but not their size.
                for (int s = -1; s <= 1; s += 2)
                {
                    var eye = Primitive(PrimitiveType.Sphere, "Eye", eyeMat, root.transform);
                    eye.transform.localPosition = new Vector3(0.22f * s, 0.15f, 0.55f);
                    eye.transform.localScale = Vector3.one * 0.16f;
                }
                return root.AddComponent<Shade>();
            });

            var emberMat = Mat("Ember", new Color(1f, 0.7f, 0.2f));
            _embers = new ObjectPool<Ember>(_c.maxEmbers, () =>
            {
                var cube = Primitive(PrimitiveType.Cube, "Ember", emberMat);
                cube.transform.localScale = Vector3.one * 0.4f;
                return cube.AddComponent<Ember>();
            });
        }

        // ---------------------------------------------------------------- loop

        void StartRun()
        {
            _shades.ReleaseAll();
            _embers.ReleaseAll();
            _player.ResetState();
            _elapsed = _kills = _embersTaken = 0;
            _shadeTimer = 1.5f;
            _emberTimer = 0f;
            _phase = Phase.Playing;
        }

        void Update()
        {
            float dt = Time.deltaTime;

            if (_phase != Phase.Playing)
            {
                // Short lockout so a panicked dash at the moment of death doesn't skip the results.
                _overTimer -= dt;
                if (_overTimer <= 0f && GameInput.StartPressed()) StartRun();
                FollowCamera(dt);
                return;
            }

            _elapsed += dt;
            _player.Tick(dt, GameInput.Move(), GameInput.DashPressed());

            SpawnShades(dt);
            SpawnEmbers(dt);
            UpdateShades(dt);
            CollectEmbers();

            if (_player.Meter.IsOut) EndRun();
            FollowCamera(dt);
        }

        void SpawnShades(float dt)
        {
            _shadeTimer -= dt;
            if (_shadeTimer > 0f) return;
            _shadeTimer += Difficulty.SpawnInterval(_elapsed);

            // Packs enter together from one side of the arena, away from the player.
            float baseAngle = Random.value * Mathf.PI * 2f;
            for (int i = 0; i < Difficulty.PackSize(_elapsed); i++)
            {
                var shade = _shades.Get();
                if (shade == null) return;
                float a = baseAngle + (i - 0.5f) * 0.12f;
                var pos = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (_c.arenaRadius - 1f);
                if ((pos - _player.transform.position).sqrMagnitude < 100f) pos = -pos;
                shade.Spawn(pos);
            }
        }

        void SpawnEmbers(float dt)
        {
            _emberTimer -= dt;
            if (_emberTimer > 0f) return;
            _emberTimer = _c.emberSpawnInterval;

            var ember = _embers.Get();
            if (ember == null) return;
            Vector3 pos;
            int tries = 0;
            do
            {
                var p = Random.insideUnitCircle * (_c.arenaRadius * 0.85f);
                pos = new Vector3(p.x, 0.6f, p.y);
            } while ((pos - _player.transform.position).sqrMagnitude < 25f && ++tries < 8);
            ember.Spawn(pos);
        }

        void UpdateShades(float dt)
        {
            var playerPos = _player.transform.position;
            float speed = Difficulty.ShadeSpeed(_c, _elapsed);
            float hitDist = _c.shadeRadius + _player.Radius;
            var active = _shades.Active;

            for (int i = active.Count - 1; i >= 0; i--)
            {
                var shade = active[i];
                shade.Tick(dt, playerPos, speed, active, _c.separationRadius);

                var d = shade.transform.position - playerPos;
                d.y = 0f;
                if (d.sqrMagnitude > hitDist * hitDist) continue;

                if (_player.IsDashing)
                {
                    _shades.Release(shade);
                    _kills++;
                    _player.Meter.Add(_c.dashKillLight);
                    _shake = Mathf.Max(_shake, 0.15f);
                }
                else if (_player.IsVulnerable)
                {
                    // A shade spends itself on contact: each one is one hit, never a
                    // drain that sits on you until you're dead.
                    _shades.Release(shade);
                    _player.TakeHit();
                    _shake = 0.45f;
                }
            }
        }

        void CollectEmbers()
        {
            var playerPos = _player.transform.position;
            var active = _embers.Active;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var d = active[i].transform.position - playerPos;
                d.y = 0f;
                if (d.sqrMagnitude > 1.1f * 1.1f) continue;
                _embers.Release(active[i]);
                _embersTaken++;
                _player.Meter.Add(_c.emberLight);
            }
        }

        void EndRun()
        {
            _phase = Phase.Over;
            _overTimer = 0.8f;
            if (Score > _best)
            {
                _best = Score;
                PlayerPrefs.SetInt(BestKey, _best);
                PlayerPrefs.Save();
            }
        }

        void FollowCamera(float dt)
        {
            // Lead the camera slightly toward the arena centre so the rim stays in view.
            var target = _player.transform.position * 0.75f;
            var desired = target + new Vector3(0f, 26f, -15f);
            _cam.transform.position = Vector3.Lerp(_cam.transform.position, desired, 1f - Mathf.Exp(-5f * dt));

            if (_shake > 0f)
            {
                _cam.transform.position += Random.insideUnitSphere * _shake * 0.6f;
                _shake = Mathf.Max(0f, _shake - dt * 1.8f);
            }
        }

        // ---------------------------------------------------------------- HUD

        GUIStyle _big, _small;

        void OnGUI()
        {
            float s = Screen.height / 540f;
            _big ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _small ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            _big.fontSize = Mathf.RoundToInt(40 * s);
            _small.fontSize = Mathf.RoundToInt(15 * s);
            _small.normal.textColor = new Color(0.85f, 0.85f, 0.9f);

            if (_phase == Phase.Playing)
            {
                DrawBar(new Rect(16 * s, 16 * s, 220 * s, 10 * s), _player.Meter.Normalized, new Color(1f, 0.75f, 0.35f));
                DrawBar(new Rect(16 * s, 32 * s, 220 * s, 4 * s), _player.DashReady01, new Color(0.3f, 0.85f, 0.95f));
                var left = new GUIStyle(_small) { alignment = TextAnchor.UpperLeft };
                GUI.Label(new Rect(16 * s, 40 * s, 400 * s, 24 * s), $"SCORE {Score:0000}   BEST {_best:0000}", left);
                return;
            }

            var mid = new Rect(0, Screen.height * 0.5f - 90 * s, Screen.width, 60 * s);
            if (_phase == Phase.Title)
            {
                GUI.Label(mid, "DRIFTLIGHT", _big);
                GUI.Label(Offset(mid, 52 * s), "Your light is fading. Gather embers. Dash through the shades.", _small);
                GUI.Label(Offset(mid, 80 * s), "WASD / arrows to move · Space to dash", _small);
                GUI.Label(Offset(mid, 120 * s), "Click or press Space to begin", _small);
            }
            else
            {
                GUI.Label(mid, "THE DARK TOOK YOU", _big);
                GUI.Label(Offset(mid, 52 * s),
                    $"Score {Score}  ·  {_elapsed:0.0}s  ·  {_kills} shades  ·  {_embersTaken} embers", _small);
                GUI.Label(Offset(mid, 80 * s), Score >= _best ? "New best!" : $"Best {_best}", _small);
                GUI.Label(Offset(mid, 120 * s), "Click or press Space to go again", _small);
            }
        }

        static Rect Offset(Rect r, float y) => new Rect(r.x, r.y + y, r.width, r.height * 0.6f);

        static void DrawBar(Rect r, float t, Color fill)
        {
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.12f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = fill;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(t), r.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}

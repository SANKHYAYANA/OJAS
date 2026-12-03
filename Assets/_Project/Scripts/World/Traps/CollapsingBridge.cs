using Ojas.Core;
using Ojas.Player;
using Ojas.Systems;
using UnityEngine;

namespace Ojas.World.Traps
{
    /// <summary>
    /// Collapsing bridge (GDD 6.1): a row of tiles. Each tile Ojas steps on shakes (the warning) and then
    /// drops, so the bridge falls one tile at a time behind a moving player. Tiles return after a while and
    /// at once when Ojas respawns.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CollapsingBridge : MonoBehaviour
    {
        private const byte Idle = 0, Shaking = 1, Falling = 2, Gone = 3;
        private const float FallTime = 1f;

        [SerializeField] private TrapConfig config;
        [Tooltip("Tile colliders, left to right.")]
        [SerializeField] private BoxCollider2D[] tiles = System.Array.Empty<BoxCollider2D>();
        [Tooltip("Tile art, same order as the colliders.")]
        [SerializeField] private SpriteRenderer[] tileArt = System.Array.Empty<SpriteRenderer>();

        private byte[] state;
        private float[] timer;
        private float[] fallSpeed;
        private Vector3[] artHome;
        private Color[] artColor;

        private void Awake()
        {
            if (config == null) { Debug.LogError($"[CollapsingBridge] '{name}': TrapConfig is not assigned. Disabling.", this); enabled = false; return; }
            if (tiles.Length == 0 || tiles.Length != tileArt.Length) { Debug.LogError($"[CollapsingBridge] '{name}': Tiles and Tile Art must be filled and the same length. Disabling.", this); enabled = false; return; }

            int n = tiles.Length;
            state = new byte[n];
            timer = new float[n];
            fallSpeed = new float[n];
            artHome = new Vector3[n];
            artColor = new Color[n];
            for (int i = 0; i < n; i++)
            {
                artHome[i] = tileArt[i] != null ? tileArt[i].transform.localPosition : Vector3.zero;
                artColor[i] = tileArt[i] != null ? tileArt[i].color : Color.white;
            }
        }

        private void OnEnable()
        {
            OjasController.StoodOn += OnStoodOn;
            GameEvents.PlayerRespawned += OnPlayerRespawned;
        }

        private void OnDisable()
        {
            OjasController.StoodOn -= OnStoodOn;
            GameEvents.PlayerRespawned -= OnPlayerRespawned;
        }

        private void OnStoodOn(Collider2D ground)
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] != ground) continue;
                StartShake(i, 0f);
                // The next tile starts too, a moment later, so the collapse reads as a chain.
                if (i + 1 < tiles.Length) StartShake(i + 1, -config.bridgeChainDelay);
                return;
            }
        }

        private void StartShake(int i, float startTime)
        {
            if (state[i] != Idle) return;
            state[i] = Shaking;
            timer[i] = startTime;
            if (startTime >= 0f) AudioManager.PlayAt(GameSound.TrapShake, tiles[i].transform.position, 0.6f, 1.2f);
        }

        private void OnPlayerRespawned(Vector2 position)
        {
            for (int i = 0; i < tiles.Length; i++) Restore(i);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            for (int i = 0; i < tiles.Length; i++)
            {
                switch (state[i])
                {
                    case Shaking:
                        timer[i] += dt;
                        if (timer[i] < 0f) break; // chained tile waiting its turn
                        float a = config.bridgeShakeAmount;
                        SetArtPosition(i, artHome[i] + new Vector3(Mathf.Sin(timer[i] * 95f) * a, Mathf.Sin(timer[i] * 60f) * a * 0.5f, 0f));
                        if (timer[i] >= config.bridgeShakeTime)
                        {
                            state[i] = Falling;
                            timer[i] = 0f;
                            fallSpeed[i] = 0f;
                            tiles[i].enabled = false; // drops out from under Ojas after the warning
                            AudioManager.PlayAt(GameSound.BridgeTileFall, tiles[i].transform.position);
                        }
                        break;

                    case Falling:
                        timer[i] += dt;
                        fallSpeed[i] += config.bridgeFallGravity * dt;
                        if (tileArt[i] != null)
                        {
                            Transform art = tileArt[i].transform;
                            art.localPosition += new Vector3(0f, -fallSpeed[i] * dt, 0f);
                            art.Rotate(0f, 0f, (i % 2 == 0 ? 40f : -40f) * dt);
                            Color c = artColor[i];
                            c.a *= 1f - Mathf.Clamp01(timer[i] / FallTime);
                            tileArt[i].color = c;
                        }
                        if (timer[i] >= FallTime)
                        {
                            state[i] = Gone;
                            timer[i] = 0f;
                            if (tileArt[i] != null) tileArt[i].enabled = false;
                        }
                        break;

                    case Gone:
                        timer[i] += dt;
                        if (timer[i] >= config.bridgeRespawnTime) Restore(i);
                        break;
                }
            }
        }

        private void Restore(int i)
        {
            state[i] = Idle;
            timer[i] = 0f;
            tiles[i].enabled = true;
            if (tileArt[i] == null) return;
            tileArt[i].enabled = true;
            tileArt[i].color = artColor[i];
            tileArt[i].transform.localRotation = Quaternion.identity;
            SetArtPosition(i, artHome[i]);
        }

        private void SetArtPosition(int i, Vector3 localPosition)
        {
            if (tileArt[i] != null) tileArt[i].transform.localPosition = localPosition;
        }
    }
}

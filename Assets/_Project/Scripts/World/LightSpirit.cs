using Ojas.Player;
using Ojas.Systems;
using Ojas.World.Visual;
using UnityEngine;

namespace Ojas.World
{
    /// <summary>
    /// A trapped Light Spirit (GDD 5.13). Flickers inside its cage; when freed it circles Ojas for 2 s with
    /// a chirp, then rises into the sky and becomes a star on the camera-locked sky layer.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LightSpirit : MonoBehaviour
    {
        private enum Phase { Caged, Following, Rising, Star }

        [SerializeField] private SpriteRenderer body;
        [Tooltip("Shown when the spirit has become a star.")]
        [SerializeField] private SpriteRenderer star;
        [SerializeField] private ParticleSystem trail;
        [SerializeField, Min(0f)] private float followTime = 2f;
        [SerializeField, Min(0f)] private float orbitRadius = 0.9f;
        [SerializeField] private float orbitSpeed = 5f;
        [SerializeField, Min(0.1f)] private float followSharpness = 7f;
        [SerializeField, Min(0.1f)] private float riseSpeed = 7f;
        [Tooltip("How far above the screen centre the star settles, in units.")]
        [SerializeField] private float starHeightAboveCamera = 4.6f;

        private Phase phase;
        private float timer;
        private Vector3 localHome;
        private float baseAlpha;
        private bool chirpedTwice;

        private void Awake()
        {
            if (body == null) { Debug.LogError($"[LightSpirit] '{name}': Body is not assigned. Disabling.", this); enabled = false; return; }
            localHome = transform.localPosition;
            baseAlpha = body.color.a;
            if (star != null) star.enabled = false;
            if (trail != null) trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        /// <summary>Called by the cage when it breaks.</summary>
        public void Free()
        {
            if (phase != Phase.Caged) return;
            phase = Phase.Following;
            timer = 0f;
            transform.SetParent(null, true);
            SetAlpha(1f);
            if (trail != null) trail.Play();
            AudioManager.Play(GameSound.SpiritChirp);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            timer += dt;
            switch (phase)
            {
                case Phase.Caged:
                    // Faint flicker and bob: the hint that something is inside.
                    transform.localPosition = localHome + new Vector3(0f, Mathf.Sin(timer * 2.2f) * 0.05f, 0f);
                    SetAlpha(baseAlpha * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(timer * 3.1f))));
                    break;

                case Phase.Following:
                    OjasDamage player = OjasDamage.Instance;
                    if (player != null)
                    {
                        float angle = timer * orbitSpeed;
                        Vector3 target = player.transform.position + new Vector3(Mathf.Cos(angle) * orbitRadius, 0.6f + Mathf.Sin(angle) * orbitRadius * 0.5f, 0f);
                        transform.position = Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-followSharpness * dt));
                    }
                    if (!chirpedTwice && timer >= followTime * 0.6f)
                    {
                        chirpedTwice = true;
                        AudioManager.Play(GameSound.SpiritChirp, 0.7f, 1.2f);
                    }
                    if (timer >= followTime)
                    {
                        phase = Phase.Rising;
                        timer = 0f;
                        AudioManager.Play(GameSound.SpiritRise);
                    }
                    break;

                case Phase.Rising:
                    transform.position += new Vector3(Mathf.Sin(timer * 3f) * 0.6f * dt, riseSpeed * dt, 0f);
                    float s = Mathf.Lerp(1f, 0.5f, Mathf.Clamp01(timer / 1.5f));
                    transform.localScale = new Vector3(s, s, 1f);
                    Camera cam = Camera.main; // only during the short rise
                    if (cam == null || transform.position.y >= cam.transform.position.y + starHeightAboveCamera) BecomeStar();
                    break;

                case Phase.Star:
                    if (star != null)
                    {
                        Color c = star.color;
                        c.a = 0.65f + 0.35f * Mathf.Sin(timer * 2.4f + localHome.x);
                        star.color = c;
                    }
                    break;
            }
        }

        private void BecomeStar()
        {
            phase = Phase.Star;
            timer = 0f;
            Transform sky = ParallaxLayer.SkyAnchor;
            if (sky != null) transform.SetParent(sky, true);
            body.enabled = false;
            if (star != null) star.enabled = true;
            if (trail != null) trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void SetAlpha(float a)
        {
            Color c = body.color;
            c.a = a;
            body.color = c;
        }
    }
}

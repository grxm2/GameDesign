using UnityEngine;
using UnityEngine.Rendering;

namespace SkyIsle
{
    /// <summary>Blows sand toward the terrace until the far bank's plate latches.</summary>
    public sealed class RuinsSandstorm : MonoBehaviour
    {
        public WindStream headwind;
        public PuzzleLink latch;
        public Shader sandShader;

        ParticleSystem dust;
        Material dustMaterial;
        public bool Blowing => headwind.enabled;

        void Awake()
        {
            var plume = new GameObject("Blowing sand");
            plume.transform.SetParent(transform, false);
            plume.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            dust = plume.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = dust.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.68f, 1.24f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.2f, 7.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.8f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.53f, 0.29f, 0.16f, 0.67f),
                new Color(1f, 0.77f, 0.47f, 0.71f));
            main.maxParticles = 260;
            var emission = dust.emission;
            emission.rateOverTime = 150f;
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(3.3f, 2.6f, 0.9f);

            var fade = dust.colorOverLifetime;
            fade.enabled = true;
            var tint = new Gradient();
            tint.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.85f, 0.65f), new GradientAlphaKey(0f, 1f) });
            fade.color = tint;

            var renderer = dust.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2.6f;
            renderer.velocityScale = 0.21f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            dustMaterial = new Material(sandShader);
            renderer.sharedMaterial = dustMaterial;
            dust.Simulate(1.25f, true, true);
            dust.Play();
        }

        void Update()
        {
            if (!headwind.enabled || !latch.IsOn) return;
            headwind.enabled = false;
            headwind.GetComponent<Collider>().enabled = false;
            dust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        void OnDestroy()
        {
            if (dustMaterial) Destroy(dustMaterial);
        }
    }
}

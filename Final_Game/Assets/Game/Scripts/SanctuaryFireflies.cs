using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SanctuaryFireflies : MonoBehaviour
{
    [SerializeField] private Material particleMaterial;
    [SerializeField, Min(0f)] private float particlesPerSecond = 4f;

    private Material generatedMaterial;
    private Texture2D generatedTexture;

    private void Start()
    {
        Material material = particleMaterial != null ? particleMaterial : CreateMaterial();
        foreach (Transform anchor in GetComponentsInChildren<Transform>(true))
        {
            if (!anchor.name.StartsWith("Fireflies_Anchor_", StringComparison.Ordinal) ||
                anchor.GetComponent<ParticleSystem>() != null)
            {
                continue;
            }

            var particles = anchor.gameObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particles.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.8f, 5.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.085f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 36;

            var emission = particles.emission;
            emission.rateOverTime = particlesPerSecond;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.55f;

            var noise = particles.noise;
            noise.enabled = true;
            noise.strength = 0.19f;
            noise.frequency = 0.37f;
            noise.scrollSpeed = 0.41f;

            var gradient = new Gradient();
            gradient.SetKeys(
                new[] {
                    new GradientColorKey(new Color(0.72f, 1f, 0.57f), 0f),
                    new GradientColorKey(new Color(1f, 0.91f, 0.58f), 1f)
                },
                new[] {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.9f, 0.24f),
                    new GradientAlphaKey(0.32f, 0.58f),
                    new GradientAlphaKey(0.82f, 0.77f),
                    new GradientAlphaKey(0f, 1f)
                });
            var lifetime = particles.colorOverLifetime;
            lifetime.enabled = true;
            lifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            var particleRenderer = particles.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            if (material != null)
            {
                particleRenderer.sharedMaterial = material;
            }

            particles.Play();
        }
    }

    private Material CreateMaterial()
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            return null;
        }

        const int Size = 32;
        generatedTexture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        generatedTexture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                var offset = new Vector2((x + 0.5f) * 2f / Size - 1f, (y + 0.5f) * 2f / Size - 1f);
                float opacity = Mathf.Pow(Mathf.Max(0f, 1f - offset.magnitude), 2.3f);
                pixels[y * Size + x] = new Color(1f, 1f, 1f, opacity);
            }
        }

        generatedTexture.SetPixels(pixels);
        generatedTexture.Apply();
        generatedMaterial = new Material(shader) { mainTexture = generatedTexture };
        return generatedMaterial;
    }

    private void OnDestroy()
    {
        if (generatedMaterial != null)
        {
            Destroy(generatedMaterial);
        }
        if (generatedTexture != null)
        {
            Destroy(generatedTexture);
        }
    }
}

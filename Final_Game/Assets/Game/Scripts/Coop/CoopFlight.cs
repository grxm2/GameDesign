using System.Collections;
using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Shared "fling a player through the air" helpers for the toy puzzles (mushroom seesaw, sand geyser):
    /// a scripted parabola with a somersault, a punchy hit-stop and little puffs. Run Arc / HitStop with
    /// StartCoroutine on the puzzle's own MonoBehaviour.
    /// </summary>
    public static class CoopFlight
    {
        /// <summary>Carries a character along a parabola: kinematic body, somersaults, then hands back to physics.</summary>
        public static IEnumerator Arc(PlayerAbility who, Vector3 from, Vector3 to, float height, float seconds, int flips, bool flutter)
        {
            var body = who.GetComponent<Rigidbody>();
            var move = who.GetComponent<TravelerMovement>();
            var jump = who.GetComponent<CanJump>();
            var keeper = who.GetComponentInChildren<TrailKeeper>();
            move.enabled = false;
            jump.ClearGround();
            body.linearVelocity = Vector3.zero;
            body.isKinematic = true;

            float top = Mathf.Max(from.y, to.y) + height;
            float t = 0f;
            Vector3 last = from;
            while (t < 1f)
            {
                yield return new WaitForFixedUpdate();
                if (!who) yield break;
                t = Mathf.Min(1f, t + Time.fixedDeltaTime / seconds);
                // a feather drifts down the last third slowly
                float u = flutter ? (t < 0.6f ? t / 0.6f * 0.55f : 0.55f + 0.45f * Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 0.4f)) : t;
                Vector3 flat = Vector3.Lerp(new Vector3(from.x, 0f, from.z), new Vector3(to.x, 0f, to.z), u);
                // vertical: up from 'from' to 'top', down to 'to' (two half parabolas meeting at the apex)
                float up = top - from.y, down = top - to.y;
                float peakAt = Mathf.Sqrt(up) / (Mathf.Sqrt(up) + Mathf.Sqrt(down));
                float y = u < peakAt
                    ? from.y + up * (1f - Mathf.Pow(1f - u / peakAt, 2f))
                    : top - down * Mathf.Pow((u - peakAt) / (1f - peakAt), 2f);
                Vector3 p = new Vector3(flat.x, y, flat.z);
                body.MovePosition(p);
                last = p;
                if (keeper) keeper.AirFlip = flips * 360f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.8f, u))
                                              + (flips == 0 ? Mathf.Sin(u * Mathf.PI) * 25f : 0f);
            }

            if (keeper) keeper.AirFlip = 0f;
            body.isKinematic = false;
            body.position = last;
            body.linearVelocity = Vector3.down * 3f;   // land with a little weight: the rig squashes
            move.enabled = true;
        }

        /// <summary>A tiny freeze on a big launch, like a punchy impact frame.</summary>
        public static IEnumerator HitStop()
        {
            if (Time.timeScale < 0.99f) yield break;
            Time.timeScale = 0.06f;
            float end = Time.unscaledTime + 0.07f;
            while (Time.unscaledTime < end) yield return null;
            if (Mathf.Approximately(Time.timeScale, 0.06f)) Time.timeScale = 1f;
        }

        /// <summary>A ring of little puffs that drift out and shrink away (optionally tinted, e.g. sand).</summary>
        public static void Puffs(Vector3 at, int count, float size, float speed, Material material = null, float rise = 0.9f)
        {
            for (int i = 0; i < count; i++)
            {
                var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(puff.GetComponent<Collider>());
                puff.name = "Puff";
                puff.transform.position = at + Vector3.up * 0.25f;
                puff.transform.localScale = Vector3.one * size * Random.Range(0.8f, 1.25f);
                var r = puff.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (material) r.sharedMaterial = material;
                float a = (i + Random.value * 0.5f) * Mathf.PI * 2f / count;
                puff.AddComponent<PoofPuff>().velocity = new Vector3(Mathf.Cos(a), rise, Mathf.Sin(a)) * speed;
            }
        }
    }
}

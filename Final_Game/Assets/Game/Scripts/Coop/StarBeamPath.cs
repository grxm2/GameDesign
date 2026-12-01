using UnityEngine;

namespace SkyIsle
{
    /// <summary>
    /// Light path of the starlight mirrors (Stage 3): moon crystal -> mirror 1 -> mirror 2 -> mirror 3 -> receiver.
    /// Each beam segment is a stretched StarBeam model (pivot at its start, 1 m along +z). While a mirror
    /// points the wrong way, its beam shoots off in that direction and the path stops there, so players see
    /// which mirror to turn. Active once the light reaches the receiver.
    /// </summary>
    public class StarBeamPath : PuzzleSensor
    {
        public Transform source;
        public MirrorTurner[] mirrors;
        public Transform receiver;
        [Tooltip("One beam per segment: source->m1, m1->m2, m2->m3, m3->receiver.")]
        public Transform[] beams;
        public float strayLength = 4f;
        public Light receiverGlow;
        public float receiverGlowOn = 3.5f;

        bool complete;
        public override bool Active => complete;
        /// <summary>Number of mirrors in a row (from the first) that pass the light on.</summary>
        public int LitMirrors { get; private set; }

        void Update()
        {
            if (!source || mirrors == null || mirrors.Length == 0 || beams == null) return;
            Draw(0, source.position, mirrors[0].BeamOrigin);
            int lit = 0;
            bool open = true;
            for (int i = 0; i < mirrors.Length; i++)
            {
                var m = mirrors[i];
                if (!open) { Hide(i + 1); continue; }
                Vector3 next = i + 1 < mirrors.Length ? mirrors[i + 1].BeamOrigin : receiver.position;
                if (m.Aligned) { Draw(i + 1, m.BeamOrigin, next); lit++; }
                else
                {
                    Draw(i + 1, m.BeamOrigin, m.BeamOrigin + m.OutDirection * strayLength);
                    open = false;
                }
            }
            LitMirrors = lit;
            if (lit == mirrors.Length && !complete)
            {
                // the light has arrived: lock the mirrors so the path stays lit
                complete = true;
                foreach (var m in mirrors) if (m) m.locked = true;
                if (GameHUD.Instance) GameHUD.Instance.PlayPickup();
            }
            if (receiverGlow) receiverGlow.intensity = Mathf.MoveTowards(receiverGlow.intensity, complete ? receiverGlowOn : 0.3f, Time.deltaTime * 4f);
        }

        void Draw(int i, Vector3 from, Vector3 to)
        {
            if (i >= beams.Length || !beams[i]) return;
            var b = beams[i];
            if (!b.gameObject.activeSelf) b.gameObject.SetActive(true);
            Vector3 d = to - from;
            b.position = from;
            if (d.sqrMagnitude > 1e-4f) b.rotation = Quaternion.LookRotation(d);
            var s = b.localScale;
            b.localScale = new Vector3(s.x, s.y, d.magnitude / (b.parent ? b.parent.lossyScale.z : 1f));
        }

        void Hide(int i)
        {
            if (i < beams.Length && beams[i] && beams[i].gameObject.activeSelf) beams[i].gameObject.SetActive(false);
        }
    }
}

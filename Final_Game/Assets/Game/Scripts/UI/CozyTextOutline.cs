using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>
    /// Thick, round cartoon outline for uGUI Text (Unity's Outline only gives thin 4-way copies),
    /// plus an optional solid drop shadow underneath. Cheap: a handful of mesh copies.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class CozyTextOutline : BaseMeshEffect
    {
        public Color outlineColor = new Color(0.29f, 0.2f, 0.16f, 1f);
        [Range(0f, 10f)] public float width = 4f;
        [Range(4, 16)] public int samples = 12;
        public Color shadowColor = new Color(0.29f, 0.2f, 0.16f, 0.55f);
        public Vector2 shadowOffset = new Vector2(0f, -5f);

        static readonly List<UIVertex> Src = new List<UIVertex>();
        static readonly List<UIVertex> Dst = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            Src.Clear();
            vh.GetUIVertexStream(Src);
            Dst.Clear();

            bool shadow = shadowColor.a > 0.001f && shadowOffset != Vector2.zero;
            if (shadow)
            {
                if (width > 0f) Ring(shadowOffset, shadowColor);
                else Copy(shadowOffset, shadowColor);
            }
            if (width > 0f) Ring(Vector2.zero, outlineColor);
            Dst.AddRange(Src);

            vh.Clear();
            vh.AddUIVertexTriangleStream(Dst);
        }

        void Ring(Vector2 offset, Color c)
        {
            for (int i = 0; i < samples; i++)
            {
                float a = i * Mathf.PI * 2f / samples;
                Copy(offset + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * width, c);
            }
        }

        void Copy(Vector2 offset, Color c)
        {
            Color32 c32 = c;
            for (int i = 0; i < Src.Count; i++)
            {
                var v = Src[i];
                v.position += (Vector3)offset;
                byte alpha = (byte)(v.color.a * c32.a / 255);
                v.color = new Color32(c32.r, c32.g, c32.b, alpha);
                Dst.Add(v);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace SkyIsle
{
    /// <summary>Slow idle motion for decorative UI pieces: spin, bob and a breathing glow.</summary>
    public class UIOrnament : MonoBehaviour
    {
        public float spinSpeed;
        public float bobHeight;
        public float bobSpeed = 1.6f;
        public Graphic breathe;
        public Vector2 breatheAlpha = new Vector2(0.35f, 0.8f);
        public float breatheSpeed = 2f;

        RectTransform rt;
        Vector2 basePos;
        float baseAngle;

        void Awake()
        {
            rt = (RectTransform)transform;
            basePos = rt.anchoredPosition;
            baseAngle = rt.localEulerAngles.z;
        }

        void Update()
        {
            float time = Time.unscaledTime;
            if (spinSpeed != 0f) rt.localEulerAngles = new Vector3(0f, 0f, baseAngle + time * spinSpeed);
            if (bobHeight != 0f) rt.anchoredPosition = basePos + new Vector2(0f, Mathf.Sin(time * bobSpeed) * bobHeight);
            if (breathe)
            {
                var c = breathe.color;
                c.a = Mathf.Lerp(breatheAlpha.x, breatheAlpha.y, 0.5f + 0.5f * Mathf.Sin(time * breatheSpeed));
                breathe.color = c;
            }
        }
    }
}

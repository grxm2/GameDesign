using UnityEngine;

namespace SkyIsle
{
    [RequireComponent(typeof(CameraFacing))]
    public class WaygateSign : MonoBehaviour
    {
        public string caption;
        TextMesh label;

        public void SetCaption(string value)
        {
            caption = value;
            if (label) label.text = value;
        }

        void Awake()
        {
            var face = new GameObject("Inscription");
            face.transform.SetParent(transform, false);
            face.transform.localRotation = Quaternion.Euler(0, 180, 0);
            label = face.AddComponent<TextMesh>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            face.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
            label.text = caption;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.characterSize = 0.065f;
            label.fontSize = 60;
            label.color = new Color(1f, 0.97f, 0.81f);
        }
    }
}

using UnityEngine;

namespace SkyIsle
{
    /// <summary>A hinged tread follows its deck at the lower dock and rests when the deck rises.</summary>
    public sealed class LiftBoardingRamp : MonoBehaviour
    {
        public Rigidbody tread;
        public Transform board;
        public Vector3 deckTip;

        public void Align(float deckOffset, bool instant = false)
        {
            Vector3 from = transform.position;
            Vector3 to = transform.TransformPoint(deckTip) + Vector3.up * Mathf.Min(0f, deckOffset);
            Vector3 span = to - from;
            Quaternion rotation = Quaternion.LookRotation(span, Vector3.up);
            Vector3 center = (from + to) * 0.5f;
            var scale = board.localScale;
            board.localScale = new Vector3(scale.x, scale.y, span.magnitude);
            if (instant) tread.transform.SetPositionAndRotation(center, rotation);
            else
            {
                tread.MovePosition(center);
                tread.MoveRotation(rotation);
            }
        }
    }
}

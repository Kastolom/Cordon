using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Keeps the Adrianov compass needle on the clipboard pointing north (+Z),
    /// whatever the board's yaw is, with a small living wobble. The needle mesh
    /// points along its local +Y, so the alignment is done inside the plate
    /// plane instead of overriding the parent's axis conversion.
    /// </summary>
    public class CompassNeedle : MonoBehaviour
    {
        public float wobbleDegrees = 2.5f;
        public float wobbleSpeed = 0.7f;

        private void LateUpdate()
        {
            float wobble = Mathf.Sin(Time.time * wobbleSpeed) * wobbleDegrees;
            var parent = transform.parent;

            Vector3 north = parent != null
                ? parent.InverseTransformDirection(Vector3.forward)
                : Vector3.forward;
            north.z = 0f;
            if (north.sqrMagnitude < 0.0001f)
                north = Vector3.up;

            var align = Quaternion.FromToRotation(Vector3.up, north.normalized);
            transform.localRotation = align * Quaternion.Euler(0f, 0f, wobble);
        }
    }
}

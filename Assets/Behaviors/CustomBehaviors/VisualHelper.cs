using UnityEngine;

namespace Behaviors.CustomBehaviors
{
    [ExecuteAlways]
    public class VisualHelper : MonoBehaviour
    {
        [Header("References from BT")]
        public Transform agentEyeLocation;       // enemy’s eyes
        public Transform playerLookAtLocation;   // player center
        public Transform playerTransform;        // player root object

        [Header("Vision Settings")]
        public float halfConeFOV = 30f;          // degrees
        public float visionDistance = 5f;        // meters

        private void OnDrawGizmos()
        {
            if (agentEyeLocation == null || playerLookAtLocation == null || playerTransform == null)
                return;

            Vector3 origin = agentEyeLocation.position;
            Vector3 forward = agentEyeLocation.forward;

            // --- Draw horizontal FOV cone ---
            float distance = visionDistance;

            Gizmos.color = Color.yellow;
            // forward line
            Gizmos.DrawLine(origin, origin + forward * distance);

            // left and right edges
            Quaternion leftRot = Quaternion.Euler(0f, -halfConeFOV, 0f);
            Quaternion rightRot = Quaternion.Euler(0f, halfConeFOV, 0f);
            Vector3 leftDir = leftRot * forward;
            Vector3 rightDir = rightRot * forward;
            Gizmos.DrawLine(origin, origin + leftDir * distance);
            Gizmos.DrawLine(origin, origin + rightDir * distance);

            // --- Draw raycast to player ---
            Vector3 targetCenter = playerLookAtLocation.position;
            Vector3 rayDir = targetCenter - origin;
            float rayDist = rayDir.magnitude;

            Color rayColor = Color.green; // assume visible
            if (Physics.Raycast(origin, rayDir, out RaycastHit hit, rayDist))
            {
                if (hit.transform != playerTransform)
                    rayColor = Color.red; // blocked
            }

            Gizmos.color = rayColor;
            Gizmos.DrawLine(origin, targetCenter);

            // --- Draw small sphere at player center ---
            Gizmos.DrawSphere(targetCenter, 0.1f);
        }
    }
}

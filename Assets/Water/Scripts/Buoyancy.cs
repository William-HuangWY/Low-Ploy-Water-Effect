using UnityEngine;

namespace Water {
    [RequireComponent(typeof(Rigidbody))]
    public class Buoyancy : MonoBehaviour {
        // The local positions of the buoyancy points relative to the object's center. By default, they are at the four corners of a 1-meter cube at half height.
        [SerializeField] Vector3[] points = {
            new Vector3(-0.5f, 0f, -0.5f),
            new Vector3(0.5f, 0f, -0.5f),
            new Vector3(-0.5f, 0f, 0.5f),
            new Vector3(0.5f, 0f, 0.5f),
        };
        [SerializeField] float columnHeight = 1f;    // The height of the buoyancy column
        [SerializeField] float buoyancyRatio = 2f;   // The ratio of buoyancy force to weight when fully submerged
        [SerializeField] float waterDrag = 8f;       // The drag applied to the object when submerged in water

        Rigidbody body;

        void Awake() {
            body = GetComponent<Rigidbody>();
        }

        void FixedUpdate() {
            if (points.Length == 0 || !WaterBody.TryFind(transform.position, out WaterBody water)) return;
            float height = Mathf.Max(columnHeight, 0.01f);   // Ensure the column height is at least 0.01 to avoid division by zero
            float share = 1f / points.Length;                // The share of the total buoyancy force for each buoyancy point

            for (int i = 0; i < points.Length; i++) {
                Vector3 point = transform.TransformPoint(points[i]);
                float bottom = point.y - 0.5f * height;
                float submerged = Mathf.Clamp01((water.GetSurfaceHeight(point) - bottom) / height);
                if (submerged <= 0f) continue;
                Vector3 lift = -Physics.gravity * (body.mass * buoyancyRatio * share * submerged);
                Vector3 drag = -body.GetPointVelocity(point) * (body.mass * waterDrag * share * submerged);
                body.AddForceAtPosition(lift + drag, point, ForceMode.Force);
            }
        }

        void OnDrawGizmosSelected() {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < points.Length; i++) {
                Gizmos.DrawSphere(transform.TransformPoint(points[i]), 0.05f);
            }
        }
    }
}
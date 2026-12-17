using UnityEngine;

namespace Water {
    public class WaterSplash : MonoBehaviour {
        [SerializeField] float bottom = -0.5f;   // local position of the bottom of the object, where it hits the water
        [SerializeField] float top = 0.5f;               // local position of the top of the object, where it leaves the water

        [Header("Ripples")]
        [SerializeField] bool foam = true;               // whether to create a foam ring around the impact
        [SerializeField] float minStrength = 0.3f;       // the minimum strength of the impact ripple, when the object is moving slowly
        [SerializeField] float fullStrengthSpeed = 5f;   // the speed at which the impact ripple reaches full strength
        [SerializeField] float stepDistance = 0.75f;     // the distance the object must move horizontally to create a new ripple
        [SerializeField] float stepStrength = 0.4f;      // the strength of the step ripples (only crests, no foam)

        [Header("Splash")]
        [SerializeField] ParticleSystem splash;          // the particle system to play when the object enters the water
        [SerializeField] int splashParticles = 30;       // the number of particles to emit when the object enters the water

        Rigidbody body;         // Rigidbody of the object, if any
        int endsBelow;          // number of ends below the water surface: 0, 1, or 2
        Vector3 lastPosition;
        float moved;            // horizontal distance traveled while partially submerged

        void Awake() {
            body = GetComponent<Rigidbody>();
        }

        void Start() {
            lastPosition = transform.position;
            endsBelow = CountEndsBelow(lastPosition, out _);
        }

        void Update() {
            Vector3 position = transform.position;
            int below = CountEndsBelow(position, out float surface);
            Vector3 point = new Vector3(position.x, surface, position.z);

            if (below != endsBelow) {
                float strength = Mathf.Lerp(minStrength, 1f, VerticalSpeed(position) / fullStrengthSpeed);
                WaterImpacts.Add(point, strength, foam);
                if (endsBelow == 0) Splash(point, strength);
                moved = 0f;
            }
            else if (below == 1) {
                Vector3 step = position - lastPosition;
                moved += new Vector2(step.x, step.z).magnitude;
                if (moved >= stepDistance) {
                    WaterImpacts.Add(point, stepStrength, false);
                    moved = 0f;
                }
            }

            endsBelow = below;
            lastPosition = position;
        }

        void Splash(Vector3 point, float strength) {
            if (splash == null) return;
            splash.transform.position = point;
            splash.Emit(Mathf.RoundToInt(splashParticles * strength));
        }

        int CountEndsBelow(Vector3 position, out float surface) {
            surface = position.y;
            if (!WaterBody.TryFind(position, out WaterBody water)) return 0;
            surface = water.GetSurfaceHeight(position);
            int count = 0;
            if (position.y + bottom < surface) count++;
            if (position.y + top < surface) count++;
            return count;
        }

        float VerticalSpeed(Vector3 position) {
            if (body != null) return Mathf.Abs(body.linearVelocity.y);
            return Time.deltaTime > 0f ? Mathf.Abs(position.y - lastPosition.y) / Time.deltaTime : 0f;
        }
    }
}

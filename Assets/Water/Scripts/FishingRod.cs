using UnityEngine;
using UnityEngine.InputSystem;

namespace Water {
    [RequireComponent(typeof(LineRenderer))]
    public class FishingRod : MonoBehaviour {
        enum State { Idle, Flying, Floating }

        [SerializeField] Rigidbody bobber;                              // Bouyancy object that is cast out and reeled in
        [SerializeField] Vector3 bobberTop = new Vector3(0f, 1f, 0f);   // Local position of the top of the bobber, where the fishing line is attached

        [Header("Input")]
        [SerializeField] Key castKey = Key.F;     // trigger to cast the line
        [SerializeField] Key reelKey = Key.R;     // press and hold to reel in the line

        [Header("Cast and Reel")]
        [SerializeField] float castSpeed = 8f;          // the speed at which the bobber is cast out, in meters per second
        [SerializeField] float castAngle = 30f;         // the angle at which the bobber is cast out, in degrees
        [SerializeField] float reelSpeed = 2f;          // the speed at which the bobber is reeled in, in meters per second
        [SerializeField] float reelStrength = 10f;      // the strength of the reeling force, in multiples of the bobber's weight
        [SerializeField] float reelDoneDistance = 1f;   // the distance from the tip of the rod at which reeling is considered complete, in meters

        [Header("Line")]
        [SerializeField] float lineWidth = 0.02f;       // the width of the fishing line, in meters
        [SerializeField] int lineSegments = 20;         // the number of segments in the fishing line; more segments make it smoother but cost more performance
        [SerializeField] float slackSag = 0.04f;        // the amount of sag in the fishing line when it's slack, as a multiple of the distance from the rod tip to the bobber
        [SerializeField] float tightenSpeed = 4f;       // the speed at which the fishing line tightens, in 1/seconds; 4 is 0.25 seconds from slack to tight

        State state;
        LineRenderer line;
        Vector3[] linePoints;
        bool pulling;           // whether there is anything pulling the line (reeling or a fish)
        float tightness;        // the tightness of the fishing line: 0 is slack, 1 is tight

        void Awake() {
            line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.widthMultiplier = lineWidth;
            linePoints = new Vector3[Mathf.Max(lineSegments, 1) + 1];
        }

        void Start() {
            ReturnToTip();
        }

        void Update() {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (state == State.Idle && keyboard[castKey].wasPressedThisFrame) Cast();
        }

        void FixedUpdate() {
            pulling = false;
            if (state == State.Idle) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard[reelKey].isPressed) {
                Reel();
                return;
            }
            if (state == State.Flying && InWater()) state = State.Floating;
        }

        void LateUpdate() {
            if (state == State.Idle) HoldAtTip();
            float target = (pulling || state == State.Flying) ? 1f : 0f;
            tightness = Mathf.MoveTowards(tightness, target, tightenSpeed * Time.deltaTime);
            DrawLine();
        }

        bool InWater() {
            Vector3 position = bobber.transform.position;
            if (!WaterBody.TryFind(position, out WaterBody body)) return false;

            float waterHeight = body.GetSurfaceHeight(position);
            return position.y <= waterHeight;
        }

        void DrawLine() {
            Vector3 start = transform.position;
            Vector3 end = bobber.transform.TransformPoint(bobberTop);

            float sag = slackSag * Vector3.Distance(start, end) * (1f - tightness);
            for (int i = 0; i < linePoints.Length; i++) {
                float t = i / (linePoints.Length - 1f);
                linePoints[i] = Vector3.Lerp(start, end, t) + Vector3.down * (4f * sag * t * (1f - t));
            }

            line.positionCount = linePoints.Length;
            line.SetPositions(linePoints);
        }

        void Cast() {
            HoldAtTip();
            bobber.isKinematic = false;
            Vector3 flat = transform.forward;
            flat.y = 0f;
            flat.Normalize();
            float angle = castAngle * Mathf.Deg2Rad;
            bobber.linearVelocity = (flat * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * castSpeed;
            bobber.angularVelocity = Vector3.zero;
            state = State.Flying;
        }

        void Reel() {
            pulling = true;
            Vector3 toTip = transform.position - bobber.transform.TransformPoint(bobberTop);
            Vector3 flat = new Vector3(toTip.x, 0f, toTip.z);
            if (flat.magnitude < reelDoneDistance) {
                ReturnToTip();
                return;
            }
            Vector3 direction = toTip.normalized;
            float along = Vector3.Dot(bobber.linearVelocity, direction);
            float pull = Mathf.Max(0f, reelSpeed - along) * reelStrength;
            bobber.AddForceAtPosition(direction * (bobber.mass * pull), bobber.transform.position, ForceMode.Force);
        }

        void ReturnToTip() {
            bobber.isKinematic = true;
            state = State.Idle;
            HoldAtTip();
        }

        void HoldAtTip() {
            Transform b = bobber.transform;
            b.rotation = Quaternion.identity;
            b.position = transform.position - b.TransformVector(bobberTop);
        }
    }
}
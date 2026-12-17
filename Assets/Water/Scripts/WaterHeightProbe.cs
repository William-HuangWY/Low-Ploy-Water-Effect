using UnityEngine;

namespace Water {
    public class WaterHeightProbe : MonoBehaviour {
        void Update() {
            Vector3 position = transform.position;
            if (WaterBody.TryFind(position, out WaterBody body)) {
                position.y = body.GetSurfaceHeight(position);
                transform.position = position;
            }
        }
    }
}

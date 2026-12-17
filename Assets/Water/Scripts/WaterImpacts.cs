using UnityEngine;

namespace Water {
    public static class WaterImpacts {
        public const int Capacity = 32;  // event capacity

        static readonly int WaterImpactsId = Shader.PropertyToID("_WaterImpacts");
        static readonly Vector4[] impacts = new Vector4[Capacity];
        static int next;   // next index to write to in impacts

        public static void Add(Vector3 position, float strength, bool foam = true) {
            if (strength <= 0f) return;
            float w = foam ? Mathf.Clamp01(strength) : -Mathf.Clamp01(strength);
            impacts[next] = new Vector4(position.x, position.z, Time.time, w);
            next = (next + 1) % Capacity;
            Shader.SetGlobalVectorArray(WaterImpactsId, impacts);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Clear() {
            System.Array.Clear(impacts, 0, Capacity);
            next = 0;
            Shader.SetGlobalVectorArray(WaterImpactsId, impacts);
        }
    }
}
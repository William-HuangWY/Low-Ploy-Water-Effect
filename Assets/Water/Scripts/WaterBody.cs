using UnityEngine;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Water {
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class WaterBody : MonoBehaviour {
        const int SolveIterations = 4;   // Number of iterations to solve the wave simulation
        const string PlanarReflectionKeyword = "_ENVIRONMENTREFLECTIONS_OFF";

        static readonly List<WaterBody> active = new List<WaterBody>();
        static readonly int WaterTimeId = Shader.PropertyToID("_WaterTime");
        static readonly int WaveHeightScaleId = Shader.PropertyToID("_WaveHeightScale");
        static readonly int ShallowColorId = Shader.PropertyToID("_ShallowColor");
        static readonly int DeepColorId = Shader.PropertyToID("_DeepColor");
        static readonly int ClarityId = Shader.PropertyToID("_Clarity");
        static readonly int FoamColorId = Shader.PropertyToID("_FoamColor");
        static readonly int FoamWidthId = Shader.PropertyToID("_FoamWidth");
        static readonly int FoamNoiseScaleId = Shader.PropertyToID("_FoamNoiseScale");
        static readonly int RippleStrengthId = Shader.PropertyToID("_RippleStrength");
        static readonly int RippleFadeDistanceId = Shader.PropertyToID("_RippleFadeDistance");
        static readonly int ImpactRippleId = Shader.PropertyToID("_ImpactRipple");
        static readonly int ImpactFoamWidthId = Shader.PropertyToID("_ImpactFoamWidth");
        static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        static readonly int RefractionStrengthId = Shader.PropertyToID("_RefractionStrength");
        static readonly int FresnelPowerId = Shader.PropertyToID("_FresnelPower");
        static readonly int PlanarDistortionId = Shader.PropertyToID("_PlanarDistortion");
        static readonly int PlanarEdgeFadeId = Shader.PropertyToID("_PlanarEdgeFade");
        static readonly int CausticPowerId = Shader.PropertyToID("_CausticPower");
        static readonly int CausticStrengthId = Shader.PropertyToID("_CausticStrength");
        static readonly int CausticDistortionId = Shader.PropertyToID("_CausticDistortion");
        static readonly int[] WaveIds = {
            Shader.PropertyToID("_Wave0"),
            Shader.PropertyToID("_Wave1"),
            Shader.PropertyToID("_Wave2"),
            Shader.PropertyToID("_Wave3"),
        };
        static readonly int[] RippleIds = {
            Shader.PropertyToID("_Ripple0"),
            Shader.PropertyToID("_Ripple1"),
        };
        static readonly int[] CausticIds = {
            Shader.PropertyToID("_Caustic0"),
            Shader.PropertyToID("_Caustic1"),
        };

        [SerializeField] WaterSettings settings;
        [SerializeField] bool animateInEditMode = true;   // Whether to animate the water in edit mode (when not playing)

        MeshFilter meshFilter;
        MeshRenderer meshRenderer;
        bool warnedSteepness;

        public WaterSettings Settings => settings;
        

        void OnEnable() {
            meshFilter = GetComponent<MeshFilter>();
            meshRenderer = GetComponent<MeshRenderer>();
            if (!active.Contains(this)) active.Add(this);
        }
        void OnDisable() {
            active.Remove(this);
            if (meshRenderer != null) {
                meshRenderer.ResetLocalBounds();
            }
        }
        void Update() {
            // Update global shader time
            Shader.SetGlobalFloat(WaterTimeId, GetCurrentTime());
            if (settings != null) {
                WriteMaterial();
                UpdateBounds();
                CheckSteepness();
            }

#if UNITY_EDITOR
            // Keep updating while in Edit Mode
            if (animateInEditMode && !Application.IsPlaying(gameObject)) EditorApplication.QueuePlayerLoopUpdate();
#endif
        }

        public float GetSurfaceHeight(Vector3 worldPosition) {
            float restHeight = transform.position.y;
            if (settings == null) return restHeight;

            float time = GetCurrentTime();
            Vector2 target = new Vector2(worldPosition.x, worldPosition.z);
            Vector2 p = target;
            for (int i = 0; i < SolveIterations; i++) {
                Vector3 guessOffset = GetWaveOffset(p, time);
                p = target - new Vector2(guessOffset.x, guessOffset.z);
            }
            return restHeight + GetWaveOffset(p, time).y;
        }
        Vector3 GetWaveOffset(Vector2 positionXZ, float time) {
            float heightScale = settings.HeightScale;
            Vector3 offset = Vector3.zero;
            for (int i = 0; i < WaterSettings.WaveCount; i++) {
                Vector4 wave = settings.GetPackedWave(i);
                Vector2 d = new Vector2(wave.x, wave.y).normalized;
                float steepness = wave.z * heightScale;
                float k = 6.28318530f / wave.w;
                float omega = Mathf.Sqrt(9.81f * k);
                float phi = k * Vector2.Dot(d, positionXZ) - omega * time;
                float a = steepness / k;
                float s = Mathf.Sin(phi);
                float c = Mathf.Cos(phi);

                offset += new Vector3(d.x * a * c, a * s, d.y * a * c);
            }
            return offset;
        }
        float GetCurrentTime() {
#if UNITY_EDITOR
            if (!Application.IsPlaying(gameObject)) return (float)EditorApplication.timeSinceStartup;
#endif

            return Time.time;
        }

        void WriteMaterial() {
            Material material = meshRenderer.sharedMaterial;

            if (material == null) return;
            for (int i = 0; i < WaterSettings.WaveCount; i++) material.SetVector(WaveIds[i], settings.GetPackedWave(i));
            material.SetFloat(WaveHeightScaleId, settings.HeightScale);

            material.SetFloat(ClarityId, settings.Clarity);
            material.SetColor(ShallowColorId, settings.shallowColor);
            material.SetColor(DeepColorId, settings.deepColor);
            material.SetColor(FoamColorId, settings.foamColor);
            material.SetFloat(FoamWidthId, settings.FoamWidth);
            material.SetFloat(FoamNoiseScaleId, settings.FoamNoiseScale);

            for (int i = 0; i < WaterSettings.RippleLayerCount; i++) material.SetVector(RippleIds[i], settings.GetPackedRipple(i));
            material.SetFloat(RippleStrengthId, settings.RippleStrength);
            material.SetFloat(RippleFadeDistanceId, settings.RippleFadeDistance);
            material.SetFloat(SmoothnessId, settings.Smoothness);
            material.SetFloat(RefractionStrengthId, settings.RefractionStrength);
            material.SetFloat(FresnelPowerId, settings.FresnelPower);
            material.SetFloat(PlanarDistortionId, settings.PlanarDistortion);
            material.SetFloat(PlanarEdgeFadeId, settings.PlanarEdgeFade);
            if (settings.planarReflection) material.EnableKeyword(PlanarReflectionKeyword);
            else material.DisableKeyword(PlanarReflectionKeyword);

            for (int i = 0; i < WaterSettings.CausticLayerCount; i++) material.SetVector(CausticIds[i], settings.GetPackedCaustic(i));
            material.SetFloat(CausticDistortionId, settings.CausticDistortion);
            material.SetFloat(CausticPowerId, settings.CausticPower);
            material.SetFloat(CausticStrengthId, settings.CausticStrength);
            material.SetVector(ImpactRippleId, settings.GetPackedImpactRipple());
            material.SetFloat(ImpactFoamWidthId, settings.ImpactFoamWidth);
        }
        
        void CheckSteepness() {
            bool over = settings.TotalSteepness() > 1f;
            if (over && !warnedSteepness) {
                Debug.LogWarning($"WaterBody: total steepness {settings.TotalSteepness():0.00} > 1, wave crests may fold over", this);
            }
            warnedSteepness = over;
        }
        bool CheckCovers(Vector3 worldPosition) {
            if (meshFilter == null || meshFilter.sharedMesh == null) return false;
            Vector3 local = transform.InverseTransformPoint(worldPosition);
            Bounds flat = meshFilter.sharedMesh.bounds;
            return local.x >= flat.min.x && local.x <= flat.max.x && local.z >= flat.min.z && local.z <= flat.max.z;
        }
        
        public static bool TryFind(Vector3 worldPosition, out WaterBody body) {
            for (int i = 0; i < active.Count; i++) {
                WaterBody candidate = active[i];
                if (candidate != null && candidate.CheckCovers(worldPosition)) {
                    body = candidate;
                    return true;
                }
            }
            body = null;
            return false;
        }

        void UpdateBounds() {
            Mesh mesh = meshFilter.sharedMesh;
            if (mesh == null) return;

            Bounds flat = mesh.bounds;
            float reach = settings.MaxDisplacement();
            Vector3 size = flat.size + new Vector3(2f * reach, 2f * reach, 2f * reach);
            meshRenderer.localBounds = new Bounds(flat.center, size);
        }
    }
}
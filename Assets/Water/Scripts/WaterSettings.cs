using UnityEngine;

namespace Water {
    [CreateAssetMenu(fileName = "WaterSettings_New", menuName = "Water/Water Settings")]
    public class WaterSettings : ScriptableObject {
        public const int WaveCount = 4;
        public const float MinWavelength = 0.5f;
        public const int RippleLayerCount = 2;
        public const int CausticLayerCount = 2;
        public const float MinRippleFadeDistance = 1f;
        public const float MinClarity = 0.1f;
        public const float MinFoamWidth = 0.01f;
        public const float MinFresnelPower = 1f;
        public const float MinPlanarResolution = 0.1f;
        public const float MinPlanarEdgeFade = 0.001f;
        public const float MinCausticPower = 1f;
        public const float MinImpactRippleLifetime = 0.1f;
        public const float MinImpactRippleWidth = 0.01f;


        [Header("Water Appearance")]
        public float heightScale = 1f;  // scale factor for wave height, must be >= 0
        [ColorUsage(false)]
        public Color shallowColor = new Color(0.302f, 0.769f, 0.710f); // (4DC4B5)
        [ColorUsage(false)]
        public Color deepColor = new Color(0.043f, 0.204f, 0.251f); // (0B3440)
        public float clarity = 5f;

        [Header("Foam Settings")]
        [ColorUsage(false)]
        public Color foamColor = Color.white;
        public float foamWidth = 0.6f;      // how wide the foam is, in meters, must be >= 0
        public float foamNoiseScale = 0.4f; // scale of the noise texture used for foam, must be > 0
        

        [System.Serializable]
        public struct Wave {
            public Vector2 direction;   // forward direction, normalized
            public float steepness;     // 0~1, 0 = flat, 1 = sharp peaks
            public float wavelength;    // wavelength in meters, must be > 0
        }
        [Header("Wave Settings")]
        public Wave[] waves = {
            new Wave { direction = new Vector2(1f, 0.3f), steepness = 0.16f, wavelength = 9f },
            new Wave { direction = new Vector2(-0.4f, 1f), steepness = 0.12f, wavelength = 6f },
            new Wave { direction = new Vector2(0.7f, -0.6f), steepness = 0.10f, wavelength = 4f },
            new Wave { direction = new Vector2(-0.9f, -0.5f), steepness = 0.07f, wavelength = 2.7f },
        };


        [System.Serializable]
        public struct RippleLayer {
            public Vector2 velocity;    // drift velocity in meters per second, in world space
            public float scale;         // how many times the texture repeats per meter, larger values create finer ripples
            public float strength;      // the strength of the normal for this layer (Normal Strength): 0 is flat, 1 is the original texture
        }
        [Header("Ripple Settings")]
        public RippleLayer[] rippleLayers = {
            new RippleLayer { velocity = new Vector2(0.3f, 0.1f), scale = 0.1f, strength = 0.35f },
            new RippleLayer { velocity = new Vector2(-0.15f, 0.25f), scale = 0.25f, strength = 0.35f },
        };
        public float rippleStrength = 1f;       // 0~1, 0 = no ripples, 1 = full strength
        public float rippleFadeDistance = 60f;  // distance in meters over which ripples fade out, must be >= 0
        
        [System.Serializable]
        public struct CausticLayer {
            public Vector2 velocity;    // Voronoi pattern drift velocity in world XZ, meters per second
            public float density;       // Number of cells per meter; higher values create smaller cells
            public float angleOffset;   // Voronoi AngleOffset: controls the distribution of points within cells
        }
        [Header("Impact Ripple Settings")]
        public float impactRippleSpeed = 0.8f;     // the speed at which the ripple expands, in meters per second
        public float impactRippleLifetime = 2.5f;  // the lifetime of the ripple in seconds, must be > 0
        public float impactRippleWidth = 0.3f;     // the half-width of the ripple ring in meters, must be > 0
        public float impactRippleSlope = 0.4f;     // the slope of the ripple ring, in meters of height per meter of radius; larger values create taller and sharper ripples
        public float impactFoamWidth = 0.1f;       // the half-width of the foam ring in meters, must be >= 0
        [Header("Caustic Settings")]
        public CausticLayer[] causticLayers = {
            new CausticLayer { velocity = new Vector2(0.3f, 0.1f), density = 0.7f, angleOffset = 2f },
            new CausticLayer { velocity = new Vector2(-0.15f, 0.25f), density = 1.1f, angleOffset = 2f },
        };
        public float causticPower = 3f;         // larger values create finer and more concentrated Voronoi highlights
        public float causticStrength = 3f;      // strength of the Voronoi highlights: 0 = no caustics
        public float causticDistortion = 0.25f; // how much the water surface slope distorts the Voronoi pattern: 0 = no distortion, 0.25 corresponds to small-angle refraction

        [Header("Rendering Settings")]
        public float smoothness = 0.9f;         // 0~1, 0 = rough, 1 = smooth
        public float refractionStrength = 0.25f; // 0~1, 0 = no refraction, 1 = full refraction
        public float fresnelPower = 4f;          // controls how quickly reflections appear at grazing angles
        public bool planarReflection = true;    // Enable or disable planar reflections
        public float planarResolution = 0.5f;   // Resolution of the planar reflection render texture relative to the main camera
        public float planarDistortion = 0.1f;   // Distortion strength for the planar reflection
        public float planarEdgeFade = 0.05f;    // Edge fade for the planar reflection to blend with the water surface

        // Validated Properties
        public float HeightScale => Mathf.Max(heightScale, 0f);
        public float Clarity => Mathf.Max(clarity, MinClarity);
        public float FoamWidth => Mathf.Max(foamWidth, MinFoamWidth);
        public float FoamNoiseScale => Mathf.Max(foamNoiseScale, 0f);
        public float ImpactFoamWidth => Mathf.Max(impactFoamWidth, 0f);
        public float RippleStrength => Mathf.Max(rippleStrength, 0f);
        public float RippleFadeDistance => Mathf.Max(rippleFadeDistance, MinRippleFadeDistance);
        public float Smoothness => Mathf.Clamp01(smoothness);
        public float RefractionStrength => Mathf.Max(refractionStrength, 0f);
        public float FresnelPower => Mathf.Max(fresnelPower, MinFresnelPower);
        public float PlanarResolution => Mathf.Clamp(planarResolution, MinPlanarResolution, 1f);
        public float PlanarDistortion => Mathf.Max(planarDistortion, 0f);
        public float PlanarEdgeFade => Mathf.Max(planarEdgeFade, MinPlanarEdgeFade);
        public float CausticPower => Mathf.Max(causticPower, MinCausticPower);
        public float CausticStrength => Mathf.Max(causticStrength, 0f);
        public float CausticDistortion => Mathf.Max(causticDistortion, 0f);


        public Vector4 GetPackedWave(int index) {
            Wave w = (waves != null && index < waves.Length) ? waves[index] : default;
            Vector2 d = w.direction;
            if (d == Vector2.zero) {
                d = Vector2.right;  // when direction is zero, shader cannot normalize it to length 1
            }
            return new Vector4(d.x, d.y, Mathf.Clamp01(w.steepness), Mathf.Max(w.wavelength, MinWavelength));
        }
        public Vector4 GetPackedRipple(int index) {
            RippleLayer r = (rippleLayers != null && index < rippleLayers.Length) ? rippleLayers[index] : default;
            return new Vector4(r.velocity.x, r.velocity.y, Mathf.Max(r.scale, 0f), Mathf.Max(r.strength, 0f));
        }
        public Vector4 GetPackedImpactRipple() {
            return new Vector4(
                Mathf.Max(impactRippleSpeed, 0f),
                Mathf.Max(impactRippleLifetime, MinImpactRippleLifetime),
                Mathf.Max(impactRippleWidth, MinImpactRippleWidth),
                Mathf.Max(impactRippleSlope, 0f));
        }
        public Vector4 GetPackedCaustic(int index) {
            CausticLayer c = (causticLayers != null && index < causticLayers.Length) ? causticLayers[index] : default;
            return new Vector4(c.velocity.x, c.velocity.y, Mathf.Max(c.density, 0f), c.angleOffset);
        }

        public float MaxDisplacement() {
            float sum = 0f;
            for (int i = 0; i < WaveCount; i++) {
                Vector4 p = GetPackedWave(i);
                sum += p.z * p.w / (2f * Mathf.PI);
            }
            return sum * HeightScale;
        }
        public float TotalSteepness(){
            float sum = 0f;
            for (int i = 0; i < WaveCount; i++) {
                sum += GetPackedWave(i).z;
            }
            return sum * HeightScale;
        }
    }
}
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;

namespace Water {
    [ExecuteAlways]
    [RequireComponent(typeof(WaterBody))]
    public class PlanarReflection : MonoBehaviour {
        const float ClipPlaneOffset = 0.05f;   // Offset for the reflection clip plane to avoid artifacts

        static readonly int ReflectionTextureId = Shader.PropertyToID("_PlanarReflectionTexture");

        [SerializeField] bool showPreview;          // Show the reflection of the Game camera in the top-left corner of the Game view
        [SerializeField] int rendererIndex = -1;   // Index of the renderer to which the planar reflection will be applied
        [SerializeField] LayerMask reflectionLayers = ~(1 << 4);   // Layers that will be reflected by the planar reflection camera

        WaterBody body;
        Camera mirrorCamera;
        RenderTexture preview;
        readonly Dictionary<Camera, RenderTexture> textures = new Dictionary<Camera, RenderTexture>();

        void OnGUI() {
            if (showPreview && preview != null) {
                GUI.DrawTexture(new Rect(10, 10, 320, 180), preview, ScaleMode.ScaleToFit, false);
            }
        }
        void OnEnable() {
            body = GetComponent<WaterBody>();
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }
        void OnDisable() {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            foreach (RenderTexture rt in textures.Values) {
                if (rt != null) {
                    rt.Release();
                    DestroyImmediate(rt);
                }
            }
            textures.Clear();
            preview = null;

            if (mirrorCamera != null) {
                DestroyImmediate(mirrorCamera.gameObject);
                mirrorCamera = null;
            }
        }
        void OnBeginCamera(ScriptableRenderContext context, Camera cam) {
            if (cam.cameraType == CameraType.Reflection || cam.cameraType == CameraType.Preview) return;

            float height = transform.position.y;
            if (cam.transform.position.y <= height) {
                Shader.SetGlobalTexture(ReflectionTextureId, Texture2D.blackTexture); // If the camera is below the water surface, don't render the reflection
                return;
            }
            if (mirrorCamera == null) mirrorCamera = CreateMirrorCamera();

            WaterSettings settings = body.Settings;
            if (settings == null || !settings.planarReflection) return;
            RenderTexture rt = GetTexture(cam, settings.PlanarResolution);
            UpdateMirrorCamera(cam, height);

            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
            if (!RenderPipeline.SupportsRenderRequest(mirrorCamera, request)) return;
            GL.invertCulling = true;  // Invert culling for the mirrored camera to render correctly
            RenderPipeline.SubmitRenderRequest(mirrorCamera, request);   // Synchronously render the reflection into the render texture
            GL.invertCulling = false; // Reset culling to normal after rendering the reflection

            Shader.SetGlobalTexture(ReflectionTextureId, rt);
            if (cam.cameraType == CameraType.Game) {
                preview = rt;
            }
        }

        Camera CreateMirrorCamera() {
            var go = new GameObject("PlanarReflectionCamera", typeof(Camera), typeof(UniversalAdditionalCameraData));
            go.hideFlags = HideFlags.HideAndDontSave;
            Camera c = go.GetComponent<Camera>();
            c.enabled = false;
            c.cameraType = CameraType.Reflection;
            c.useOcclusionCulling = false;

            // 倒影不需要的東西都關掉。
            var data = go.GetComponent<UniversalAdditionalCameraData>();
            data.renderShadows = false;
            data.renderPostProcessing = false;          // Post-processing is handled by the main camera, not the reflection camera.
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = CameraOverrideOption.Off;
            if (rendererIndex >= 0) {
                data.SetRenderer(rendererIndex);
            }
            return c;
        }
        void UpdateMirrorCamera(Camera cam, float height) {
            Camera c = mirrorCamera;
            c.clearFlags = cam.clearFlags;
            c.backgroundColor = cam.backgroundColor;
            c.cullingMask = cam.cullingMask;
            c.nearClipPlane = cam.nearClipPlane;
            c.farClipPlane = cam.farClipPlane;
            c.fieldOfView = cam.fieldOfView;
            c.allowHDR = cam.allowHDR;

            // Mirror: (x, y, z) → (x, 2h − y, z)。
            Matrix4x4 mirror = Matrix4x4.identity;
            mirror.m11 = -1f;
            mirror.m13 = 2f * height;

            // Apply the mirror transformation to the camera's position and orientation.
            Vector3 forward = cam.transform.forward;
            c.transform.SetPositionAndRotation(mirror.MultiplyPoint(cam.transform.position), Quaternion.LookRotation(new Vector3(forward.x, -forward.y, forward.z)));
            c.worldToCameraMatrix = cam.worldToCameraMatrix * mirror;

            // near plane is replaced with the water surface to avoid rendering objects below the water.
            c.projectionMatrix = cam.projectionMatrix;
            c.projectionMatrix = c.CalculateObliqueMatrix(CameraSpacePlane(c, height + ClipPlaneOffset));
        }

        static Vector4 CameraSpacePlane(Camera c, float y) {
            Matrix4x4 view = c.worldToCameraMatrix;
            Vector3 point = view.MultiplyPoint(new Vector3(0f, y, 0f));
            Vector3 normal = view.MultiplyVector(Vector3.up).normalized;
            return new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(point, normal));
        }

        RenderTexture GetTexture(Camera cam, float scale) {
            int width = Mathf.Max(1, Mathf.RoundToInt(cam.pixelWidth * scale));
            int height = Mathf.Max(1, Mathf.RoundToInt(cam.pixelHeight * scale));
            textures.TryGetValue(cam, out RenderTexture rt);
            if (rt != null && rt.width == width && rt.height == height) return rt;
            if (rt != null) {
                rt.Release();
                DestroyImmediate(rt);
            }
            RenderTextureFormat format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.DefaultHDR) ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default;
            rt = new RenderTexture(width, height, 24, format) {
                name = "PlanarReflection " + cam.name,
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,   // UV exceeds 0~1, take the edge pixel
            };
            textures[cam] = rt;
            return rt;
        }
    }
}

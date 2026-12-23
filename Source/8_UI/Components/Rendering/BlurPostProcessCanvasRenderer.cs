using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace BeatLeader.UI.Rendering {
    /// <summary>
    /// Provides a blurred copy of the screen for materials of a screen space overlay canvas.
    /// </summary>
    internal class BlurPostProcessCanvasRenderer : MonoBehaviour {
        private const int LodFactor = 2;

        private static readonly int blurredTexPropertyId = Shader.PropertyToID("_BlurredTex");

        private RenderTexture? _blurredTexture;
        private BlurPass? _blurPass;

        private void Awake() {
            _blurredTexture = CreateTexture(LodFactor);
            _blurPass = new BlurPass(_blurredTexture, BundleLoader.Materials.blurMaterial);
            Shader.SetGlobalTexture(blurredTexPropertyId, _blurredTexture);
        }

        private void OnEnable() {
            RenderPipelineManager.beginCameraRendering += HandleBeginCameraRendering;
        }

        private void OnDisable() {
            RenderPipelineManager.beginCameraRendering -= HandleBeginCameraRendering;
        }

        private void OnDestroy() {
            if (_blurredTexture == null) return;
            _blurredTexture.Release();
            Destroy(_blurredTexture);
        }

        private void HandleBeginCameraRendering(ScriptableRenderContext context, Camera camera) {
            if (camera.cameraType != CameraType.Game || camera.targetTexture != null) return;
            //cameras are rendered in depth order, so the topmost one overwrites the others
            camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(_blurPass);
        }

        private static RenderTexture CreateTexture(int factor) {
            var renderTexture = new RenderTexture(
                Mathf.Max(Screen.width / factor, 1),
                Mathf.Max(Screen.height / factor, 1),
                0,
                RenderTextureFormat.ARGB32
            );
            renderTexture.Create();
            return renderTexture;
        }

        private class BlurPass : ScriptableRenderPass {
            private class PassData {
                public TextureHandle source;
                public RenderTexture target = null!;
                public Material material = null!;
            }

            private static readonly int blurTempRTPropertyId = Shader.PropertyToID("_BlurTempRT");

            private readonly RenderTexture _target;
            private readonly Material _material;

            public BlurPass(RenderTexture target, Material material) {
                _target = target;
                _material = material;
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
                //the back buffer cannot be sampled
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData) {
                var resourceData = frameData.Get<UniversalResourceData>();
                if (resourceData.isActiveTargetBackBuffer) return;

                using var builder = renderGraph.AddUnsafePass<PassData>("BeatLeader.OverlayCanvasBlur", out var passData);
                passData.source = resourceData.activeColorTexture;
                passData.target = _target;
                passData.material = _material;

                builder.UseTexture(passData.source, AccessFlags.Read);
                //the target is not tracked by the graph, so it would consider the pass unused
                builder.AllowPassCulling(false);
                builder.SetRenderFunc(static (PassData data, UnsafeGraphContext context) => Execute(data, context));
            }

            private static void Execute(PassData data, UnsafeGraphContext context) {
                var cmd = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
                //downscale
                cmd.GetTemporaryRT(blurTempRTPropertyId, data.target.width, data.target.height, 0, FilterMode.Bilinear, GraphicsFormat.R32G32B32A32_SFloat);
                cmd.Blit((RenderTargetIdentifier)data.source, blurTempRTPropertyId);
                //apply blur
                cmd.Blit(blurTempRTPropertyId, data.target, data.material);
                cmd.ReleaseTemporaryRT(blurTempRTPropertyId);
            }
        }
    }
}

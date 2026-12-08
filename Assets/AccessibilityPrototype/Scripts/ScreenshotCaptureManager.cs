using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;
using System.IO;

public class ScreenshotCaptureManager : MonoBehaviour
{
    [Header("Arquivo")]
    public string folderName = "AccessibilityPrototype/ScreenshotsOutput/TrialA";
    public string fileName = "Capture";

    [Header("Captura")]
    public Camera captureCamera;
    [Min(1)] public int captureWidth = 1920;
    [Min(1)] public int captureHeight = 1080;
    public KeyCode captureKey = KeyCode.P;

    [Tooltip("Inclui Canvas em Screen Space Overlay, como HUD e menu de pausa.")]
    public bool includeOverlayCanvases = true;

    private sealed class CanvasCaptureState
    {
        public Canvas canvas;
        public RenderMode renderMode;
        public Camera worldCamera;
        public float planeDistance;
    }

    private void Update()
    {
        if (Input.GetKeyDown(captureKey))
        {
            Capture();
        }
    }

    public void Capture()
    {
        if (captureCamera == null)
        {
            Debug.LogError(
                "Screenshot nao capturada: selecione a Capture Camera no Inspector.",
                this);
            return;
        }

        int width = Mathf.Max(1, captureWidth);
        int height = Mathf.Max(1, captureHeight);
        string folderPath = Path.Combine(Application.dataPath, folderName);

        if (!Directory.Exists(folderPath))
            Directory.CreateDirectory(folderPath);

        string fullPath = Path.Combine(folderPath, fileName + ".png");
        fullPath = Path.GetFullPath(fullPath);

        RenderTexture renderTexture = RenderTexture.GetTemporary(
            width,
            height,
            24,
            RenderTextureFormat.ARGB32,
            RenderTextureReadWrite.sRGB);
        RenderTexture previousActiveTexture = RenderTexture.active;
        float previousAspect = captureCamera.aspect;
        int previousCullingMask = captureCamera.cullingMask;
        List<CanvasCaptureState> canvasStates =
            new List<CanvasCaptureState>();

        Texture2D screenshot = null;

        try
        {
            captureCamera.aspect = (float)width / height;

            if (includeOverlayCanvases)
            {
                PrepareOverlayCanvases(
                    canvasStates,
                    ref previousCullingMask
                );
            }

            var request = new UniversalRenderPipeline.SingleCameraRequest
            {
                destination = renderTexture
            };

            RenderPipeline.SubmitRenderRequest(captureCamera, request);

            RenderTexture.active = renderTexture;
            screenshot = new Texture2D(width, height, TextureFormat.RGB24, false);
            screenshot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            screenshot.Apply(false);

            File.WriteAllBytes(fullPath, screenshot.EncodeToPNG());
            Debug.Log(
                $"Screenshot salva em: {fullPath} ({width}x{height}, camera: {captureCamera.name})",
                this);
        }
        finally
        {
            RestoreOverlayCanvases(canvasStates);
            captureCamera.aspect = previousAspect;
            captureCamera.cullingMask = previousCullingMask;
            RenderTexture.active = previousActiveTexture;
            RenderTexture.ReleaseTemporary(renderTexture);

            if (screenshot != null)
                Destroy(screenshot);
        }
    }

    private void PrepareOverlayCanvases(
        List<CanvasCaptureState> states,
        ref int previousCullingMask
    )
    {
        Canvas[] canvases = FindObjectsOfType<Canvas>(true);

        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas canvas = canvases[i];

            if (canvas == null ||
                !canvas.enabled ||
                !canvas.gameObject.activeInHierarchy ||
                !canvas.gameObject.scene.IsValid() ||
                canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                continue;
            }

            states.Add(new CanvasCaptureState
            {
                canvas = canvas,
                renderMode = canvas.renderMode,
                worldCamera = canvas.worldCamera,
                planeDistance = canvas.planeDistance
            });
        }

        float minimumDistance = captureCamera.nearClipPlane + 0.01f;
        float maximumDistance = captureCamera.farClipPlane - 0.01f;
        float planeDistance = Mathf.Clamp(
            1f,
            minimumDistance,
            Mathf.Max(minimumDistance, maximumDistance)
        );

        int uiLayerMask = 0;

        for (int i = 0; i < states.Count; i++)
        {
            Canvas canvas = states[i].canvas;
            if (canvas == null)
                continue;

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = captureCamera;
            canvas.planeDistance = planeDistance;

            AddLayerToMask(canvas.gameObject.layer, ref uiLayerMask);

            CanvasRenderer[] renderers =
                canvas.GetComponentsInChildren<CanvasRenderer>(false);

            for (int j = 0; j < renderers.Length; j++)
            {
                if (renderers[j] != null)
                {
                    AddLayerToMask(
                        renderers[j].gameObject.layer,
                        ref uiLayerMask
                    );
                }
            }
        }

        captureCamera.cullingMask = previousCullingMask | uiLayerMask;
        Canvas.ForceUpdateCanvases();
    }

    private static void RestoreOverlayCanvases(
        List<CanvasCaptureState> states
    )
    {
        for (int i = states.Count - 1; i >= 0; i--)
        {
            CanvasCaptureState state = states[i];
            if (state.canvas == null)
                continue;

            state.canvas.renderMode = state.renderMode;
            state.canvas.worldCamera = state.worldCamera;
            state.canvas.planeDistance = state.planeDistance;
        }

        if (states.Count > 0)
        {
            Canvas.ForceUpdateCanvases();
        }
    }

    private static void AddLayerToMask(int layer, ref int layerMask)
    {
        if (layer >= 0 && layer < 32)
        {
            layerMask |= 1 << layer;
        }
    }
}

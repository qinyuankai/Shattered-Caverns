using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(30)]
internal sealed class OverviewPlayerMarker : Graphic
{
    private const float Gap = 4f;
    private const float PulseDuration = 0.24f;
    private static readonly Vector2 MarkerSize = new Vector2(19f, 14f);
    private static readonly Color32 Outline = new Color32(40, 25, 20, 255);
    private static readonly Color32 Gold = new Color32(248, 208, 130, 255);
    private static readonly Color32 Shadow = new Color32(191, 119, 58, 255);
    private static readonly Color32 Highlight = new Color32(255, 236, 193, 255);

    private Camera gameplayCamera;
    private CameraController cameraController;
    private RectTransform hud;
    private float pulseRemaining;
    private bool wasVisible;

    protected override void Awake()
    {
        base.Awake();
        hud = (RectTransform)transform.parent;
        rectTransform.pivot = new Vector2(0.5f, 0f);
        rectTransform.sizeDelta = MarkerSize;
        raycastTarget = false;
        canvasRenderer.SetAlpha(0f);
    }

    internal void Bind(Camera camera)
    {
        gameplayCamera = camera;
        cameraController = camera != null ? camera.GetComponent<CameraController>() : null;
        wasVisible = false;
        canvasRenderer.SetAlpha(0f);
    }

    private void LateUpdate()
    {
        bool visible = UpdatePosition();
        canvasRenderer.SetAlpha(visible ? 1f : 0f);
        wasVisible = visible;
    }

    private bool UpdatePosition()
    {
        if (GameFlowController.Instance?.State != GameFlowState.Playing || gameplayCamera == null
            || cameraController == null || !cameraController.TryGetOverviewPlayerAnchor(out Vector3 anchor))
        {
            return false;
        }

        Vector3 screen = gameplayCamera.WorldToScreenPoint(anchor);
        Rect viewport = gameplayCamera.pixelRect;
        if (screen.z <= 0f || !viewport.Contains(screen)) return false;

        if (!wasVisible) pulseRemaining = PulseDuration;
        float pulse = 1f + 0.2f * (pulseRemaining / PulseDuration);
        pulseRemaining = Mathf.Max(0f, pulseRemaining - Time.unscaledDeltaTime);
        Canvas markerCanvas = canvas;
        float canvasScale = markerCanvas.scaleFactor;
        Vector2 markerPixels = MarkerSize * (pulse * canvasScale);
        float padding = markerPixels.x * 0.5f;
        screen.x = Mathf.Clamp(Mathf.Round(screen.x), viewport.xMin + padding, viewport.xMax - padding);
        screen.y = Mathf.Min(Mathf.Round(screen.y + Gap * canvasScale), viewport.yMax - markerPixels.y);

        Camera canvasCamera = markerCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : markerCanvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                hud, screen, canvasCamera, out Vector2 localPosition))
            return false;

        rectTransform.localPosition = localPosition;
        rectTransform.localScale = new Vector3(pulse, pulse, 1f);
        return true;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        AddTriangle(mesh, rect, Outline, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 0f));
        AddTriangle(mesh, rect, Gold, new Vector2(0.15f, 0.85f), new Vector2(0.85f, 0.85f), new Vector2(0.5f, 0.19f));
        AddTriangle(mesh, rect, Shadow, new Vector2(0.5f, 0.85f), new Vector2(0.85f, 0.85f), new Vector2(0.5f, 0.19f));
        AddTriangle(mesh, rect, Highlight, new Vector2(0.15f, 0.85f), new Vector2(0.51f, 0.85f), new Vector2(0.27f, 0.63f));
    }

    private static void AddTriangle(VertexHelper mesh, Rect rect, Color32 tint, Vector2 a, Vector2 b, Vector2 c)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(rect.min + Vector2.Scale(rect.size, a), tint, Vector2.zero);
        mesh.AddVert(rect.min + Vector2.Scale(rect.size, b), tint, Vector2.zero);
        mesh.AddVert(rect.min + Vector2.Scale(rect.size, c), tint, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
    }
}

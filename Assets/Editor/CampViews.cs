using System.IO;
using UnityEditor;
using UnityEngine;

static class CampViews
{
    [MenuItem("Island/Capture Camp Views")]
    static void Capture()
    {
        var camp = Object.FindFirstObjectByType<Camp>();
        if (!EditorApplication.isPlaying || !camp)
        {
            Debug.LogWarning("Open Camp and enter Play first.");
            return;
        }
        var camera = camp.GetComponentInChildren<Camera>();
        if (!camera || !camera.orthographic) return;

        var folder = Path.GetFullPath(Path.Combine("Logs", "Views-" +
            System.DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")));
        Directory.CreateDirectory(folder);
        var pivot = camera.transform.parent;
        var position = pivot.localPosition;
        var rotation = pivot.localRotation;
        var size = camera.orthographicSize;
        var target = camera.targetTexture;
        var active = RenderTexture.active;
        const int width = 1280, height = 720;
        var frame = new Texture2D(width, height, TextureFormat.RGB24, false);
        var buffer = RenderTexture.GetTemporary(width, height, 24);
        try
        {
            pivot.localPosition = Vector3.zero;
            camera.targetTexture = buffer;
            for (int angle = 0; angle < 360; angle += 90)
            {
                pivot.localRotation = Quaternion.Euler(0, angle, 0);
                foreach (int zoom in new[] { 3, 5, 7 })
                {
                    camera.orthographicSize = zoom;
                    camera.Render();
                    RenderTexture.active = buffer;
                    frame.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                    var path = Path.Combine(folder, $"camp-{angle:D3}-size{zoom}.png");
                    File.WriteAllBytes(path, frame.EncodeToPNG());
                }
            }
            Debug.Log("Saved 12 camp views (no HUD): " + folder);
        }
        finally
        {
            camera.targetTexture = target;
            RenderTexture.active = active;
            camera.orthographicSize = size;
            pivot.localPosition = position;
            pivot.localRotation = rotation;
            RenderTexture.ReleaseTemporary(buffer);
            Object.DestroyImmediate(frame);
        }
    }
}

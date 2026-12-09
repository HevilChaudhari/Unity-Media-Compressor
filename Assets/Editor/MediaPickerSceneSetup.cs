#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

public static class MediaPickerSceneSetup
{
    private const string RoundedSpritePath = "Assets/UI/RoundedRect.png";

    // Modern Dark-Mode Slate Palette
    private static readonly Color BgColor = new Color(0.059f, 0.090f, 0.165f, 1f);         // #0F172A
    private static readonly Color CardColor = new Color(0.118f, 0.161f, 0.231f, 1f);       // #1E293B
    private static readonly Color CardInnerColor = new Color(0.086f, 0.122f, 0.184f, 1f);  // #161F2F
    private static readonly Color BorderColor = new Color(0.200f, 0.255f, 0.333f, 1f);     // #334155
    private static readonly Color TextPrimary = new Color(0.973f, 0.980f, 0.988f, 1f);     // #F8FAFC
    private static readonly Color TextSecondary = new Color(0.580f, 0.639f, 0.722f, 1f);   // #94A3B8
    private static readonly Color AccentBlue = new Color(0.231f, 0.510f, 0.965f, 1f);      // #3B82F6
    private static readonly Color AccentEmerald = new Color(0.063f, 0.725f, 0.506f, 1f);   // #10B981
    private static readonly Color AccentAmber = new Color(0.961f, 0.620f, 0.043f, 1f);     // #F59E0B
    private static readonly Color BtnPickImg = new Color(0.310f, 0.275f, 0.898f, 1f);      // #4F46E5 Indigo
    private static readonly Color BtnPickVid = new Color(0.486f, 0.227f, 0.929f, 1f);      // #7C3AED Violet
    private static readonly Color BtnTakePhoto = new Color(0.051f, 0.580f, 0.533f, 1f);    // #0D9488 Teal
    private static readonly Color BtnRecVid = new Color(0.882f, 0.114f, 0.282f, 1f);       // #E11D48 Rose
    private static readonly Color BtnToggleColor = new Color(0.200f, 0.255f, 0.333f, 1f);  // #334155
    private static readonly Color BtnClearColor = new Color(0.149f, 0.196f, 0.275f, 1f);   // #263246

    [MenuItem("Tools/Setup Media Picker Scene")]
    public static void SetupScene()
    {
        Sprite roundedSprite = EnsureRoundedSprite();
        Font uiFont = GetDefaultFont();

        // 1. Ensure EventSystem exists
        EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");
        }

        // 2. Configure Main Camera background to match dark theme
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = BgColor;
        }

        // 3. Create or rebuild Canvas cleanly
        Canvas existingCanvas = Object.FindFirstObjectByType<Canvas>();
        if (existingCanvas != null)
        {
            Undo.DestroyObjectImmediate(existingCanvas.gameObject);
        }

        GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGo, "Create Canvas");

        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        // 4. Find or Create MediaPickerManager
        MediaPickerManager manager = Object.FindFirstObjectByType<MediaPickerManager>();
        GameObject managerGo;
        if (manager == null)
        {
            managerGo = new GameObject("MediaPickerManager", typeof(MediaPickerManager));
            manager = managerGo.GetComponent<MediaPickerManager>();
            Undo.RegisterCreatedObjectUndo(managerGo, "Create MediaPickerManager");
        }
        else
        {
            managerGo = manager.gameObject;
        }

        VideoPlayer videoPlayer = managerGo.GetComponent<VideoPlayer>();
        if (videoPlayer == null)
        {
            videoPlayer = managerGo.AddComponent<VideoPlayer>();
        }
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = true;
        videoPlayer.source = VideoSource.Url;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;

        // 5. Fullscreen Dark Background Panel
        GameObject bgPanel = CreatePanel("Background", canvasGo.transform, Vector2.zero, Vector2.one, BgColor, null);

        // 6. Header Card (Top 90% - 97.5%)
        GameObject headerCard = CreateCard("HeaderCard", canvasGo.transform,
            new Vector2(0.05f, 0.905f), new Vector2(0.95f, 0.975f), CardColor, roundedSprite);

        CreateText("AppTitle", headerCard.transform,
            new Vector2(0.04f, 0.45f), new Vector2(0.72f, 0.90f),
            "Media Compressor", 38, FontStyle.Bold, TextPrimary, TextAnchor.MiddleLeft, uiFont);

        CreateText("AppSubtitle", headerCard.transform,
            new Vector2(0.04f, 0.12f), new Vector2(0.74f, 0.46f),
            "Android Hardware MediaCodec  •  Image & Video", 22, FontStyle.Normal, TextSecondary, TextAnchor.MiddleLeft, uiFont);

        GameObject pillBadge = CreateCard("CodecBadge", headerCard.transform,
            new Vector2(0.75f, 0.28f), new Vector2(0.96f, 0.72f), new Color(0.118f, 0.227f, 0.373f, 1f), roundedSprite);
        CreateText("CodecBadgeText", pillBadge.transform,
            Vector2.zero, Vector2.one,
            "H.264 / JPEG", 20, FontStyle.Bold, new Color(0.376f, 0.647f, 0.980f, 1f), TextAnchor.MiddleCenter, uiFont);

        // 7. Media Preview Card (47% - 89%)
        GameObject previewCard = CreateCard("PreviewContainer", canvasGo.transform,
            new Vector2(0.05f, 0.470f), new Vector2(0.95f, 0.890f), CardColor, roundedSprite);

        GameObject previewInner = CreateCard("PreviewFrame", previewCard.transform,
            new Vector2(0.02f, 0.025f), new Vector2(0.98f, 0.975f), CardInnerColor, roundedSprite);
        previewInner.AddComponent<RectMask2D>();

        // Empty-state Placeholder
        GameObject placeholderGo = new GameObject("PreviewPlaceholder", typeof(RectTransform));
        placeholderGo.transform.SetParent(previewInner.transform, false);
        RectTransform phRect = placeholderGo.GetComponent<RectTransform>();
        phRect.anchorMin = Vector2.zero;
        phRect.anchorMax = Vector2.one;
        phRect.offsetMin = Vector2.zero;
        phRect.offsetMax = Vector2.zero;

        CreateText("PlaceholderTitle", placeholderGo.transform,
            new Vector2(0.1f, 0.50f), new Vector2(0.9f, 0.62f),
            "No Media Selected", 34, FontStyle.Bold, TextSecondary, TextAnchor.MiddleCenter, uiFont);
        CreateText("PlaceholderHint", placeholderGo.transform,
            new Vector2(0.1f, 0.36f), new Vector2(0.9f, 0.50f),
            "Pick an image or video from Gallery,\nor capture directly with Camera.", 24, FontStyle.Normal, new Color(0.42f, 0.48f, 0.57f, 1f), TextAnchor.MiddleCenter, uiFont);

        // RawImage with AspectRatioFitter
        GameObject rawGo = new GameObject("RawImagePreview", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        rawGo.transform.SetParent(previewInner.transform, false);
        RectTransform rawRect = rawGo.GetComponent<RectTransform>();
        rawRect.anchorMin = Vector2.zero;
        rawRect.anchorMax = Vector2.one;
        rawRect.offsetMin = Vector2.zero;
        rawRect.offsetMax = Vector2.zero;

        RawImage rawImage = rawGo.GetComponent<RawImage>();
        rawImage.color = Color.white;
        rawGo.SetActive(false);

        AspectRatioFitter aspectFitter = rawGo.GetComponent<AspectRatioFitter>();
        aspectFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        aspectFitter.aspectRatio = 16f / 9f;

        // Top-Left Comparison Badge on Preview
        GameObject previewBadge = CreateCard("PreviewBadge", previewInner.transform,
            new Vector2(0.03f, 0.89f), new Vector2(0.30f, 0.96f), AccentEmerald, roundedSprite);
        Image previewBadgeBg = previewBadge.GetComponent<Image>();
        Text previewBadgeText = CreateText("BadgeText", previewBadge.transform,
            Vector2.zero, Vector2.one,
            "COMPRESSED", 20, FontStyle.Bold, TextPrimary, TextAnchor.MiddleCenter, uiFont);
        previewBadge.SetActive(false);

        // 8. Stats & Progress Card (29.5% - 45.5%)
        GameObject statsCard = CreateCard("StatsCard", canvasGo.transform,
            new Vector2(0.05f, 0.295f), new Vector2(0.95f, 0.455f), CardColor, roundedSprite);

        // Progress Header + Bar
        CreateText("ProgressLabel", statsCard.transform,
            new Vector2(0.04f, 0.76f), new Vector2(0.65f, 0.94f),
            "COMPRESSION PROGRESS", 20, FontStyle.Bold, TextSecondary, TextAnchor.MiddleLeft, uiFont);

        Text progressText = CreateText("ProgressText", statsCard.transform,
            new Vector2(0.65f, 0.76f), new Vector2(0.96f, 0.94f),
            "Idle", 22, FontStyle.Bold, AccentBlue, TextAnchor.MiddleRight, uiFont);

        GameObject progressTrack = CreateCard("ProgressTrack", statsCard.transform,
            new Vector2(0.04f, 0.64f), new Vector2(0.96f, 0.73f), CardInnerColor, roundedSprite);

        GameObject progressFillGo = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
        progressFillGo.transform.SetParent(progressTrack.transform, false);
        RectTransform fillRect = progressFillGo.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        Image progressFill = progressFillGo.GetComponent<Image>();
        progressFill.sprite = roundedSprite;
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod = Image.FillMethod.Horizontal;
        progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        progressFill.fillAmount = 0f;
        progressFill.color = AccentBlue;

        // Two-Column Size Metrics
        GameObject origBox = CreateCard("OriginalMetricBox", statsCard.transform,
            new Vector2(0.04f, 0.24f), new Vector2(0.485f, 0.58f), CardInnerColor, roundedSprite);
        CreateText("OriginalLabel", origBox.transform,
            new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.90f),
            "ORIGINAL SIZE", 18, FontStyle.Bold, TextSecondary, TextAnchor.MiddleLeft, uiFont);
        Text origSizeText = CreateText("OriginalSizeText", origBox.transform,
            new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.56f),
            "--", 26, FontStyle.Bold, AccentAmber, TextAnchor.MiddleLeft, uiFont);

        GameObject compBox = CreateCard("CompressedMetricBox", statsCard.transform,
            new Vector2(0.515f, 0.24f), new Vector2(0.96f, 0.58f), CardInnerColor, roundedSprite);
        CreateText("CompressedLabel", compBox.transform,
            new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.90f),
            "COMPRESSED SIZE", 18, FontStyle.Bold, TextSecondary, TextAnchor.MiddleLeft, uiFont);
        Text compSizeText = CreateText("CompressedSizeText", compBox.transform,
            new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.56f),
            "--", 26, FontStyle.Bold, AccentEmerald, TextAnchor.MiddleLeft, uiFont);

        // Status Line
        Text statusText = CreateText("StatusText", statsCard.transform,
            new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.21f),
            "Ready. Select or capture media to begin.", 21, FontStyle.Normal, TextSecondary, TextAnchor.MiddleLeft, uiFont);

        // 9. Toggle Comparison Button (23.0% - 28.2%)
        GameObject toggleGo = CreateCard("Btn_TogglePreview", canvasGo.transform,
            new Vector2(0.05f, 0.230f), new Vector2(0.95f, 0.282f), BtnToggleColor, roundedSprite);
        Button toggleBtn = toggleGo.AddComponent<Button>();
        toggleBtn.targetGraphic = toggleGo.GetComponent<Image>();
        CreateText("Text", toggleGo.transform,
            Vector2.zero, Vector2.one,
            "Switch to Original Preview", 26, FontStyle.Bold, TextPrimary, TextAnchor.MiddleCenter, uiFont);

        // 10. 2x2 Action Buttons Grid (7.5% - 21.5%)
        GameObject buttonGrid = new GameObject("ButtonGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        buttonGrid.transform.SetParent(canvasGo.transform, false);
        RectTransform gridRect = buttonGrid.GetComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0.05f, 0.075f);
        gridRect.anchorMax = new Vector2(0.95f, 0.215f);
        gridRect.offsetMin = Vector2.zero;
        gridRect.offsetMax = Vector2.zero;

        GridLayoutGroup grid = buttonGrid.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(474, 122);
        grid.spacing = new Vector2(24, 20);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.childAlignment = TextAnchor.MiddleCenter;

        CreateButton(buttonGrid.transform, "Btn_PickImage", "Pick Image\n(Gallery)", manager.OnPickImageClicked, BtnPickImg, roundedSprite, uiFont);
        CreateButton(buttonGrid.transform, "Btn_PickVideo", "Pick Video\n(Gallery)", manager.OnPickVideoClicked, BtnPickVid, roundedSprite, uiFont);
        CreateButton(buttonGrid.transform, "Btn_CaptureImage", "Take Photo\n(Camera)", manager.OnCaptureImageClicked, BtnTakePhoto, roundedSprite, uiFont);
        CreateButton(buttonGrid.transform, "Btn_RecordVideo", "Record Video\n(Camera)", manager.OnRecordVideoClicked, BtnRecVid, roundedSprite, uiFont);

        // 11. Footer Cache Utility Button (2.0% - 6.2%)
        GameObject clearGo = CreateCard("Btn_ClearCache", canvasGo.transform,
            new Vector2(0.05f, 0.020f), new Vector2(0.95f, 0.062f), BtnClearColor, roundedSprite);
        Button clearBtn = clearGo.AddComponent<Button>();
        clearBtn.targetGraphic = clearGo.GetComponent<Image>();
        UnityEventTools.AddPersistentListener(clearBtn.onClick, manager.OnUploadCompletedDemo);
        CreateText("Text", clearGo.transform,
            Vector2.zero, Vector2.one,
            "Clear Local Cache (Post-Upload Cleanup)", 22, FontStyle.Bold, TextSecondary, TextAnchor.MiddleCenter, uiFont);

        // 12. Wire references to MediaPickerManager
        SerializedObject so = new SerializedObject(manager);
        so.FindProperty("previewImage").objectReferenceValue = rawImage;
        so.FindProperty("previewAspectFitter").objectReferenceValue = aspectFitter;
        so.FindProperty("previewPlaceholder").objectReferenceValue = placeholderGo;
        so.FindProperty("previewBadge").objectReferenceValue = previewBadge;
        so.FindProperty("previewBadgeText").objectReferenceValue = previewBadgeText;
        so.FindProperty("previewBadgeBackground").objectReferenceValue = previewBadgeBg;
        so.FindProperty("videoPlayer").objectReferenceValue = videoPlayer;
        so.FindProperty("statusText").objectReferenceValue = statusText;
        so.FindProperty("originalSizeText").objectReferenceValue = origSizeText;
        so.FindProperty("compressedSizeText").objectReferenceValue = compSizeText;
        so.FindProperty("progressBarFill").objectReferenceValue = progressFill;
        so.FindProperty("progressText").objectReferenceValue = progressText;
        so.FindProperty("togglePreviewButton").objectReferenceValue = toggleBtn;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("Media Picker Scene updated with modern dark-mode portfolio UI.");
    }

    private static GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color, Sprite sprite)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = go.GetComponent<Image>();
        img.color = color;
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.4f;
        }
        return go;
    }

    private static GameObject CreateCard(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color, Sprite sprite)
    {
        return CreatePanel(name, parent, anchorMin, anchorMax, color, sprite);
    }

    private static Text CreateText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        string content, int fontSize, FontStyle style, Color color, TextAnchor alignment, Font font)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Text txt = go.GetComponent<Text>();
        txt.text = content;
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = alignment;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Truncate;
        if (font != null) txt.font = font;
        return txt;
    }

    private static void CreateButton(Transform parent, string name, string labelText,
        UnityEngine.Events.UnityAction action, Color btnColor, Sprite sprite, Font font)
    {
        GameObject btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(parent, false);

        Image img = btnGo.GetComponent<Image>();
        img.color = btnColor;
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.4f;
        }

        Button btn = btnGo.GetComponent<Button>();
        btn.targetGraphic = img;
        UnityEventTools.AddPersistentListener(btn.onClick, action);

        CreateText("Text", btnGo.transform, Vector2.zero, Vector2.one,
            labelText, 25, FontStyle.Bold, TextPrimary, TextAnchor.MiddleCenter, font);
    }

    private static Font GetDefaultFont()
    {
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return f;
    }

    private static Sprite EnsureRoundedSprite()
    {
        string dir = Path.GetDirectoryName(RoundedSpritePath);
        if (!Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        if (File.Exists(RoundedSpritePath))
        {
            File.Delete(RoundedSpritePath);
        }

        const int size = 128;
        const int radius = 20;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0, Mathf.Max(radius - x, x - (size - 1 - radius)));
                float dy = Mathf.Max(0, Mathf.Max(radius - y, y - (size - 1 - radius)));
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(RoundedSpritePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(RoundedSpritePath, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(RoundedSpritePath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteBorder = new Vector4(24, 24, 24, 24);
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            TextureImporterSettings tis = new TextureImporterSettings();
            importer.ReadTextureSettings(tis);
            tis.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(tis);
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(RoundedSpritePath);
    }
}
#endif

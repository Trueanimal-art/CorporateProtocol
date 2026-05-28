using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class RetentionPrefabGenerator
{
    private const string WidgetsFolder = "Assets/Prefabs/Retention/Widgets";
    private const string PrefabsFolder = "Assets/Prefabs/Retention";
    private const string ResourcesFolder = "Assets/Resources/Retention";
    private const string InterFontPath = "Assets/Fonts/Inter/Inter_28pt-Regular SDF.asset";
    private const string ArialFontPath = "Assets/Fonts/ARIAL/ARIAL SDF.asset";

    [MenuItem("WorkForUncle/Retention/Generate Overlay Prefabs")]
    public static void Generate()
    {
        EnsureFolders();

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(InterFontPath);
        if (font == null)
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ArialFontPath);

        GameObject daily = CreateInfoWidget("DailyProtocolWidget", "DailyProtocolTitle", "ПРОТОКОЛ", "DailyProtocolValue", "Протокол дня · анализ паттернов", 66f, font);
        GameObject rotating = CreateInfoWidget("RotatingMessageWidget", "RotatingMessageTitle", "СИГНАЛ", "RotatingMessageValue", "Система наблюдения активна.", 66f, font);
        GameObject memory = CreateInfoWidget("MemoryWidget", "MemoryTitle", "АРХИВ", "MemoryValue", "Архив сверяется в сигнале.", 66f, font);
        GameObject streak = CreateInfoWidget("LoginStreakWidget", "LoginStreakTitle", "СЕРИЯ", "LoginStreakValue", "1 день наблюдения", 66f, font);
        GameObject clearance = CreateSecurityWidget(font);
        GameObject alert = CreateAlertWidget(font);

        SavePrefab(daily, WidgetsFolder + "/DailyProtocolWidget.prefab");
        SavePrefab(rotating, WidgetsFolder + "/RotatingMessageWidget.prefab");
        SavePrefab(memory, WidgetsFolder + "/MemoryWidget.prefab");
        SavePrefab(streak, WidgetsFolder + "/LoginStreakWidget.prefab");
        SavePrefab(clearance, WidgetsFolder + "/SecurityClearanceWidget.prefab");
        SavePrefab(alert, WidgetsFolder + "/RareAlertWidget.prefab");

        Object.DestroyImmediate(daily);
        Object.DestroyImmediate(rotating);
        Object.DestroyImmediate(memory);
        Object.DestroyImmediate(streak);
        Object.DestroyImmediate(clearance);
        Object.DestroyImmediate(alert);

        GenerateOverlayCanvas(font);
        GenerateSystemPrefab();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[RetentionPrefabGenerator] Retention prefabs generated.");
    }

    private static void GenerateOverlayCanvas(TMP_FontAsset font)
    {
        GameObject canvasObject = new GameObject("RetentionOverlayCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(RetentionOverlayView));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        canvas.pixelPerfect = false;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GraphicRaycaster raycaster = canvasObject.GetComponent<GraphicRaycaster>();
        raycaster.enabled = false;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.anchorMin = Vector2.zero;
        canvasRect.anchorMax = Vector2.one;
        canvasRect.offsetMin = Vector2.zero;
        canvasRect.offsetMax = Vector2.zero;

        GameObject scanline = CreateRect("ScanlineVeil", canvasRect);
        Image scanlineImage = scanline.AddComponent<Image>();
        scanlineImage.color = new Color(0.22f, 0.85f, 0.78f, 0.025f);
        scanlineImage.raycastTarget = false;

        GameObject safeArea = CreateRect("SafeArea", canvasRect);
        safeArea.AddComponent<RetentionSafeArea>();
        RectTransform safeRect = safeArea.GetComponent<RectTransform>();

        GameObject menuStack = CreateRect("MenuStack", safeRect);
        RectTransform menuRect = menuStack.GetComponent<RectTransform>();
        menuRect.anchorMin = new Vector2(0f, 1f);
        menuRect.anchorMax = new Vector2(0f, 1f);
        menuRect.pivot = new Vector2(0f, 1f);
        menuRect.anchoredPosition = new Vector2(44f, -74f);
        menuRect.sizeDelta = new Vector2(455f, 236f);

        VerticalLayoutGroup vertical = menuStack.AddComponent<VerticalLayoutGroup>();
        vertical.spacing = 10f;
        vertical.padding = new RectOffset(0, 0, 0, 0);
        vertical.childControlWidth = true;
        vertical.childControlHeight = false;
        vertical.childForceExpandWidth = true;
        vertical.childForceExpandHeight = false;

        ContentSizeFitter fitter = menuStack.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        InstantiateWidget("DailyProtocolWidget", menuRect);
        InstantiateWidget("RotatingMessageWidget", menuRect);
        InstantiateWidget("LoginStreakWidget", menuRect);

        GameObject clearance = InstantiateWidget("SecurityClearanceWidget", safeRect);
        RectTransform clearanceRect = clearance.GetComponent<RectTransform>();
        clearanceRect.anchorMin = new Vector2(1f, 1f);
        clearanceRect.anchorMax = new Vector2(1f, 1f);
        clearanceRect.pivot = new Vector2(1f, 1f);
        clearanceRect.anchoredPosition = new Vector2(-34f, -18f);
        clearanceRect.sizeDelta = new Vector2(340f, 30f);

        GameObject alert = InstantiateWidget("RareAlertWidget", safeRect);
        RectTransform alertRect = alert.GetComponent<RectTransform>();
        alertRect.anchorMin = new Vector2(0.5f, 1f);
        alertRect.anchorMax = new Vector2(0.5f, 1f);
        alertRect.pivot = new Vector2(0.5f, 1f);
        alertRect.anchoredPosition = new Vector2(0f, -22f);
        alertRect.sizeDelta = new Vector2(460f, 48f);

        AssignFont(canvasObject, font);
        SavePrefab(canvasObject, ResourcesFolder + "/RetentionOverlayCanvas.prefab");
        SavePrefab(canvasObject, PrefabsFolder + "/RetentionOverlayCanvas.prefab");
        Object.DestroyImmediate(canvasObject);
    }

    private static void GenerateSystemPrefab()
    {
        GameObject system = new GameObject("RetentionSystem", typeof(RetentionSystem));
        SavePrefab(system, ResourcesFolder + "/RetentionSystem.prefab");
        SavePrefab(system, PrefabsFolder + "/RetentionSystem.prefab");
        Object.DestroyImmediate(system);
    }

    private static GameObject CreateInfoWidget(string objectName, string titleObjectName, string title, string valueObjectName, string value, float height, TMP_FontAsset font)
    {
        GameObject widget = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        RectTransform rect = widget.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(470f, height);

        Image image = widget.GetComponent<Image>();
        image.color = new Color(0.012f, 0.024f, 0.03f, 0.2f);
        image.raycastTarget = false;

        LayoutElement layout = widget.GetComponent<LayoutElement>();
        layout.preferredHeight = height;
        layout.minHeight = height;

        AddAccentBar(rect, new Color(0.58f, 1f, 0.86f, 0.2f));
        CreateText(rect, titleObjectName, title, font, 14.5f, FontStyles.Bold, new Color(0.62f, 1f, 0.88f, 0.74f), new Vector2(20f, 43f), new Vector2(-20f, -8f), TextAlignmentOptions.Left);
        CreateText(rect, valueObjectName, value, font, 19.5f, FontStyles.Normal, new Color(0.9f, 0.98f, 0.96f, 0.9f), new Vector2(20f, 10f), new Vector2(-20f, -30f), TextAlignmentOptions.Left);
        return widget;
    }

    private static GameObject CreateSecurityWidget(TMP_FontAsset font)
    {
        GameObject widget = new GameObject("SecurityClearanceWidget", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(LayoutElement));
        RectTransform rect = widget.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(340f, 30f);

        Image image = widget.GetComponent<Image>();
        image.color = new Color(0.012f, 0.024f, 0.03f, 0.25f);
        image.raycastTarget = false;

        AddAccentBar(rect, new Color(0.68f, 0.9f, 1f, 0.28f));
        CreateText(rect, "ClearanceTitle", "", font, 10f, FontStyles.Bold, new Color(0.56f, 0.84f, 1f, 0.6f), new Vector2(14f, 22f), new Vector2(-14f, -4f), TextAlignmentOptions.Left);
        CreateText(rect, "ClearanceValue", "Наблюдение активно", font, 16.5f, FontStyles.Normal, new Color(0.86f, 0.97f, 0.94f, 0.78f), new Vector2(14f, 4f), new Vector2(-14f, -4f), TextAlignmentOptions.Center);
        CreateText(rect, "SuspicionValue", "", font, 12f, FontStyles.Normal, new Color(0.76f, 0.96f, 0.9f, 0.6f), new Vector2(84f, 22f), new Vector2(-12f, -4f), TextAlignmentOptions.Right);
        CreateText(rect, "ObservationValue", "", font, 12f, FontStyles.Normal, new Color(0.62f, 0.82f, 0.84f, 0.5f), new Vector2(84f, 4f), new Vector2(-12f, -20f), TextAlignmentOptions.Right);
        return widget;
    }

    private static GameObject CreateAlertWidget(TMP_FontAsset font)
    {
        GameObject widget = new GameObject("RareAlertWidget", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(LayoutElement));
        RectTransform rect = widget.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(460f, 48f);

        Image image = widget.GetComponent<Image>();
        image.color = new Color(0.014f, 0.026f, 0.032f, 0.22f);
        image.raycastTarget = false;

        CanvasGroup group = widget.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        AddAccentBar(rect, new Color(0.9f, 0.35f, 0.42f, 0.24f));
        CreateText(rect, "RareAlertCaption", "SYSTEM NOTICE", font, 10.5f, FontStyles.Bold, new Color(0.58f, 1f, 0.86f, 0.7f), new Vector2(18f, 30f), new Vector2(-18f, -6f), TextAlignmentOptions.Center);
        CreateText(rect, "RareAlertValue", "Система наблюдения активна.", font, 17.5f, FontStyles.Normal, new Color(1f, 1f, 1f, 0.88f), new Vector2(18f, 8f), new Vector2(-18f, -21f), TextAlignmentOptions.Center);
        return widget;
    }

    private static void AddAccentBar(RectTransform parent, Color color)
    {
        GameObject bar = new GameObject("AccentBar", typeof(RectTransform), typeof(Image));
        RectTransform rect = bar.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = new Vector2(3f, 0f);
        rect.anchoredPosition = Vector2.zero;

        Image image = bar.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    private static TMP_Text CreateText(RectTransform parent, string objectName, string value, TMP_FontAsset font, float fontSize, FontStyles fontStyle, Color color, Vector2 offsetMin, Vector2 offsetMax, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.color = color;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.alignment = alignment;
        text.raycastTarget = false;

        if (font != null)
            text.font = font;

        return text;
    }

    private static GameObject CreateRect(string objectName, RectTransform parent)
    {
        GameObject obj = new GameObject(objectName, typeof(RectTransform));
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return obj;
    }

    private static GameObject InstantiateWidget(string widgetName, RectTransform parent)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(WidgetsFolder + "/" + widgetName + ".prefab");
        GameObject instance;

        if (source != null)
            instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
        else
            instance = new GameObject(widgetName, typeof(RectTransform));

        RectTransform rect = instance.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return instance;
    }

    private static void AssignFont(GameObject root, TMP_FontAsset font)
    {
        if (font == null)
            return;

        TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
            texts[i].font = font;
    }

    private static void SavePrefab(GameObject root, string path)
    {
        PrefabUtility.SaveAsPrefabAsset(root, path);
    }

    private static void EnsureFolders()
    {
        EnsureFolder("Assets/Prefabs", "Retention");
        EnsureFolder("Assets/Prefabs/Retention", "Widgets");
        EnsureFolder("Assets", "Resources");
        EnsureFolder("Assets/Resources", "Retention");
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder(parent, child);
    }
}

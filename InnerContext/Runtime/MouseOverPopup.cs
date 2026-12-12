using Il2CppInterop.Runtime.Injection;
using UnityEngine.Rendering;
using InnerContext.Media;
using InnerContext.Compat;
using Color = UnityEngine.Color;
using Vector2 = UnityEngine.Vector2;
using Vector3 = UnityEngine.Vector3;
namespace InnerContext.Runtime;
public class MouseOverPopupParameters
{
    public PassiveUiElement? RelatedButton { get; set; } = null;
    public Func<bool>? RelatedPredicate { get; set; } = null;
    public Func<VVector2>? RelatedPosition { get; set; } = null;
    public Func<float>? RelatedValue { get; set; } = null;
    public bool CanPileCursor { get; set; } = false;
    public Action? OnClick { get; set; } = null;
    public Image? Icon { get; set; } = null;
}

public class MouseOverPopup : MonoBehaviour
{
    private MetaScreen myScreen = null!;
    private SpriteRenderer background = null!;
    private SpriteRenderer icon = null!;
    private SpriteRenderer valueViewer = null!;
    private VVector2 screenSize;
    public MouseOverPopupParameters Parameters { get; set; } = new MouseOverPopupParameters();
    private SpriteMask mask = null!;
    public bool Piled { get; private set; }
    private BoxCollider2D Collider { get; set; }
    public PassiveUiElement? RelatedObject => Parameters.RelatedButton;

    private InnerContext.Compat.Size lastSize = new(0f, 0f);
    private bool followMouseCursor = false;

#if ANDROID
    private float lastEditTime = 0f;
#endif
    static MouseOverPopup()
    {
        ClassInjector.RegisterTypeInIl2Cpp<MouseOverPopup>();
    }

    public void Awake()
    {
        background = UnityHelper.CreateObject<SpriteRenderer>("Background", transform, Vector3.zero, LayerExpansion.GetUILayer());
        background.sprite = NebulaAsset.SharpWindowBackgroundSprite.GetSprite();
        background.drawMode = SpriteDrawMode.Sliced;
        background.tileMode = SpriteTileMode.Continuous;
        background.color = new Color(0.14f, 0.14f, 0.14f, 1f);

        var button = background.gameObject.SetUpButton(false);
        button.OnMouseOver.AddListener(() => Piled = true);
        button.OnMouseOut.AddListener(() => Piled = false);
        button.OnClick.AddListener(() => Parameters.OnClick?.Invoke());
        Collider = button.gameObject.AddComponent<BoxCollider2D>();
        this.Collider.isTrigger = true;

        valueViewer = UnityHelper.CreateObject<SpriteRenderer>("Value", transform, new(0f,0f,-1f), LayerExpansion.GetUILayer());
        valueViewer.sprite = VanillaAsset.FullScreenSprite;
        valueViewer.gameObject.SetActive(false);
        valueViewer.transform.localScale = new(1f, 0.03f);

        icon = UnityHelper.CreateObject<SpriteRenderer>("Icon", transform, new(0f, 0f, -1f), LayerExpansion.GetUILayer());
        icon.gameObject.SetActive(false);

        var group = UnityHelper.CreateObject<SortingGroup>("Group", transform, Vector3.zero);
        mask = UnityHelper.CreateObject<SpriteMask>("Mask", group.transform, Vector3.zero);
        mask.sprite = VanillaAsset.FullScreenSprite;
        mask.transform.localScale = new Vector3(1f, 1f);
        
        screenSize = new Vector2(7f, 4f);
        myScreen = MetaScreen.GenerateScreen(screenSize,group.transform,Vector3.zero,false,false,false);

        gameObject.SetActive(false);
    }
    public void Irrelevantize()
    {
        Parameters = new();
    }

    private static Vector3 ScreenToPopupPoint(Vector3 position, int layer)
    {
        var camera = UnityHelper.FindCamera(layer);
        if (!camera) return Vector3.zero;
        position.z = Mathf.Clamp(200f, camera.nearClipPlane + 1f, camera.farClipPlane - 1f);
        return camera.ScreenToWorldPoint(position);
    }

    public void SetWidgetOld(PassiveUiElement? related, IMetaWidgetOld? widget)
    {
        myScreen.SetWidget(null);

        followMouseCursor = false;
        Parameters = new();

        if (widget == null) {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);

        Parameters.RelatedButton = related;
        var camera = UnityHelper.FindCamera(LayerExpansion.GetUILayer());
        if (!camera) { gameObject.SetActive(false); return; }
        transform.SetParent(camera.transform, false);

        var mousePosition = Input.mousePosition;
        bool isLeft = mousePosition.x < Screen.width / 2f;
        bool isLower = mousePosition.y < Screen.height / 2f;

        float height = myScreen.SetWidget(widget, out var width);

        if (width.min > width.max)
        {
            gameObject.SetActive(false);
            return;
        }

        float[] xRange = new float[2], yRange = new float[2];
        xRange[0] = -screenSize.x / 2f - 0.15f;
        yRange[1] = screenSize.y / 2f + 0.15f;
        xRange[1] = xRange[0] + (width.max - width.min) + 0.3f;
        yRange[0] = yRange[1] - height - 0.3f;

        VVector3 anchorPoint = new(xRange[isLeft ? 0 : 1], yRange[isLower ? 0 : 1]);

        VVector3 pos = ScreenToPopupPoint(Input.mousePosition, LayerExpansion.GetUILayer());
        transform.position = pos - anchorPoint;

        //Correcting indications that are out of scope
        {
            VVector2 lower = ScreenToPopupPoint(new(10f, 10f), LayerExpansion.GetUILayer());
            VVector2 upper = ScreenToPopupPoint(new(Screen.width - 10f, Screen.height - 10f), LayerExpansion.GetUILayer());
            float diff;

            VVector3 adjustedPos = transform.GetPositionFast();

            diff = (adjustedPos.x + xRange[0]) - lower.x;
            if (diff < 0f) adjustedPos.x -= diff;

            diff = (adjustedPos.y + yRange[0]) - lower.y;
            if (diff < 0f) adjustedPos.y -= diff;

            diff = (adjustedPos.x + xRange[1]) - upper.x;
            if (diff > 0f) adjustedPos.x -= diff;

            diff = (adjustedPos.y + yRange[1]) - upper.y;
            if (diff > 0f) adjustedPos.y -= diff;

            transform.position = adjustedPos;
        }
#if ANDROID
        lastEditTime = Time.time;
#endif

        UpdateArea(new((width.min + width.max) / 2f, screenSize.y / 2f - height / 2f), new((width.max - width.min) + 0.22f, height + 0.1f));
        Update();
    }

    void UpdateArea(VVector2 localPos, VVector2 localScale)
    {
        VVector3 localPos3 = localPos.AsVector3(1f);

        background.transform.localPosition = localPos3;
        background.size = localScale;

        this.Collider.size = localScale;

        mask.transform.localPosition = localPos.AsUnityVector3();
        mask.transform.localScale = localScale.AsUnityVector3();
    }

    public void SetWidget(PassiveUiElement? related, InnerContext.Media.GUIWidget? widget, bool followMouseCursor = false)
    {
        myScreen.SetWidget(null);

        Parameters = new();

        if (widget == null)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);

        Parameters.RelatedButton = related;
        var camera = UnityHelper.FindCamera(LayerExpansion.GetUILayer());
        if (!camera) { gameObject.SetActive(false); return; }
        transform.SetParent(camera.transform, false);

        myScreen.SetWidget(widget, new VVector2(0.5f, 0.5f), out var size);

        this.followMouseCursor = followMouseCursor;
        this.lastSize = size;
        var scale = new VVector2(lastSize.Width + 0.22f, lastSize.Height + 0.1f);

        var imagePos = scale * 0.5f - new VVector2(0.55f,0.55f);
        var imageScale = 0.38f;
        if (imagePos.y < 0f)
        {
            imageScale = Mathn.Max(0.15f, imageScale + (imagePos.y * 0.6f));
            imagePos.y = 0f;
        }
        else imagePos.y *= -1f;
        myScreen.SetBackImage(widget.BackImage,
            widget.GrayoutedBackImage ? 0.03f : 0.6f,
            widget.GrayoutedBackImage ? 0.46f : 0.4f, 
            imagePos, scale, imageScale, widget.GrayoutedBackImage);

#if ANDROID
        lastEditTime = Time.time;
#endif

        UpdateArea(new(0f, 0f), scale);
        UpdatePosition();

        Update();
    }

    public void UpdatePosition(VVector2? screenPosition = null, bool smoothedCenter = false) {
        var width = Screen.width;
        var height = Screen.height;

        VVector2 screenPos = screenPosition ?? Input.mousePosition;
        bool isLeft = screenPos.x < width / 2f;
        bool isLower = screenPos.y < height / 2f;

        float smoothX = 0f;
        float smoothY = 0f;
        if (smoothedCenter)
        {
            float xCenter = (width / 2f - screenPos.x) / 200f;
            float yCenter = (height / 2f - screenPos.y) / 200f;
            smoothX = Mathn.Max(0f, 1f - Mathn.Abs(xCenter));
            smoothY = Mathn.Max(0f, 1f - Mathn.Abs(yCenter));
        }

        float[] xRange = [
            -lastSize.Width * 0.5f - 0.15f,
            lastSize.Width * 0.5f + 0.15f
            ];
        float[] yRange = [
            -lastSize.Height * 0.5f - 0.15f,
            lastSize.Height * 0.5f + 0.15f
            ];

        VVector2 anchorPoint = new(Mathn.Lerp(xRange[isLeft ? 0 : 1], 0f, smoothX), Mathn.Lerp(yRange[isLower ? 0 : 1], 0f, smoothY));

        VVector3 pos = ScreenToPopupPoint(screenPos.AsUnityVector3(), LayerExpansion.GetUILayer());
        transform.position = pos - anchorPoint.AsVector3();

        //Correcting indications that are out of scope
        {
            var lower = ScreenToPopupPoint(new(10f, 10f), LayerExpansion.GetUILayer());
            var upper = ScreenToPopupPoint(new(width - 10f, height - 10f), LayerExpansion.GetUILayer());
            float diff;

            VVector3 currentPos = transform.position;

            diff = (currentPos.x + xRange[0]) - lower.x;
            if (diff < 0f) currentPos.x -= diff;

            diff = (currentPos.y + yRange[0]) - lower.y;
            if (diff < 0f) currentPos.y -= diff;

            diff = (currentPos.x + xRange[1]) - upper.x;
            if (diff > 0f) currentPos.x -= diff;

            diff = (currentPos.y + yRange[1]) - upper.y;
            if (diff > 0f) currentPos.y -= diff;

            transform.position = currentPos;
        }
    }

    public void SetRelatedPredicate(Func<bool> predicate)
    {
        this.Parameters.RelatedPredicate = predicate;
    }
    public void SetRelatedPosition(Func<VVector2> position)
    {
        this.Parameters.RelatedPosition = position;
    }

    public void SetRelatedValue(Func<float> value)
    {
        this.Parameters.RelatedValue = value;
    }

    public void Update()
    {
        if (((Il2CppSystem.Object)Parameters.RelatedButton! != (Il2CppSystem.Object)null! && !Parameters.RelatedButton) || !(Parameters.RelatedPredicate?.Invoke() ?? true))
        {
            SetWidget(null, null);
        }
#if ANDROID
        else if (Time.time > lastEditTime + 0.5f && PassiveButtonManager.Instance.GetTouch(false).x > -1000f)
        {
            SetWidget(null, null);
        }
#endif

        if (followMouseCursor)
            UpdatePosition(Parameters.RelatedPosition?.Invoke());
        else if(Parameters.RelatedPosition != null)
            UpdatePosition(Parameters.RelatedPosition?.Invoke(), true);

        valueViewer.gameObject.SetActive(Parameters.RelatedValue != null);

        VVector2 backgroundBoundsSize = background.bounds.size;

        if (Parameters.RelatedValue != null)
        {
            float value = Mathn.Clamp(Parameters.RelatedValue.Invoke(), 0f, 1f);
            VVector3 valuePos = background.transform.localPosition;
            valuePos.z = -1f;
            valuePos.y -= (backgroundBoundsSize.y * 0.5f);
            valuePos.x += (backgroundBoundsSize.x * (value - 1f) * 0.5f);
            valueViewer.transform.localPosition = valuePos;
            valueViewer.transform.localScale = new(value * backgroundBoundsSize.x, 0.03f, 1f);
        }

        icon.gameObject.SetActive(Parameters.Icon != null);
        if(Parameters.Icon != null)
        {
            VVector3 valuePos = background.transform.localPosition;
            valuePos.z = -1f;
            valuePos.y += (backgroundBoundsSize.y * 0.5f);
            valuePos.x -= (backgroundBoundsSize.x * 0.5f);
            icon.transform.localPosition = valuePos;
            icon.sprite = Parameters.Icon.GetSprite();
        }

        Collider.enabled = Parameters.CanPileCursor;
    }

    public bool ShowAnyOverlay => gameObject.activeSelf;
    public bool ShowUnrelatedOverlay => ShowAnyOverlay && !RelatedObject;
}



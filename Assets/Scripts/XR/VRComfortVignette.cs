using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dynamic Peripheral Vignette / Comfort Tunneling for VR.
/// Physiological Basis:
/// Eliminates simulator sickness by constricting peripheral optical flow during rapid
/// yaw turns and forward acceleration, while keeping the central foveal view crystal clear.
/// </summary>
[DisallowMultipleComponent]
public class VRComfortVignette : MonoBehaviour
{
    [Header("Target Tracking")]
    [Tooltip("The drone or object whose physical velocity drives the vignette.")]
    public Rigidbody targetRigidbody;

    [Tooltip("The VR eye camera where the vignette is rendered. If unassigned, defaults to Camera.main.")]
    public Camera vrEyeCamera;

    [Header("Comfort Tuning")]
    [Tooltip("Enable or disable comfort tunneling dynamically.")]
    public bool isVignetteEnabled = true;

    [Tooltip("Maximum darkness of the peripheral vignette (0.0 = invisible, 1.0 = pitch black rim).")]
    [Range(0.2f, 1f)]
    public float maxVignetteIntensity = 0.72f;

    [Tooltip("Linear velocity (m/s) where the vignette begins fading in.")]
    public float linearSpeedThreshold = 2.5f;

    [Tooltip("Linear velocity (m/s) where the vignette reaches maximum intensity.")]
    public float linearSpeedMax = 9.0f;

    [Tooltip("Angular velocity (rad/s) where the vignette begins fading in (~23 deg/s).")]
    public float angularSpeedThreshold = 0.4f;

    [Tooltip("Angular velocity (rad/s) where the vignette reaches max intensity (~100 deg/s).")]
    public float angularSpeedMax = 1.8f;

    [Tooltip("How smoothly the vignette eases in and out.")]
    public float fadeSmoothing = 6.0f;

    /// <summary>
    /// Instantiated procedural WorldSpace Canvas holding the vignette image.
    /// </summary>
    private GameObject _canvasObj;

    /// <summary>
    /// RawImage component rendering the procedural radial gradient.
    /// </summary>
    private RawImage _vignetteRawImage;

    /// <summary>
    /// Procedurally generated radial alpha gradient texture.
    /// </summary>
    private Texture2D _vignetteTexture;

    /// <summary>
    /// Discovers references and constructs procedural canvas.
    /// </summary>
    private void Awake()
    {
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (sceneName != "Mission1" && sceneName != "Mission2")
        {
            enabled = false;
            GameObject existingCanvas = GameObject.Find("VR_Comfort_Vignette_Canvas");
            if (existingCanvas != null) Destroy(existingCanvas);
            Destroy(this);
            return;
        }

        ResolveReferences();
        CreateProceduralVignetteCanvas();
    }

    /// <summary>
    /// Re-validates references on startup.
    /// </summary>
    private void Start()
    {
        ResolveReferences();
    }

    /// <summary>
    /// Locates the eye camera and target rigidbody if not explicitly assigned in the Inspector.
    /// </summary>
    private void ResolveReferences()
    {
        if (vrEyeCamera == null)
        {
            vrEyeCamera = Camera.main;
        }

        if (targetRigidbody == null)
        {
            if (ServiceLocator.TryGet<DroneController>(out var dc))
            {
                targetRigidbody = dc.GetComponent<Rigidbody>();
            }
            else
            {
                var foundDrone = FindFirstObjectByType<DroneController>();
                if (foundDrone != null) targetRigidbody = foundDrone.GetComponent<Rigidbody>();
            }
        }
    }

    /// <summary>
    /// Evaluates linear speed and rotational angular velocity each frame, easing the vignette opacity.
    /// </summary>
    private void LateUpdate()
    {
        if (!isVignetteEnabled || _vignetteRawImage == null) return;

        if (targetRigidbody == null || vrEyeCamera == null)
        {
            ResolveReferences();
            if (targetRigidbody == null) return;
        }

        // Calculate velocity intensity
        float linearSpeed = targetRigidbody.linearVelocity.magnitude;
        float angularSpeed = targetRigidbody.angularVelocity.magnitude;

        float speedFactor = Mathf.InverseLerp(linearSpeedThreshold, linearSpeedMax, linearSpeed);
        float turnFactor = Mathf.InverseLerp(angularSpeedThreshold, angularSpeedMax, angularSpeed);

        float targetIntensity = Mathf.Clamp01(Mathf.Max(speedFactor, turnFactor)) * maxVignetteIntensity;

        // Smooth interpolation
        Color currentColor = _vignetteRawImage.color;
        float newAlpha = Mathf.Lerp(currentColor.a, targetIntensity, Time.deltaTime * fadeSmoothing);
        _vignetteRawImage.color = new Color(0f, 0f, 0f, newAlpha);
    }

    /// <summary>
    /// Generates a WorldSpace canvas parented to the VR camera near plane for zero-overhead peripheral masking.
    /// </summary>
    private void CreateProceduralVignetteCanvas()
    {
        if (vrEyeCamera == null) vrEyeCamera = Camera.main;
        if (vrEyeCamera == null) return;

        _canvasObj = new GameObject("VR_Comfort_Vignette_Canvas");
        _canvasObj.transform.SetParent(vrEyeCamera.transform, false);
        _canvasObj.transform.localPosition = new Vector3(0f, 0f, 0.35f);
        _canvasObj.transform.localRotation = Quaternion.identity;
        _canvasObj.transform.localScale = Vector3.one;

        Canvas canvas = _canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 32760;

        RectTransform rt = _canvasObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(1.4f, 1.4f);

        GameObject imgObj = new GameObject("VignetteTexture");
        imgObj.transform.SetParent(_canvasObj.transform, false);
        RectTransform imgRt = imgObj.AddComponent<RectTransform>();
        imgRt.sizeDelta = new Vector2(1.4f, 1.4f);

        _vignetteRawImage = imgObj.AddComponent<RawImage>();
        _vignetteTexture = GenerateRadialVignetteTexture(256);
        _vignetteRawImage.texture = _vignetteTexture;
        _vignetteRawImage.raycastTarget = false;
        _vignetteRawImage.color = new Color(0f, 0f, 0f, 0f);
    }

    /// <summary>
    /// Synthesizes a radial gradient texture with transparent center (inner 45%) and smooth falloff to solid rim.
    /// </summary>
    /// <param name="size">Texture width and height in pixels.</param>
    /// <returns>A new <see cref="Texture2D"/> instance.</returns>
    private Texture2D GenerateRadialVignetteTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = size / 2f;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center) / radius;
                // Soft radial gradient: transparent inner 45%, smooth falloff to solid edge
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((dist - 0.45f) * 2f));
                pixels[y * size + x] = new Color(0f, 0f, 0f, alpha);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    /// <summary>
    /// Destroys dynamically created texture and canvas resources upon component destruction.
    /// </summary>
    private void OnDestroy()
    {
        if (_vignetteTexture != null) Destroy(_vignetteTexture);
        if (_canvasObj != null) Destroy(_canvasObj);
    }
}

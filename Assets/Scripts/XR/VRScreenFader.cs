using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Universal persistent VR screen fader designed for Meta Quest 3S and XR headsets.
/// Persists across all scene transitions (<see cref="Object.DontDestroyOnLoad"/>).
/// Provides smooth cinematic black fade-ins and fade-outs across all missions, hiding
/// initial scene loading hitches, shader compilation, and asset decompression behind
/// a clean veil to prevent VR simulator sickness.
/// </summary>
public class VRScreenFader : MonoBehaviour
{
    private static VRScreenFader _instance;

    /// <summary>
    /// Gets the global persistent singleton instance of the screen fader, creating one if not present.
    /// </summary>
    public static VRScreenFader Instance
    {
        get
        {
            if (_instance == null)
            {
                CreatePersistentInstance();
            }
            return _instance;
        }
    }

    [Header("Fade Settings")]
    /// <summary>
    /// Delay before fading in (in seconds) after scene load. Hides initial level-load hitching.
    /// </summary>
    [Tooltip("Delay before fading in (in seconds). Hides initial level-load hitching.")]
    public float stabilizeDelay = 0.4f;

    /// <summary>
    /// Default duration of the fade-in transition (in seconds).
    /// </summary>
    [Tooltip("Duration of the fade-in transition (in seconds).")]
    public float defaultFadeInDuration = 0.8f;

    /// <summary>
    /// Default duration of the fade-out transition (in seconds).
    /// </summary>
    [Tooltip("Duration of the fade-out transition (in seconds).")]
    public float defaultFadeOutDuration = 0.4f;

    [Header("Appearance")]
    /// <summary>
    /// Color of the screen veil during fades. Defaults to opaque black.
    /// </summary>
    [Tooltip("Color tint of the screen veil during scene transitions and fades (defaults to opaque black).")]
    public Color fadeColor = Color.black;

    private GameObject _fadeCanvasObj;
    private Canvas _fadeCanvas;
    private RawImage _fadeImage;
    private Camera _targetCamera;
    private Coroutine _activeFadeRoutine;
    private float _currentAlpha = 1.0f;

    /// <summary>
    /// Current normalized opacity of the fade overlay (0.0 = completely transparent, 1.0 = completely opaque).
    /// </summary>
    public float CurrentAlpha => _currentAlpha;

    /// <summary>
    /// Automatically instantiates the persistent fader before any scene loads at runtime.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        CreatePersistentInstance();
    }

    /// <summary>
    /// Creates the persistent GameObject holding the <see cref="VRScreenFader"/> component if not already instantiated.
    /// </summary>
    private static void CreatePersistentInstance()
    {
        if (_instance != null) return;

        GameObject root = new GameObject("[VRScreenFader]");
        DontDestroyOnLoad(root);
        _instance = root.AddComponent<VRScreenFader>();
    }

    /// <summary>
    /// Unity Awake callback. Enforces singleton pattern, persists across scenes, and hooks scene loaded events.
    /// </summary>
    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureCanvasAndCamera();
        SetAlpha(1.0f);
    }

    /// <summary>
    /// Unity Start callback. Triggers the initial fade-in upon application startup.
    /// </summary>
    private void Start()
    {
        StartFade(0.0f, defaultFadeInDuration, stabilizeDelay);
    }

    /// <summary>
    /// Unity OnDestroy callback. Unregisters scene loaded event handler.
    /// </summary>
    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    /// <summary>
    /// Invoked whenever a new Unity scene finishes loading. Re-acquires active camera and starts fade-in.
    /// </summary>
    /// <param name="scene">The loaded scene.</param>
    /// <param name="mode">The load scene mode (Single or Additive).</param>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        _targetCamera = null;
        EnsureCanvasAndCamera();
        SetAlpha(1.0f);
        StartFade(0.0f, defaultFadeInDuration, stabilizeDelay);
    }

    /// <summary>
    /// Ensures that the world-space fade canvas is created and pinned in front of the active VR camera.
    /// </summary>
    private void EnsureCanvasAndCamera()
    {
        if (_targetCamera == null)
        {
            _targetCamera = Camera.main;
            if (_targetCamera == null) _targetCamera = FindFirstObjectByType<Camera>();
        }

        if (_fadeCanvasObj == null)
        {
            _fadeCanvasObj = new GameObject("VRFadeCanvas");
            _fadeCanvasObj.transform.SetParent(transform, false);

            _fadeCanvas = _fadeCanvasObj.AddComponent<Canvas>();
            _fadeCanvas.renderMode = RenderMode.WorldSpace;
            _fadeCanvas.sortingOrder = 32767;

            RectTransform rt = _fadeCanvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(3f, 3f);

            GameObject imgObj = new GameObject("FadeOverlay");
            imgObj.transform.SetParent(_fadeCanvasObj.transform, false);
            imgObj.transform.localPosition = Vector3.zero;
            imgObj.transform.localRotation = Quaternion.identity;

            RectTransform imgRt = imgObj.AddComponent<RectTransform>();
            imgRt.anchorMin = Vector2.zero;
            imgRt.anchorMax = Vector2.one;
            imgRt.sizeDelta = Vector2.zero;

            _fadeImage = imgObj.AddComponent<RawImage>();
            _fadeImage.raycastTarget = false;
            _fadeImage.texture = Texture2D.whiteTexture;
            _fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, _currentAlpha);
        }

        if (_targetCamera != null && _fadeCanvasObj != null)
        {
            _fadeCanvasObj.transform.SetParent(_targetCamera.transform, false);
            _fadeCanvasObj.transform.localPosition = new Vector3(0f, 0f, 0.20f); // 20cm in front of eye
            _fadeCanvasObj.transform.localRotation = Quaternion.identity;
            _fadeCanvasObj.transform.localScale = Vector3.one;
        }
    }

    /// <summary>
    /// Unity LateUpdate callback. Ensures the overlay canvas remains parented to the current active camera.
    /// </summary>
    private void LateUpdate()
    {
        // Keep canvas pinned in front of current camera
        if (_targetCamera == null || !_targetCamera.gameObject.activeInHierarchy)
        {
            _targetCamera = Camera.main;
            if (_targetCamera == null) _targetCamera = FindFirstObjectByType<Camera>();

            if (_targetCamera != null && _fadeCanvasObj != null)
            {
                _fadeCanvasObj.transform.SetParent(_targetCamera.transform, false);
                _fadeCanvasObj.transform.localPosition = new Vector3(0f, 0f, 0.20f);
                _fadeCanvasObj.transform.localRotation = Quaternion.identity;
                _fadeCanvasObj.transform.localScale = Vector3.one;
            }
        }
    }

    /// <summary>
    /// Immediately sets the alpha transparency of the fade overlay.
    /// </summary>
    /// <param name="alpha">Target alpha between 0.0 (transparent) and 1.0 (black).</param>
    public void SetAlpha(float alpha)
    {
        _currentAlpha = Mathf.Clamp01(alpha);
        if (_fadeImage != null)
        {
            _fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, _currentAlpha);
        }

        if (_fadeCanvasObj != null)
        {
            _fadeCanvasObj.SetActive(_currentAlpha > 0.001f);
        }
    }

    /// <summary>
    /// Starts an animated alpha transition to the specified target opacity.
    /// </summary>
    /// <param name="targetAlpha">Target alpha value (0.0 to 1.0).</param>
    /// <param name="duration">Duration of transition in seconds.</param>
    /// <param name="delay">Optional delay before the transition begins, in unscaled seconds.</param>
    /// <param name="onComplete">Optional callback invoked upon completion of the fade.</param>
    public void StartFade(float targetAlpha, float duration, float delay = 0f, Action onComplete = null)
    {
        EnsureCanvasAndCamera();
        if (_activeFadeRoutine != null)
        {
            StopCoroutine(_activeFadeRoutine);
        }
        _activeFadeRoutine = StartCoroutine(FadeRoutine(targetAlpha, duration, delay, onComplete));
    }

    /// <summary>
    /// Coroutine performing smooth step interpolation of the canvas overlay alpha.
    /// </summary>
    /// <param name="targetAlpha">Target opacity.</param>
    /// <param name="duration">Duration in seconds.</param>
    /// <param name="delay">Pre-fade delay in seconds.</param>
    /// <param name="onComplete">Callback invoked when fade reaches target alpha.</param>
    /// <returns>IEnumerator for coroutine sequencing.</returns>
    private IEnumerator FadeRoutine(float targetAlpha, float duration, float delay, Action onComplete)
    {
        if (delay > 0f)
        {
            yield return new WaitForSecondsRealtime(delay);
        }

        if (_fadeCanvasObj != null && !_fadeCanvasObj.activeSelf)
        {
            _fadeCanvasObj.SetActive(true);
        }

        float startAlpha = _currentAlpha;
        float elapsed = 0f;

        if (duration <= 0f)
        {
            SetAlpha(targetAlpha);
        }
        else
        {
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);
                SetAlpha(Mathf.Lerp(startAlpha, targetAlpha, smoothT));
                yield return null;
            }
            SetAlpha(targetAlpha);
        }

        _activeFadeRoutine = null;
        onComplete?.Invoke();
    }

    // ─────────────────────────────────────────────
    //  Public Static Helper API
    // ─────────────────────────────────────────────

    /// <summary>
    /// Static helper to trigger a screen fade-in from black to clear.
    /// </summary>
    /// <param name="duration">Fade duration in seconds.</param>
    /// <param name="delay">Initial delay in seconds.</param>
    public static void FadeIn(float duration = 0.8f, float delay = 0.3f)
    {
        if (Instance != null)
        {
            Instance.StartFade(0f, duration, delay);
        }
    }

    /// <summary>
    /// Static helper to trigger a screen fade-out to opaque black.
    /// </summary>
    /// <param name="duration">Fade duration in seconds.</param>
    /// <param name="onComplete">Optional action invoked when fade-out finishes.</param>
    public static void FadeOut(float duration = 0.4f, Action onComplete = null)
    {
        if (Instance != null)
        {
            Instance.StartFade(1f, duration, 0f, onComplete);
        }
        else
        {
            onComplete?.Invoke();
        }
    }

    /// <summary>
    /// Fades out the screen to black and loads the target scene by name upon completion.
    /// </summary>
    /// <param name="sceneName">Name of the Unity scene to load.</param>
    /// <param name="duration">Fade-out duration in seconds.</param>
    public static void FadeOutAndLoadScene(string sceneName, float duration = 0.4f)
    {
        if (Instance != null)
        {
            Instance.StartFade(1f, duration, 0f, () =>
            {
                SceneManager.LoadScene(sceneName);
            });
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    /// <summary>
    /// Fades out the screen to black and loads the target scene by build index upon completion.
    /// </summary>
    /// <param name="sceneBuildIndex">Build index of the Unity scene to load.</param>
    /// <param name="duration">Fade-out duration in seconds.</param>
    public static void FadeOutAndLoadScene(int sceneBuildIndex, float duration = 0.4f)
    {
        if (Instance != null)
        {
            Instance.StartFade(1f, duration, 0f, () =>
            {
                SceneManager.LoadScene(sceneBuildIndex);
            });
        }
        else
        {
            SceneManager.LoadScene(sceneBuildIndex);
        }
    }

    /// <summary>
    /// Fades out the screen to black and cleanly quits the application or exits Play Mode.
    /// </summary>
    /// <param name="duration">Fade-out duration in seconds.</param>
    public static void FadeOutAndQuit(float duration = 0.4f)
    {
        if (Instance != null)
        {
            Instance.StartFade(1f, duration, 0f, () =>
            {
                #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
                #else
                Application.Quit();
                #endif
            });
        }
        else
        {
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #else
            Application.Quit();
            #endif
        }
    }
}

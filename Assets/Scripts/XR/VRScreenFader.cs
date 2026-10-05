using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Universal Persistent VR Screen Fader for Meta Quest 3S.
/// 
/// Persists across all scene transitions (DontDestroyOnLoad).
/// Provides cinematic black fade-ins and fade-outs across all missions.
/// Hides initial scene loading hitches, shader warming, and asset decompression
/// behind a clean black veil, eliminating simulator sickness.
/// </summary>
public class VRScreenFader : MonoBehaviour
{
    private static VRScreenFader _instance;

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
    [Tooltip("Delay before fading in (in seconds). Hides initial level-load hitching.")]
    public float stabilizeDelay = 0.4f;

    [Tooltip("Duration of the fade-in transition (in seconds).")]
    public float defaultFadeInDuration = 0.8f;

    [Tooltip("Duration of the fade-out transition (in seconds).")]
    public float defaultFadeOutDuration = 0.4f;

    [Header("Appearance")]
    public Color fadeColor = Color.black;

    private GameObject _fadeCanvasObj;
    private Canvas _fadeCanvas;
    private RawImage _fadeImage;
    private Camera _targetCamera;
    private Coroutine _activeFadeRoutine;
    private float _currentAlpha = 1.0f;

    public float CurrentAlpha => _currentAlpha;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        CreatePersistentInstance();
    }

    private static void CreatePersistentInstance()
    {
        if (_instance != null) return;

        GameObject root = new GameObject("[VRScreenFader]");
        DontDestroyOnLoad(root);
        _instance = root.AddComponent<VRScreenFader>();
    }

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

    private void Start()
    {
        StartFade(0.0f, defaultFadeInDuration, stabilizeDelay);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        _targetCamera = null;
        EnsureCanvasAndCamera();
        SetAlpha(1.0f);
        StartFade(0.0f, defaultFadeInDuration, stabilizeDelay);
    }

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

    public void StartFade(float targetAlpha, float duration, float delay = 0f, Action onComplete = null)
    {
        EnsureCanvasAndCamera();
        if (_activeFadeRoutine != null)
        {
            StopCoroutine(_activeFadeRoutine);
        }
        _activeFadeRoutine = StartCoroutine(FadeRoutine(targetAlpha, duration, delay, onComplete));
    }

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

    public static void FadeIn(float duration = 0.8f, float delay = 0.3f)
    {
        if (Instance != null)
        {
            Instance.StartFade(0f, duration, delay);
        }
    }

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

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class QuizManager : MonoBehaviour
{
    [Header("UI Elements")]
    public Image graphImage;
    public TextMeshProUGUI questionText;
    
    [Header("Answer Buttons")]
    public Button buttonA;
    public Button buttonB;
    public Button buttonC;
    public Button buttonD;

    private TextMeshProUGUI textA;
    private TextMeshProUGUI textB;
    private TextMeshProUGUI textC;
    private TextMeshProUGUI textD;
    
    [Header("Settings")]
    public int questionsPerSession = 5;
    
    [Header("Audio (Optional)")]
    public AudioClip correctSound;
    public AudioClip wrongSound;
    private AudioSource audioSource;

    private List<QuizItem> activeQuestions = new List<QuizItem>();
    private int currentQuestionIndex = 0;
    private int score = 0;
    private bool isTransitioning = false;

    private Color normalColor = Color.white;
    private Color correctColor = Color.green;
    private Color wrongColor = Color.red;

    // Exit Button Logic
    private List<UnityEngine.XR.InputDevice> cachedDevices = new List<UnityEngine.XR.InputDevice>();
    private bool _isBButtonPressed = false;

    void Start()
    {
        // Cache the text components from the buttons
        textA = buttonA.GetComponentInChildren<TextMeshProUGUI>();
        textB = buttonB.GetComponentInChildren<TextMeshProUGUI>();
        textC = buttonC.GetComponentInChildren<TextMeshProUGUI>();
        textD = buttonD.GetComponentInChildren<TextMeshProUGUI>();

        audioSource = gameObject.AddComponent<AudioSource>();

        // Wire up the button click events
        buttonA.onClick.AddListener(() => OnAnswerSelected("A", buttonA));
        buttonB.onClick.AddListener(() => OnAnswerSelected("B", buttonB));
        buttonC.onClick.AddListener(() => OnAnswerSelected("C", buttonC));
        buttonD.onClick.AddListener(() => OnAnswerSelected("D", buttonD));

        LoadQuizData();
    }

    private void LoadQuizData()
    {
        TextAsset jsonTextAsset = Resources.Load<TextAsset>("QuizPack/QuizBank");
        if (jsonTextAsset == null)
        {
            Debug.LogError("Failed to load QuizBank.json from Resources!");
            return;
        }

        QuizDataModel quizData = JsonUtility.FromJson<QuizDataModel>(jsonTextAsset.text);
        if (quizData != null && quizData.quizzes.Count > 0)
        {
            // Shuffle the entire list of questions
            List<QuizItem> allQuizzes = new List<QuizItem>(quizData.quizzes);
            ShuffleList(allQuizzes);

            // Take the first N questions
            int count = Mathf.Min(questionsPerSession, allQuizzes.Count);
            activeQuestions = allQuizzes.GetRange(0, count);

            currentQuestionIndex = 0;
            score = 0;
            DisplayCurrentQuestion();
        }
        else
        {
            Debug.LogError("Quiz data is empty or failed to parse!");
        }
    }

    private void DisplayCurrentQuestion()
    {
        if (currentQuestionIndex >= activeQuestions.Count)
        {
            EndQuiz();
            return;
        }

        isTransitioning = false;
        QuizItem currentQ = activeQuestions[currentQuestionIndex];

        // Reset button colors
        buttonA.GetComponent<Image>().color = normalColor;
        buttonB.GetComponent<Image>().color = normalColor;
        buttonC.GetComponent<Image>().color = normalColor;
        buttonD.GetComponent<Image>().color = normalColor;

        // Populate Text
        questionText.text = currentQ.question;
        textA.text = "A. " + currentQ.options.A;
        textB.text = "B. " + currentQ.options.B;
        textC.text = "C. " + currentQ.options.C;
        textD.text = "D. " + currentQ.options.D;

        // Load the image dynamically
        // The JSON path is "graphs/q01_battery_voltage_sag.png". 
        // We need to strip the extension for Resources.Load
        string resourcePath = "QuizPack/" + currentQ.image.Replace(".png", "").Replace(".jpg", "");
        Sprite graphSprite = Resources.Load<Sprite>(resourcePath);
        
        if (graphSprite != null)
        {
            graphImage.sprite = graphSprite;
        }
        else
        {
            Debug.LogWarning("Could not find sprite at path: " + resourcePath);
        }
    }

    private void OnAnswerSelected(string selectedLetter, Button clickedButton)
    {
        if (isTransitioning) return; // Prevent multiple clicks
        isTransitioning = true;

        QuizItem currentQ = activeQuestions[currentQuestionIndex];
        bool isCorrect = (selectedLetter == currentQ.correct_answer);

        if (isCorrect)
        {
            clickedButton.GetComponent<Image>().color = correctColor;
            if (correctSound != null) audioSource.PlayOneShot(correctSound);
            VRHapticFeedback.Success();
            score++;
        }
        else
        {
            clickedButton.GetComponent<Image>().color = wrongColor;
            if (wrongSound != null) audioSource.PlayOneShot(wrongSound);
            VRHapticFeedback.Warning();

            // Highlight the correct answer as well
            if (currentQ.correct_answer == "A") buttonA.GetComponent<Image>().color = correctColor;
            if (currentQ.correct_answer == "B") buttonB.GetComponent<Image>().color = correctColor;
            if (currentQ.correct_answer == "C") buttonC.GetComponent<Image>().color = correctColor;
            if (currentQ.correct_answer == "D") buttonD.GetComponent<Image>().color = correctColor;
        }

        // Wait 3 seconds so the player can read the answer/explanation, then move on
        StartCoroutine(NextQuestionRoutine());
    }

    private IEnumerator NextQuestionRoutine()
    {
        yield return new WaitForSeconds(3f);
        currentQuestionIndex++;
        DisplayCurrentQuestion();
    }

    private void EndQuiz()
    {
        questionText.text = "Quiz Complete!\nFinal Score: " + score + " / " + activeQuestions.Count;
        
        // Hide options
        buttonA.gameObject.SetActive(false);
        buttonB.gameObject.SetActive(false);
        buttonC.gameObject.SetActive(false);
        buttonD.gameObject.SetActive(false);

        // Calculate percentage (0 to 100)
        float finalGrade = ((float)score / activeQuestions.Count) * 100f;

        if (finalGrade >= 50f)
        {
            VRHapticFeedback.Success();
        }
        else
        {
            VRHapticFeedback.Warning();
        }

        SessionManager session = FindFirstObjectByType<SessionManager>();
        if (session != null)
        {
            session.EndSessionAndSubmitGrade(finalGrade, "completed");
        }
        else
        {
            Debug.LogWarning("No SessionManager found. Returning to Menu.");
            VRScreenFader.FadeOutAndLoadScene("Menu", 0.4f);
        }
    }

    // Standard Fisher-Yates shuffle
    private void ShuffleList<T>(List<T> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            T temp = list[i];
            int randomIndex = Random.Range(i, list.Count);
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }

    private void Update()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        var gp = UnityEngine.InputSystem.Gamepad.current;

        // 1. Exit Check on 'B' (Keyboard B / Escape, Gamepad B / buttonEast)
        bool exitRequested = false;
        if (kb != null && (kb.bKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
            exitRequested = true;

        if (gp != null && gp.buttonEast.wasPressedThisFrame)
            exitRequested = true;

        // True VR Controller Exit (Right Hand 'B' Button)
        cachedDevices.Clear();
        UnityEngine.XR.InputDevices.GetDevicesWithCharacteristics(UnityEngine.XR.InputDeviceCharacteristics.Right | UnityEngine.XR.InputDeviceCharacteristics.Controller, cachedDevices);
        
        if (cachedDevices.Count > 0)
        {
            if (cachedDevices[0].TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool isPressed) && isPressed)
            {
                if (!_isBButtonPressed)
                {
                    _isBButtonPressed = true;
                    exitRequested = true;
                }
            }
            else
            {
                _isBButtonPressed = false;
            }
        }

        if (exitRequested)
        {
            UI_ExitMission();
            return;
        }

        // 2. Keyboard / Gamepad Remote Quiz Answers
        if (kb != null)
        {
            if (kb.aKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) OnAnswerSelected("A", buttonA);
            if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) OnAnswerSelected("B", buttonB);
            if (kb.cKey.wasPressedThisFrame || kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) OnAnswerSelected("C", buttonC);
            if (kb.dKey.wasPressedThisFrame || kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) OnAnswerSelected("D", buttonD);
        }

        if (gp != null)
        {
            // D-Pad or Face buttons for answers (X = A, A = B, Y = C, R1 = D)
            if (gp.dpad.up.wasPressedThisFrame || gp.xButton.wasPressedThisFrame) OnAnswerSelected("A", buttonA);
            if (gp.dpad.left.wasPressedThisFrame || gp.aButton.wasPressedThisFrame) OnAnswerSelected("B", buttonB);
            if (gp.dpad.right.wasPressedThisFrame || gp.yButton.wasPressedThisFrame) OnAnswerSelected("C", buttonC);
            if (gp.dpad.down.wasPressedThisFrame || gp.rightShoulder.wasPressedThisFrame) OnAnswerSelected("D", buttonD);
        }
    }

    public void UI_ExitMission()
    {
        Debug.Log("Aborting Mission 4...");
        questionText.text = "Aborting Quiz...\nSaving Progress...";
        
        // Prevent further answering
        buttonA.gameObject.SetActive(false);
        buttonB.gameObject.SetActive(false);
        buttonC.gameObject.SetActive(false);
        buttonD.gameObject.SetActive(false);
        isTransitioning = true;

        float partialGrade = 0f;
        if (activeQuestions.Count > 0)
        {
            partialGrade = ((float)score / activeQuestions.Count) * 100f;
        }

        SessionManager session = FindFirstObjectByType<SessionManager>();
        if (session != null) session.EndSessionAndSubmitGrade(partialGrade, "aborted");
        else VRScreenFader.FadeOutAndLoadScene("Menu", 0.4f);
    }
}

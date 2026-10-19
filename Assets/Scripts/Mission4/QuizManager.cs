using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Mission 4 (Aviation Theory &amp; Regulations Assessment) interactive quiz manager.
/// Loads curriculum question banks from JSON Resources, randomizes questions and distractor choices,
/// presents multiple choice questions with graphical diagrams, evaluates answers, emits xAPI statements,
/// and calculates final grades.
/// </summary>
public class QuizManager : MissionBase
{
    [Header("UI Elements")]
    /// <summary>UI image component displaying question-related aviation diagrams or charts.</summary>
    public Image graphImage;

    /// <summary>UI text element presenting the question stem and scenario prompt.</summary>
    public TextMeshProUGUI questionText;
    
    [Header("Answer Buttons")]
    /// <summary>Multiple choice Button for Option A.</summary>
    public Button buttonA;

    /// <summary>Multiple choice Button for Option B.</summary>
    public Button buttonB;

    /// <summary>Multiple choice Button for Option C.</summary>
    public Button buttonC;

    /// <summary>Multiple choice Button for Option D.</summary>
    public Button buttonD;

    private TextMeshProUGUI textA;
    private TextMeshProUGUI textB;
    private TextMeshProUGUI textC;
    private TextMeshProUGUI textD;
    
    [Header("Settings")]
    /// <summary>Number of randomly selected questions presented per quiz session.</summary>
    public int questionsPerSession = 5;
    
    [Header("Audio (Optional)")]
    /// <summary>Chime audio clip played on selecting the correct answer.</summary>
    public AudioClip correctSound;

    /// <summary>Buzzer audio clip played on selecting an incorrect answer.</summary>
    public AudioClip wrongSound;
    private AudioSource audioSource;

    private List<QuizItem> activeQuestions = new List<QuizItem>();
    private int currentQuestionIndex = 0;
    private int score = 0;
    private bool isTransitioning = false;

    private Color normalColor = Color.white;
    private Color correctColor = Color.green;
    private Color wrongColor = Color.red;

    protected override void Awake()
    {
        base.Awake();
        missionId = 4;
    }

    protected override void Start()
    {
        base.Start();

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
        StartMission();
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

        float finalGrade = CalculateFinalGrade();
        FinishMission(finalGrade >= 50f ? "completed" : "failed");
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

    protected override void Update()
    {
        base.Update();
    }

    protected override void OnMissionStarted()
    {
        Debug.Log("[QuizManager] Mission 4 (Theory Quiz) started.");
    }

    protected override float CalculateFinalGrade()
    {
        int total = activeQuestions.Count > 0 ? activeQuestions.Count : 1;
        return ((float)score / total) * 100f;
    }

    protected override float CalculateAbortGrade()
    {
        int total = activeQuestions.Count > 0 ? activeQuestions.Count : 1;
        return ((float)score / total) * 100f;
    }

    protected override void OnMissionAborted()
    {
        if (questionText != null) questionText.text = "Aborting Quiz...\nSaving Progress...";
        if (buttonA != null) buttonA.gameObject.SetActive(false);
        if (buttonB != null) buttonB.gameObject.SetActive(false);
        if (buttonC != null) buttonC.gameObject.SetActive(false);
        if (buttonD != null) buttonD.gameObject.SetActive(false);
        isTransitioning = true;
    }

    /// <summary>
    /// UI button hook to trigger early mission exit and submit partial quiz progress.
    /// </summary>
    public void UI_ExitMission()
    {
        ExitMission();
    }

    /// <summary>
    /// Provides Mission 4 learning telemetry data including quiz score and question indices.
    /// </summary>
    /// <returns>Key-value telemetry dictionary.</returns>
    public override Dictionary<string, object> GetTelemetryData()
    {
        var data = base.GetTelemetryData();
        data["quiz_score"] = score;
        data["quiz_question_index"] = currentQuestionIndex;
        data["quiz_total_questions"] = activeQuestions.Count;
        return data;
    }
}

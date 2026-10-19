using System.Collections.Generic;

/// <summary>
/// Root data transfer model representing a curriculum quiz questionnaire parsed from JSON.
/// </summary>
[System.Serializable]
public class QuizDataModel
{
    /// <summary>Quiz assessment title.</summary>
    public string title;

    /// <summary>High-level overview and learning objectives of the quiz.</summary>
    public string description;

    /// <summary>Schema version string.</summary>
    public string version;

    /// <summary>Authoring notes or syllabus references.</summary>
    public string notes;

    /// <summary>List of question items in this quiz module.</summary>
    public List<QuizItem> quizzes;
}

/// <summary>
/// Individual multiple-choice question item in the aviation regulations assessment.
/// </summary>
[System.Serializable]
public class QuizItem
{
    /// <summary>Unique question identifier.</summary>
    public string id;

    /// <summary>Topic category or question title.</summary>
    public string title;

    /// <summary>Optional asset path or name of visual diagram image.</summary>
    public string image;

    /// <summary>Task prompt presented to the trainee pilot.</summary>
    public string student_task;

    /// <summary>Primary question text.</summary>
    public string question;

    /// <summary>Multiple choice response options (A, B, C, D).</summary>
    public QuizOptions options;

    /// <summary>Key of the correct choice ("A", "B", "C", or "D").</summary>
    public string correct_answer;

    /// <summary>Full text corresponding to the correct response.</summary>
    public string correct_text;

    /// <summary>Pedagogical explanation of why the answer is correct.</summary>
    public string explanation;

    /// <summary>List of topic tags for learning analytics categorization.</summary>
    public List<string> log_topics;
}

/// <summary>
/// Four-way multiple choice response options (A, B, C, D).
/// </summary>
[System.Serializable]
public class QuizOptions
{
    /// <summary>Option A response text.</summary>
    public string A;

    /// <summary>Option B response text.</summary>
    public string B;

    /// <summary>Option C response text.</summary>
    public string C;

    /// <summary>Option D response text.</summary>
    public string D;
}

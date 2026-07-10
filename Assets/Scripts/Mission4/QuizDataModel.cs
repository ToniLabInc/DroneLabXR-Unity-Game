using System.Collections.Generic;

[System.Serializable]
public class QuizDataModel
{
    public string title;
    public string description;
    public string version;
    public string notes;
    public List<QuizItem> quizzes;
}

[System.Serializable]
public class QuizItem
{
    public string id;
    public string title;
    public string image;
    public string student_task;
    public string question;
    public QuizOptions options;
    public string correct_answer;
    public string correct_text;
    public string explanation;
    public List<string> log_topics;
    // We can ignore distractor_notes for the basic quiz if we want, or add them.
}

[System.Serializable]
public class QuizOptions
{
    public string A;
    public string B;
    public string C;
    public string D;
}

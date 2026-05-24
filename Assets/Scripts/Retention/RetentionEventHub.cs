using System;

public static class RetentionEventHub
{
    public static event Action<int, int> AnswerObserved;
    public static event Action QuizCompleted;
    public static event Action<string, RetentionAlertType> AlertRaised;
    public static event Action<HiddenPersonalityResult> HiddenProfileUnlocked;

    public static void RaiseAnswerObserved(int questionIndex, int answerIndex)
    {
        if (AnswerObserved != null)
            AnswerObserved(questionIndex, answerIndex);
    }

    public static void RaiseQuizCompleted()
    {
        if (QuizCompleted != null)
            QuizCompleted();
    }

    public static void RaiseAlert(string message, RetentionAlertType type)
    {
        if (AlertRaised != null)
            AlertRaised(message, type);
    }

    public static void RaiseHiddenProfileUnlocked(HiddenPersonalityResult result)
    {
        if (HiddenProfileUnlocked != null)
            HiddenProfileUnlocked(result);
    }
}

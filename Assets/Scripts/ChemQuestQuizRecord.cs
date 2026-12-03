using System;
using System.Collections.Generic;
using UnityEngine;

internal static class ChemQuestQuizRecord
{
    internal const int QuestionsPerLevel = 2;
    private static string activeQuestion;

    private static string Prefix(int stage, int level, int question) =>
        $"Stage{stage}Level{level}QuizQuestion{question + 1}";

    internal static IEnumerable<string> Keys(int stage, int level)
    {
        for (int question = 0; question < QuestionsPerLevel; question++)
        {
            var prefix = Prefix(stage, level, question);
            yield return prefix + "Attempts";
            yield return prefix + "Score";
            yield return prefix + "Hint";
            yield return prefix + "Energy";
        }
    }

    internal static IDisposable RecordAnswer(int stage, int level, int question, bool correct)
    {
        var prefix = Prefix(stage, level, question);
        if (PlayerPrefs.HasKey(prefix + "Score")) return null;

        int attempts = PlayerPrefs.GetInt(prefix + "Attempts") + 1;
        PlayerPrefs.SetInt(prefix + "Attempts", attempts);
        if (correct)
            PlayerPrefs.SetInt(prefix + "Score", attempts == 1 ? 100 : 75);
        return new AnswerScope(prefix);
    }

    internal static void RecordHint()
    {
        if (activeQuestion != null) PlayerPrefs.SetInt(activeQuestion + "Hint", 1);
    }

    internal static void RecordEnergyDeduction()
    {
        if (activeQuestion == null) return;
        string key = activeQuestion + "Energy";
        PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key) + 1);
    }

    internal static bool Read(int stage, int level, int question, out int score,
        out int attempts, out bool hint, out int energy)
    {
        var prefix = Prefix(stage, level, question);
        score = PlayerPrefs.GetInt(prefix + "Score");
        attempts = PlayerPrefs.GetInt(prefix + "Attempts");
        hint = PlayerPrefs.GetInt(prefix + "Hint") == 1;
        energy = PlayerPrefs.GetInt(prefix + "Energy");
        return PlayerPrefs.HasKey(prefix + "Score");
    }

    private sealed class AnswerScope : IDisposable
    {
        private readonly string previousQuestion;

        internal AnswerScope(string question)
        {
            previousQuestion = activeQuestion;
            activeQuestion = question;
        }

        public void Dispose()
        {
            activeQuestion = previousQuestion;
            PlayerPrefs.Save();
        }
    }
}

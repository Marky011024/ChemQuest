using System;
using System.Collections.Generic;
using UnityEngine;

internal static class ChemQuestQuizRecord
{
    internal const int QuestionsPerLevel = 2;
    private static string activeQuestion;
    private static bool trackActiveHint;

    private static string Prefix(int stage, int level, int question) =>
        $"Stage{stage}Level{level}QuizQuestion{question + 1}";

    private static string PuzzleEnergyKey(string levelScene) => levelScene + "PuzzleEnergyLost";

    internal static int ReadPuzzleEnergy(int stage, int level) =>
        PlayerPrefs.GetInt(PuzzleEnergyKey($"Stage{stage}Level{level}"));

    internal static IEnumerable<string> Keys(int stage, int level)
    {
        yield return PuzzleEnergyKey($"Stage{stage}Level{level}");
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
        if (PlayerPrefs.HasKey(prefix + "Score")) return new AnswerScope(prefix, trackHint: false);

        int attempts = PlayerPrefs.GetInt(prefix + "Attempts") + 1;
        PlayerPrefs.SetInt(prefix + "Attempts", attempts);
        if (correct)
            PlayerPrefs.SetInt(prefix + "Score", attempts == 1 ? 100 : 75);
        return new AnswerScope(prefix);
    }

    internal static void RecordHint()
    {
        if (trackActiveHint && activeQuestion != null) PlayerPrefs.SetInt(activeQuestion + "Hint", 1);
    }

    internal static void RecordEnergyDeduction(string levelScene)
    {
        if (activeQuestion != null)
        {
            string quizKey = activeQuestion + "Energy";
            PlayerPrefs.SetInt(quizKey, PlayerPrefs.GetInt(quizKey) + 1);
        }
        else if (System.Text.RegularExpressions.Regex.IsMatch(levelScene, @"^Stage[1-5]Level[1-3]$"))
        {
            string puzzleKey = PuzzleEnergyKey(levelScene);
            PlayerPrefs.SetInt(puzzleKey, PlayerPrefs.GetInt(puzzleKey) + 1);
        }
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

        private readonly bool previousTrackHint;

        internal AnswerScope(string question, bool trackHint = true)
        {
            previousQuestion = activeQuestion;
            previousTrackHint = trackActiveHint;
            activeQuestion = question;
            trackActiveHint = trackHint;
        }

        public void Dispose()
        {
            activeQuestion = previousQuestion;
            trackActiveHint = previousTrackHint;
            PlayerPrefs.Save();
        }
    }
}

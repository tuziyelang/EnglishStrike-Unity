using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using EnglishStrike;

// Lightweight probe: validates the Unity-independent listening combat model
// and English content without requiring the Unity Editor.
static class Probe
{
    static int failures = 0;

    static void Check(bool condition, string name)
    {
        Console.WriteLine((condition ? "PASS" : "FAIL") + ": " + name);
        if (!condition) failures++;
    }

    static Dictionary<string, string> LoadPhrases(string jsonPath)
    {
        // Minimal phrase table matching welcome-unit1.json ids used by listening-rounds.
        // The real game loads from Resources; here we validate structure, not audio.
        var phrases = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "morning", "Good morning!" },
            { "afternoon", "Good afternoon!" },
            { "goodbye", "Goodbye!" },
            { "hello", "Hello!" },
            { "name_question", "What's your name?" },
            { "name_tutu", "My name is Tutu." },
            { "fine", "I'm fine, thank you." },
        };
        return phrases;
    }

    static ListeningDeck LoadDeck(string jsonPath)
    {
        var text = File.ReadAllText(jsonPath);
        using var doc = JsonDocument.Parse(text);
        var root = doc.RootElement;
        var deck = new ListeningDeck
        {
            schemaVersion = root.GetProperty("schemaVersion").GetInt32(),
            deckId = root.GetProperty("deckId").GetString(),
        };
        var rounds = new List<ListeningRound>();
        foreach (var r in root.GetProperty("rounds").EnumerateArray())
        {
            var ids = new List<string>();
            foreach (var id in r.GetProperty("answerIds").EnumerateArray())
                ids.Add(id.GetString());
            rounds.Add(new ListeningRound
            {
                questionId = r.GetProperty("questionId").GetString(),
                voicePhraseId = r.GetProperty("voicePhraseId").GetString(),
                correctAnswerId = r.GetProperty("correctAnswerId").GetString(),
                answerIds = ids.ToArray(),
            });
        }
        deck.rounds = rounds.ToArray();
        return deck;
    }

    static int Main(string[] args)
    {
        string repoRoot = args.Length > 0 ? args[0] : ".";
        string roundsPath = Path.Combine(repoRoot, "Assets/EnglishStrike/Resources/listening-rounds.json");

        Console.WriteLine("== Listening Model Probe ==");
        Console.WriteLine("rounds: " + roundsPath);

        // 1. JSON exists and parses
        Check(File.Exists(roundsPath), "listening-rounds.json exists");
        if (!File.Exists(roundsPath)) return 1;
        ListeningDeck deck = null;
        try { deck = LoadDeck(roundsPath); Check(true, "listening-rounds.json parses"); }
        catch (Exception e) { Check(false, "listening-rounds.json parses (" + e.Message + ")"); return 1; }

        var phrases = LoadPhrases(roundsPath);

        // 2. Deck validation passes
        try { deck.Validate(phrases); Check(true, "deck validates against phrase table"); }
        catch (Exception e) { Check(false, "deck validates (" + e.Message + ")"); }

        // 3. Five rounds expected
        Check(deck.rounds.Length == 5, "deck has 5 rounds (found " + deck.rounds.Length + ")");

        // 4. chineseHelp defaults to false (no answer leak)
        var freshSettings = new GameSettings();
        Check(freshSettings.chineseHelp == false, "chineseHelp defaults to false (hides English question text)");

        // 5. Full 5-question flow: answer everything correctly
        var save = new SaveData();
        save.Validate();
        var model = new ListeningCombatModel(deck, save, phrases);
        Check(model.RoundCount == 5, "model has 5 rounds");
        int xpBefore = save.experience;
        int answered = 0;
        while (model.State != ListeningCombatModel.Phase.Complete && answered < 10)
        {
            Check(model.BeginPrompt(), "round " + answered + " BeginPrompt");
            model.FinishPrompt(true);
            Check(model.State == ListeningCombatModel.Phase.AwaitShot, "round " + answered + " awaiting shot after prompt");
            var round = model.CurrentRound;
            var result = model.SubmitShot(model.RoundToken, round.correctAnswerId, 1000 + answered, false);
            Check(result == ListeningCombatModel.HitResult.Correct, "round " + answered + " correct shot accepted");
            Check(model.Advance(), "round " + answered + " advance");
            answered++;
        }
        Check(model.State == ListeningCombatModel.Phase.Complete, "all 5 rounds complete");
        Check(answered == 5, "exactly 5 rounds played (got " + answered + ")");
        Check(save.experience == xpBefore + 5 * ListeningCombatModel.CorrectXp,
            "XP awarded 25 x 5 (got " + (save.experience - xpBefore) + ")");
        Check(save.listening.completedQuestions.Count == 5, "5 questions recorded complete");

        // 6. Wrong answer: no XP, streak reset, stays on same question
        var save2 = new SaveData(); save2.Validate();
        var model2 = new ListeningCombatModel(deck, save2, phrases);
        model2.BeginPrompt(); model2.FinishPrompt(true);
        var r2 = model2.CurrentRound;
        string wrongId = r2.answerIds[0] == r2.correctAnswerId ? r2.answerIds[1] : r2.answerIds[0];
        int xp2 = save2.experience;
        var res2 = model2.SubmitShot(model2.RoundToken, wrongId, 2001, false);
        Check(res2 == ListeningCombatModel.HitResult.Wrong, "wrong shot returns Wrong");
        Check(save2.experience == xp2, "wrong shot awards no XP");
        Check(model2.State == ListeningCombatModel.Phase.WrongFeedback, "wrong shot -> WrongFeedback");
        Check(save2.listening.streak == 0, "streak reset on wrong");

        // 7. Stale token / duplicate shot ignored
        var save3 = new SaveData(); save3.Validate();
        var model3 = new ListeningCombatModel(deck, save3, phrases);
        model3.BeginPrompt(); model3.FinishPrompt(true);
        var r3 = model3.CurrentRound;
        var ok = model3.SubmitShot(model3.RoundToken, r3.correctAnswerId, 3001, false);
        Check(ok == ListeningCombatModel.HitResult.Correct, "valid shot accepted");
        var dup = model3.SubmitShot("stale-token", r3.correctAnswerId, 3002, false);
        Check(dup == ListeningCombatModel.HitResult.Ignored, "stale token ignored");

        // 8. Paused shot ignored
        var save4 = new SaveData(); save4.Validate();
        var model4 = new ListeningCombatModel(deck, save4, phrases);
        model4.BeginPrompt(); model4.FinishPrompt(true);
        var r4 = model4.CurrentRound;
        var paused = model4.SubmitShot(model4.RoundToken, r4.correctAnswerId, 4001, true);
        Check(paused == ListeningCombatModel.HitResult.Ignored, "shot while paused ignored");

        Console.WriteLine(failures == 0 ? "ALL PROBE CHECKS PASSED" : failures + " CHECKS FAILED");
        return failures == 0 ? 0 : 1;
    }
}

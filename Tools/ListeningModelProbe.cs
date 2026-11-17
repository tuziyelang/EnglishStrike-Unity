using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using EnglishStrike;

public static class ListeningModelProbe
{
    static int checks;
    static void Check(bool condition, string name)
    { if (!condition) throw new Exception("FAIL: " + name); checks++; Console.WriteLine("PASS: " + name); }
    public static int Main(string[] args)
    {
        var root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
        var options = new JsonSerializerOptions { IncludeFields = true };
        var deck = JsonSerializer.Deserialize<ListeningDeck>(File.ReadAllText(Path.Combine(root, "Assets/EnglishStrike/Resources/listening-rounds.json")), options);
        using var content = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "Assets/EnglishStrike/Resources/welcome-unit1.json")));
        var phrases = new Dictionary<string, string>();
        foreach (var phrase in content.RootElement.GetProperty("phrases").EnumerateArray())
            phrases.Add(phrase.GetProperty("id").GetString(), phrase.GetProperty("english").GetString());
        var save = new SaveData(); var model = new ListeningCombatModel(deck, save, phrases);
        Check(model.SubmitShot(model.RoundToken, "morning", 1, false) == ListeningCombatModel.HitResult.Ignored, "no shot before audio");
        model.FinishPrompt(false);
        Check(model.State == ListeningCombatModel.Phase.AudioUnavailable && save.experience == 0, "missing audio blocks completion");
        model.BeginPrompt(); model.FinishPrompt(true);
        Check(model.SubmitShot(model.RoundToken, "wall", 2, false) == ListeningCombatModel.HitResult.Ignored, "non-option is not an answer");
        Check(model.SubmitShot(model.RoundToken, "morning", 3, true) == ListeningCombatModel.HitResult.Ignored, "pause blocks answer");
        Check(model.SubmitShot(model.RoundToken, "hello", 4, false) == ListeningCombatModel.HitResult.Wrong, "wrong answer rejected");
        Check(save.experience == 0 && save.english[0].incorrect == 1 && save.english[0].lastWrongAnswer == "Hello!", "wrong answer stored without XP");
        model.BeginPrompt(); model.FinishPrompt(true);
        Check(model.SubmitShot(model.RoundToken, "hello", 4, false) == ListeningCombatModel.HitResult.Ignored, "duplicate wrong shot rejected after replay");
        long shot = 5;
        for (int i = 0; i < deck.rounds.Length; i++)
        {
            model.BeginPrompt(); model.FinishPrompt(true);
            string token = model.RoundToken;
            Check(model.SubmitShot(token, model.CurrentRound.correctAnswerId, shot++, false) == ListeningCombatModel.HitResult.Correct, "correct model hit rule round " + i);
            Check(model.SubmitShot(token, model.CurrentRound.correctAnswerId, shot++, false) == ListeningCombatModel.HitResult.Ignored, "duplicate reward blocked round " + i);
            // Restore while correct feedback is unfinished: exactly the next round remains.
            save = JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(save, options), options);
            model = new ListeningCombatModel(deck, save, phrases);
            Check(model.RoundIndex == i + 1 && save.experience == (i + 1) * 25, "restore without duplicate XP round " + i);
        }
        Check(model.State == ListeningCombatModel.Phase.Complete && save.listening.completedQuestions.Count == 5, "five rounds complete");
        Check(save.english[0].incorrect == 1 && save.english[0].correct == 1, "retry preserves wrong and correct history");
        Console.WriteLine("TOTAL: " + checks + " real C# model assertions passed. No Unity, audio device, physics or APK was tested.");
        return 0;
    }
}

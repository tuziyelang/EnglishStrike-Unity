using System;
using EnglishStrike;
public static class CoreModelProbe
{
    static int passed;
    static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAIL: " + name);
        passed++; Console.WriteLine("PASS: " + name);
    }
    public static int Main()
    {
        var ammo = new AmmoState(24, 7, 5);
        Check(ammo.Fire() && ammo.Magazine == 6 && ammo.Reserve == 5, "one round per shot");
        Check(ammo.BeginReload() && !ammo.Fire(), "reload blocks shooting");
        Check(!ammo.BeginReload(), "reload cannot start twice");
        Check(ammo.CompleteReload() == 5 && ammo.Magazine == 11 && ammo.Reserve == 0, "partial reload conserves ammo");
        Check(ammo.CompleteReload() == 0 && ammo.Magazine == 11, "repeat completion cannot duplicate ammo");
        var cancel = new AmmoState(24, 4, 40); cancel.BeginReload(); cancel.CancelReload();
        Check(cancel.CompleteReload() == 0 && cancel.Magazine == 4 && cancel.Reserve == 40, "cancel does not transfer ammo");
        var empty = new AmmoState(24, 0, 0);
        Check(!empty.Fire() && !empty.BeginReload() && empty.Magazine == 0, "empty gun cannot fire or reload");
        var data = new SaveData { magazine = -4, reserve = -9, x = float.NaN };
        data.settings.sensitivity = float.NaN; data.settings.targetFps = 144; data.settings.quality = 8;
        data.Validate();
        Check(data.magazine == 0 && data.reserve == 0 && data.x == 0 && data.settings.sensitivity == .13f && data.settings.targetFps == 30 && data.settings.quality == 2, "invalid saved settings are repaired");
        Console.WriteLine("TOTAL: " + passed + " real C# core model checks passed. No Unity runtime or APK tested.");
        return 0;
    }
}

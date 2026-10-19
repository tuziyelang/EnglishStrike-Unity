using System;
using NUnit.Framework;
using EnglishStrike.WuhanMap.Editor;

namespace EnglishStrike.WuhanMap.Tests
{
    // No extra test cases. Opt-in lifecycle runs only when the approved CI command
    // supplies this custom flag. Interactive Test Runner behavior stays unchanged.
    [SetUpFixture]
    public sealed class WuhanCiLifecycle
    {
        static bool Requested => Array.IndexOf(Environment.GetCommandLineArgs(), "-esWuhanSceneValidation") >= 0;

        [OneTimeSetUp]
        public void VerifyCompilationEntry()
        {
            if (Requested) WuhanValidation.CompileGate();
        }

        [OneTimeTearDown]
        public void GenerateAndReloadScene()
        {
            if (Requested) WuhanValidation.RunBatch();
        }
    }
}

#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NightHaul.Tests
{
    /// <summary>Runs from the command line would scream through the speakers of whoever sits at this computer.</summary>
    [SetUpFixture]
    public class SilentRuns
    {
        bool wasMuted;

        [OneTimeSetUp]
        public void Mute()
        {
            wasMuted = EditorUtility.audioMasterMute;
            EditorUtility.audioMasterMute |= Application.isBatchMode;
        }

        [OneTimeTearDown]
        public void Restore() => EditorUtility.audioMasterMute = wasMuted;
    }
}
#endif

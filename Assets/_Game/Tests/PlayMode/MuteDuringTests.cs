using NUnit.Framework;
using UnityEngine;

namespace DoggoToss.Tests.PlayMode
{
    /// <summary>
    /// Test runs (Editor PlayMode, bots, the player GC gate) stay silent: the listener is muted for the whole assembly.
    /// Voices still start and stop as usual, so audio tests (isPlaying, pitch, drum state) are unaffected.
    /// </summary>
    [SetUpFixture]
    public class MuteDuringTests
    {
        float _volume = 1f;

        [OneTimeSetUp]
        public void Mute()
        {
            _volume = AudioListener.volume;
            AudioListener.volume = 0f;
        }

        [OneTimeTearDown]
        public void Restore() => AudioListener.volume = _volume;
    }
}

using IronConquest.Core;
using NUnit.Framework;

namespace IronConquest.Tests
{
    public class AudioPreferenceRulesTests
    {
        [Test]
        public void VolumeZeroAndOutOfRangeValuesAreNormalized()
        {
            Assert.That(AudioPreferenceRules.NormalizeVolume(0f), Is.Zero);
            Assert.That(AudioPreferenceRules.NormalizeVolume(-0.2f), Is.Zero);
            Assert.That(AudioPreferenceRules.NormalizeVolume(1.2f), Is.EqualTo(1f));
            Assert.That(AudioPreferenceRules.NormalizeVolume(float.NaN), Is.EqualTo(1f));
            Assert.That(AudioPreferenceRules.NormalizeVolume(float.PositiveInfinity), Is.EqualTo(1f));
        }

        [Test]
        public void MuteAndVolumeAreIndependent()
        {
            Assert.That(AudioPreferenceRules.ShouldMute(0.7f, true, 0.4f, false), Is.True);
            Assert.That(AudioPreferenceRules.ShouldMute(0.7f, false, 0.4f, true), Is.True);
            Assert.That(AudioPreferenceRules.ShouldMute(0.7f, false, 0.4f, false), Is.False);
            Assert.That(AudioPreferenceRules.ShouldMute(0f, false, 0.4f, false), Is.True);
            Assert.That(AudioPreferenceRules.ShouldMute(0.7f, false, 0f, false), Is.True);
        }

        [Test]
        public void MixerGainMatchesAudioSlider()
        {
            Assert.That(AudioPreferenceRules.ToDecibels(0.5f, false), Is.EqualTo(-6.0206f).Within(0.001f));
            Assert.That(AudioPreferenceRules.ToDecibels(0f, false), Is.EqualTo(-80f).Within(0.001f));
            Assert.That(AudioPreferenceRules.ToDecibels(0.5f, true), Is.EqualTo(-80f));
        }

        [TestCase(true, true, 0.8f)]
        [TestCase(false, true, 0.4f)]
        [TestCase(true, false, 0.2f)]
        [TestCase(false, false, 0.1f)]
        public void SourceFallbackDoesNotDuplicateSuccessfulMixerGain(bool masterApplied, bool channelApplied, float expected)
        {
            Assert.That(AudioPreferenceRules.SourceGain(0.8f, 0.5f, masterApplied, 0.25f, channelApplied),
                Is.EqualTo(expected).Within(0.0001f));
        }
    }
}

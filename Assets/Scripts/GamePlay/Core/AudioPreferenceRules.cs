using System;

namespace IronConquest.Core
{
    public static class AudioPreferenceRules
    {
        public static float NormalizeVolume(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return 1f;
            return Math.Max(0f, Math.Min(1f, value));
        }

        public static float ToDecibels(float volume, bool muted)
            => muted ? -80f : 20f * (float)Math.Log10(Math.Max(0.0001f, NormalizeVolume(volume)));

        public static bool ShouldMute(float masterVolume, bool masterMuted, float channelVolume, bool channelMuted)
            => masterMuted || channelMuted || NormalizeVolume(masterVolume) == 0f || NormalizeVolume(channelVolume) == 0f;

        public static float SourceGain(float baseVolume, float masterVolume, bool masterApplied,
            float channelVolume, bool channelApplied)
            => NormalizeVolume(baseVolume) * (masterApplied ? 1f : NormalizeVolume(masterVolume))
                * (channelApplied ? 1f : NormalizeVolume(channelVolume));
    }
}

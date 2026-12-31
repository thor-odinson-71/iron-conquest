using System;
using System.Collections.Generic;
using System.Linq;

namespace IronConquest.Core.Strategy
{
    // Zero preserves pre-personality saves and the original generic AI.
    public enum OpponentMode { Classic = 0, Random = 1, Hidden = 2, Selected = 3 }

    public sealed class OpponentChoice
    {
        public OpponentMode Mode { get; }
        public string RequestedId { get; }
        public OpponentChoice(OpponentMode mode, string requestedId = null)
        { Mode = mode; RequestedId = requestedId; }
    }

    public static class OpponentSelection
    {
        public static PersonalityProfile Find(string id)
            => PersonalityCatalog.All.FirstOrDefault(p => string.Equals(p.Id,id,StringComparison.Ordinal));

        public static string PublicName(OpponentMode mode, string personalityId, string neutralName)
        {
            var profile=Find(personalityId);
            return mode==OpponentMode.Hidden || mode==OpponentMode.Classic || profile==null
                ? neutralName : profile.Name;
        }

        // One independent random stream for the roster; no gameplay random draws.
        // Reserve explicitly selected characters first, then draw distinct remaining opponents.
        public static string[] Resolve(IReadOnlyList<OpponentChoice> choices, int seed)
        {
            if (choices == null) throw new ArgumentNullException(nameof(choices));
            var result = new string[choices.Count];
            var remaining = PersonalityCatalog.All.Select(p=>p.Id).ToList();
            for (int i=0;i<choices.Count;i++)
            {
                var choice=choices[i];
                if (choice == null || !Enum.IsDefined(typeof(OpponentMode),choice.Mode))
                    throw new ArgumentException("Invalid opponent choice.");
                if (choice.Mode != OpponentMode.Selected) continue;
                if (!remaining.Remove(choice.RequestedId))
                    throw new ArgumentException("Unknown or duplicate selected personality.");
                result[i]=choice.RequestedId;
            }
            var random=new Random(seed);
            for (int i=0;i<choices.Count;i++)
            {
                if (choices[i].Mode != OpponentMode.Random && choices[i].Mode != OpponentMode.Hidden) continue;
                if (remaining.Count==0) throw new ArgumentException("Not enough distinct personalities.");
                int index=random.Next(remaining.Count);
                result[i]=remaining[index];
                remaining.RemoveAt(index);
            }
            return result;
        }

        public static StrategicDecisionEngine CreateEngine(string personalityId, int decisionSeed)
        {
            var profile=Find(personalityId);
            return profile==null ? new StrategicDecisionEngine() :
                new StrategicDecisionEngine(profile,PersonalityVariant.Adaptive,decisionSeed);
        }
    }
}

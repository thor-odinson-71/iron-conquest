using System;
using System.Collections.Generic;

namespace IronConquest.Core.Strategy
{
    // Fictional gameplay archetypes. Trait ratings (1–10) are design inputs, not measured skills.
    // Difficulty remains a property of the strategy view; no rules, dice or income are modified.
    public sealed class PersonalityProfile
    {
        public string Id { get; }
        public string Name { get; }
        public int Aggression { get; }
        public int Tactics { get; }
        public int Expansion { get; }
        public int Defense { get; }
        public int Risk { get; }

        public PersonalityProfile(string id, string name, int aggression, int tactics, int expansion, int defense, int risk)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Personality must have an ID and a name.");
            Id = id; Name = name;
            Aggression = Rating(aggression); Tactics = Rating(tactics); Expansion = Rating(expansion);
            Defense = Rating(defense); Risk = Rating(risk);
        }

        private static int Rating(int value)
            => value >= 1 && value <= 10 ? value : throw new ArgumentOutOfRangeException(nameof(value), "Trait must be 1–10.");
    }

    public static class PersonalityCatalog
    {
        public static PersonalityProfile Napoleon { get; } = new("napoleon", "Napoleon", 9, 7, 9, 5, 7);
        public static PersonalityProfile Genghis { get; } = new("genghis", "Dschingis Khan", 10, 5, 10, 3, 9);
        public static PersonalityProfile Hannibal { get; } = new("hannibal", "Hannibal", 7, 10, 8, 6, 6);
        public static PersonalityProfile Fabius { get; } = new("fabius", "Fabius Maximus", 4, 8, 5, 10, 3);

        // Expansion via a concentrated chosen objective versus balanced consolidation.
        public static PersonalityProfile Alexander { get; } = new("alexander", "Alexander der Große", 10, 10, 6, 4, 8);
        public static PersonalityProfile Caesar { get; } = new("caesar", "Julius Cäsar", 6, 8, 6, 8, 5);

        public static IReadOnlyList<PersonalityProfile> All { get; } =
            Array.AsReadOnly(new[] { Napoleon, Genghis, Hannibal, Fabius, Alexander, Caesar });
    }
}

using MusicTrainer.Core.Enums;
using System;

namespace MusicTrainer.Core.Models
{
    public record GenerationOptions
    {
        public MusicalKey Key { get; init; }
        public RhythmDifficulty Difficulty { get; init; }
        public TimeSignature TimeSignature { get; init; }
        public int MeasureCount { get; init; } // Min 4, Max 8

        // Costruttore per validazione base immediata
        public GenerationOptions(MusicalKey key, RhythmDifficulty difficulty, TimeSignature timeSignature, int measureCount)
        {
            if (measureCount < 4 || measureCount > 8)
                throw new ArgumentException("Le battute devono essere tra 4 e 8.");

            Key = key;
            Difficulty = difficulty;
            TimeSignature = timeSignature;
            MeasureCount = measureCount;
        }
    }

    // Oggetto che rappresenta lo spartito generato (formato ABC)
    public record GeneratedScore
    {
        public string AbcContent { get; init; }
        public string Title { get; init; }
        public MusicalKey Key { get; init; }

        public GeneratedScore(string abcContent, string title, MusicalKey key)
        {
            AbcContent = abcContent;
            Title = title;
            Key = key;
        }
    }
}
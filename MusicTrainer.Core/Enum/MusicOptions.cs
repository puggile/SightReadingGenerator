namespace MusicTrainer.Core.Enums
{
    public enum MusicalKey
    {
        CMajor, // Do Maggiore (Nessuna alterazione)
        GMajor, // Sol Maggiore (Fa#)
        FMajor, // Fa Maggiore (Si b)
        AMinor  // La Minore (Nessuna alterazione in chiave)
    }

    public enum RhythmDifficulty
    {
        // Solo Interi e Metà (Semibrevi, Minime)
        Beginner,

        // Aggiunge i Quarti (Semiminime)
        Intermediate,

        // Aggiunge Crome (Ottavi) e Pause
        Advanced
    }

    public enum TimeSignature
    {
        FourFour, // 4/4
        TwoFour   // 2/4
    }
}
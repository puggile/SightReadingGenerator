using System.Text;
using System.Text.RegularExpressions;

namespace MusicTrainer.Infrastructure.Utils
{
    public static class AbcTimeFixer
    {
        // Regex per identificare una nota o una pausa.
        // Gruppo 1: La nota completa (es. "^C", "z", "G,")
        // Gruppo 2: La durata numerica (es. "2", "", "4")
        private static readonly Regex NoteRegex = new Regex(@"([\^=_]*[A-Ga-gz][,']*)(\d*)", RegexOptions.Compiled);

        public static string FixTiming(string abcContent, string timeSignature)
        {
            if (string.IsNullOrWhiteSpace(abcContent)) return abcContent;

            // 1. Calcolo del target in unità (assumendo L:1/8 come base standard per questi tempi)
            int targetDuration = CalculateTargetDuration(timeSignature);

            var lines = abcContent.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            var sb = new StringBuilder();

            foreach (var line in lines)
            {
                // Processiamo solo le linee che contengono note (evitiamo header come V:1, clef=...)
                // Una linea di musica tipicamente non inizia con una lettera maiuscola seguita da due punti (K:, V:, M:)
                // NOTA: Questo è un check euristico semplificato per l'esempio.
                bool isMusicLine = !Regex.IsMatch(line, @"^[A-Z]:") && line.Contains("|");

                if (isMusicLine)
                {
                    sb.AppendLine(ProcessMusicLine(line, targetDuration));
                }
                else
                {
                    sb.AppendLine(line);
                }
            }

            // Rimuove l'ultimo newline extra
            return sb.ToString().TrimEnd();
        }

        private static int CalculateTargetDuration(string timeSignature)
        {
            var parts = timeSignature.Split('/');
            if (parts.Length != 2) throw new ArgumentException("Formato tempo non valido. Usa '4/4', '2/4' ecc.");

            int numerator = int.Parse(parts[0]);
            int denominator = int.Parse(parts[1]);

            // Logica standard semplificata:
            // In 4/4, una semiminima (1/4) vale 2 unità (perché L default è 1/8).
            // Quindi Target = (Numeratore * 8) / Denominatore
            // Es: 4/4 -> 4 * 8 / 4 = 8 unità.
            // Es: 2/4 -> 2 * 8 / 4 = 4 unità.
            return (numerator * 8) / denominator;
        }

        private static string ProcessMusicLine(string line, int targetDuration)
        {
            // Separiamo le battute mantenendo i delimitatori
            var measures = line.Split('|');
            var processedMeasures = new List<string>();

            foreach (var measure in measures)
            {
                // Se la battuta è vuota o è solo un terminatore di linea (es. "]" o spazio), la ignoriamo
                if (string.IsNullOrWhiteSpace(measure) || measure.Trim() == "]")
                {
                    processedMeasures.Add(measure);
                    continue;
                }

                processedMeasures.Add(FixMeasure(measure, targetDuration));
            }

            return string.Join("|", processedMeasures);
        }

        private static string FixMeasure(string measure, int targetDuration)
        {
            // Troviamo tutte le note/pause nella battuta
            var matches = NoteRegex.Matches(measure);
            if (matches.Count == 0) return measure;

            int currentDuration = 0;
            var tokens = new List<(string Note, int Duration, int Index, int Length)>();

            foreach (Match match in matches)
            {
                string notePart = match.Groups[1].Value;
                string durationPart = match.Groups[2].Value;

                // Se la durata non è specificata (es "C"), vale 1
                int duration = string.IsNullOrEmpty(durationPart) ? 1 : int.Parse(durationPart);

                currentDuration += duration;
                tokens.Add((notePart, duration, match.Index, match.Length));
            }

            int diff = targetDuration - currentDuration;

            if (diff == 0) return measure; // Nessuna correzione necessaria

            // Modifichiamo l'ultimo elemento
            var lastToken = tokens.Last();
            int newDuration = lastToken.Duration + diff;

            // Sicurezza: evitiamo durate negative o zero se non desiderate (qui forziamo min 1 per validità sintattica)
            // Se newDuration <= 0, ci sarebbe bisogno di logica più complessa (es. cancellare note), 
            // ma per ora manteniamo la logica "correggi l'ultimo".
            if (newDuration < 1) newDuration = 1;

            // Ricostruzione della stringa
            // Prendiamo tutto prima dell'ultimo match
            string prefix = measure.Substring(0, lastToken.Index);
            // Costruiamo la nuova nota
            string fixedNote = $"{lastToken.Note}{newDuration}";
            // Prendiamo tutto dopo l'ultimo match (spazi, etc)
            string suffix = measure.Substring(lastToken.Index + lastToken.Length);

            return prefix + fixedNote + suffix;
        }

        public static string CleanLlmOutput(string response)
        {
            string clean = response.Replace("```abc", "").Replace("```", "").Trim();
            // Rimuoviamo eventuali header generati per sbaglio
            if (clean.Contains("X:1"))
            {
                int v1Index = clean.IndexOf("V:1");
                if (v1Index > -1) return clean.Substring(v1Index);
            }
            return clean;
        }

        // Questo metodo è la "guardia" che ripara l'output rotto tipo "V:1]" o "[2]"
        public static string SanitizeAndFixStructure(string rawBody)
        {
            var sb = new StringBuilder();
            var lines = rawBody.Replace("\r\n", "\n").Split('\n');

            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (string.IsNullOrWhiteSpace(trimmed)) continue;

                // FIX INTELLIGENTE DELLE VOCI
                // Se la riga sembra un inizio di voce ma è scritta male (es. "V:1]", "[1]", "Voice 1")
                if (Regex.IsMatch(trimmed, @"^(V:?1|\[1\]|Voice ?1).*"))
                {
                    sb.AppendLine("V:1 clef=treble");
                    continue;
                }
                if (Regex.IsMatch(trimmed, @"^(V:?2|\[2\]|Voice ?2).*"))
                {
                    sb.AppendLine("V:2 clef=bass");
                    continue;
                }

                // Pulizia Note
                // Rimuove parentesi quadre residue tipo "[2]" se non sono state intercettate sopra
                string cleanLine = Regex.Replace(trimmed, @"\[\d+\]", "");

                // Whitelist caratteri validi
                cleanLine = Regex.Replace(cleanLine, @"[^a-gA-GzZ0-9\|,'\/\- ]", "");
                cleanLine = Regex.Replace(cleanLine, @"\s+", " ").Replace(" |", "|");

                if (!string.IsNullOrWhiteSpace(cleanLine)) sb.AppendLine(cleanLine);
            }

            // Fallback di sicurezza: se l'LLM ha dimenticato di dichiarare le voci, le aggiungiamo noi?
            // Per ora ci fidiamo del fatto che la Regex sopra le ha normalizzate.

            return sb.ToString();
        }

        public static string FullCleanUp(string rawContent, string timeSignature)
        {
            var cleanBody = CleanLlmOutput(rawContent);
            var sanitizedBody =SanitizeAndFixStructure(cleanBody); 
            return FixTiming(sanitizedBody, timeSignature);
        }
    }
}

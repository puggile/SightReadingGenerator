using MusicTrainer.Core.Enums;
using MusicTrainer.Core.Models;
using System.Text;

namespace MusicTrainer.Infrastructure.Utils
{
    internal static class PromptBuilder
    {
        internal static string BuildUserPrompt(GenerationOptions options)
        {
            var sb = new StringBuilder();
            var keyChar = GetAbcKey(options.Key);
            var timeSig = options.TimeSignature == TimeSignature.FourFour ? "4/4" : "2/4";

            sb.AppendLine("You are a strict music generation engine.");
            sb.AppendLine("Output ONLY valid ABC notation body. No Markdown. No Explanations.");

            sb.AppendLine("STRICT SYNTAX RULES:");
            sb.AppendLine("1. Voices must be labeled EXACTLY: 'V:1 clef=treble' and 'V:2 clef=bass'.");
            sb.AppendLine("2. Do not use [1], [2] or V:1].");
            sb.AppendLine("3. No Double Quotes (\"\") ");
            sb.AppendLine("4. Use the characters |] to indicate the end of the score.");

            sb.AppendLine("MATHEMATICAL RULES (L:1/8):");
            sb.AppendLine("- Eighth note (Length 1) -> Write as 'C1'");
            sb.AppendLine("- Quarter note (Length 2) -> Write as 'C2'");
            sb.AppendLine("- Dotted Quarter (Length 3) -> Write as 'C3'");
            sb.AppendLine("- Half note (Length 4) -> Write as 'C4'");
            sb.AppendLine("- Whole note (Length 8) -> Write as 'C8'");
            sb.AppendLine("If Time is 4/4 -> Every bar (|) sum MUST be 8.");
            sb.AppendLine("If Time is 2/4 -> Every bar (|) sum MUST be 4.");

            sb.AppendLine("RANGE CONSTRAINTS:");
            sb.AppendLine("- V:1 (Right Hand): Notes C (Upper case C) to c (Lower case c). Not use comma.");
            sb.AppendLine("- V:2 (Left Hand): Notes C, to C (Upper case C with comma or just Upper case).");
            sb.AppendLine("--------------------------------------------------------------");

            sb.AppendLine($"Task: Write {options.MeasureCount} bars for Piano in {keyChar}.");
            sb.AppendLine($"Time Signature: {timeSig}.");
            sb.AppendLine("Avoid repeating the same note more than twice.");
            sb.AppendLine("USE some rests.");
            sb.AppendLine("You can use:");
            sb.AppendLine("- Eighth note");
            sb.AppendLine("- Quarter note");
            sb.AppendLine("- Dotted quarter note");
            sb.AppendLine("- Half note");
            sb.AppendLine("- Whole note");
            sb.AppendLine("and the corresponding rests:");
            sb.AppendLine("- z2");
            sb.AppendLine("- z4");
            sb.AppendLine("- z8");
            
            sb.AppendLine("Example of BEGINNER Output. 4 Bars with Time Signature: 4/4 in C:");
            sb.AppendLine("V:1 clef=treble");
            sb.AppendLine("C2 E2 G2 E2 | D1 E1 F2 E4 | z8 | z8 |]");
            sb.AppendLine("V:2 clef=bass");
            sb.AppendLine("z8 | z8 | G,2 E,2 C,1 D,1 E,2 | D,4 C,4 |]");

            sb.AppendLine("Example of BEGINNER Output. 6 Bars with Time Signature: 2/4 in C:");
            sb.AppendLine("V:1 clef=treble");
            sb.AppendLine("z4 | z4 | z4 | G4 | F2 E1 D1 | C4 |]");
            sb.AppendLine("V:2 clef=bass");
            sb.AppendLine("C,2 D,1 E,1 | F,2 D,2 | G,4 | z4 | z4 | z4 |]");

            sb.AppendLine($"Generate V:1 and V:2 body for {options.Difficulty.ToString().ToUpper()} level now");
            return sb.ToString();
        }

        internal static string GetAbcKey(MusicalKey key) => key switch
        {
            MusicalKey.CMajor => "C",
            MusicalKey.GMajor => "G",
            MusicalKey.FMajor => "F",
            MusicalKey.AMinor => "Am",
            _ => "C"
        };

        internal static string BuildHeader(GenerationOptions options)
        {
            var sbHeader = new StringBuilder();
            sbHeader.AppendLine("X:1");
            sbHeader.AppendLine("T:Sight Reading Exercise");
            sbHeader.AppendLine(options.TimeSignature == TimeSignature.FourFour ? "M:4/4" : "M:2/4");
            sbHeader.AppendLine("L:1/8");
            sbHeader.AppendLine($"K:{GetAbcKey(options.Key)}");

            return sbHeader.ToString();
        }

        internal static string BuildEnrichPrompt(string validAbc, GenerationOptions options)
        {
            var sb = new StringBuilder();
            sb.AppendLine("You are a professional music editor.");
            sb.AppendLine("I will give you a valid ABC notation score.");
            sb.AppendLine("Your task is to ADD dynamics '!f!', '!p!', articulations '.' for staccato, and slurs '()' to make it expressive. RULES:");

            sb.AppendLine("- DO NOT change the notes or their duration.");
            sb.AppendLine("- DO NOT change the rhythm.");
            sb.AppendLine("- DO NOT overdo the dynamics. Make it simple.");
            sb.AppendLine("- Keep the exact same number of bars.");
            sb.AppendLine("- Return the full ABC code with decorations added.");
            sb.AppendLine("- Output ONLY valid ABC notation body. No Markdown. No Explanations.");

            sb.AppendLine("Example of Input (without dynamics):");
            sb.AppendLine("V:1 clef=treble");
            sb.AppendLine("C2 E2 G2 E2 | D1 E1 F2 E4 | z8 | z8 |]");
            sb.AppendLine("V:2 clef=bass");
            sb.AppendLine("z8 | z8 | G,2 E,2 C,1 D,1 E,2 | D,4 C,4 |]");

            sb.AppendLine("Example of output (with the addition of dynamics):");
            sb.AppendLine("V:1 clef=treble");
            sb.AppendLine("!f! .C2 .E2 .G2 .E2  | .D1 .E1 .F2 E4 | z8 | z8 |]");
            sb.AppendLine("V:2 clef=bass");
            sb.AppendLine("z8 | z8 | (G,2 E,2 C,1 D,1 E,2 | D,4 C,4) |]");

            sb.AppendLine("INPUT SCORE:");
            sb.AppendLine($"{validAbc}");
            return sb.ToString();
        }
    }
}

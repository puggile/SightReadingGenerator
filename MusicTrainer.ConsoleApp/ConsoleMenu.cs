using MusicTrainer.Core.Enums;
using MusicTrainer.Core.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace MusicTrainer.ConsoleApp
{
    public static class ConsoleMenu
    {
        public static GenerationOptions GetUserOptions(string providerName)
        {
            Console.Clear();
            Console.WriteLine("=== MUSIC TRAINER: GENERATORE SPARTITI ===");
            Console.WriteLine($"[Provider Attivo: {providerName}]");
            Console.WriteLine("==========================================");

            // 1. Scelta Tonalità
            var key = SelectEnum<MusicalKey>("Scegli la Tonalità:");

            // 2. Scelta Tempo
            var timeSig = SelectEnum<TimeSignature>("Scegli il Tempo:");

            // 3. Scelta Difficoltà
            var diff = SelectEnum<RhythmDifficulty>("Scegli la Difficoltà:");

            // 4. Numero Battute
            int bars = ReadInt("Numero di battute (4-8): ", 4, 8);

            Console.WriteLine("\nRiassunto Richiesta:");
            Console.WriteLine($"- Tonalità: {key}");
            Console.WriteLine($"- Tempo: {timeSig}");
            Console.WriteLine($"- Livello: {diff}");
            Console.WriteLine($"- Battute: {bars}");
            Console.WriteLine("------------------------------------------");

            return new GenerationOptions(key, diff, timeSig, bars);
        }

        // Metodo generico per selezionare da Enum
        private static T SelectEnum<T>(string prompt) where T : struct, Enum
        {
            Console.WriteLine($"\n{prompt}");
            var values = Enum.GetValues<T>();

            for (int i = 0; i < values.Length; i++)
            {
                Console.WriteLine($"[{i + 1}] {values[i]}");
            }

            while (true)
            {
                Console.Write("Selezione > ");
                if (int.TryParse(Console.ReadLine(), out int choice) && choice > 0 && choice <= values.Length)
                {
                    return values[choice - 1];
                }
                Console.WriteLine("Input non valido. Riprova.");
            }
        }

        private static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write($"\n{prompt}");
                if (int.TryParse(Console.ReadLine(), out int result) && result >= min && result <= max)
                {
                    return result;
                }
                Console.WriteLine($"Inserisci un numero tra {min} e {max}.");
            }
        }
    }
}

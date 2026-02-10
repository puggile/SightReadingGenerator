using Microsoft.Extensions.Options;
using MusicTrainer.Core.Interfaces;
using MusicTrainer.Core.Models;
using MusicTrainer.Core.Settings;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace MusicTrainer.Infrastructure.Services
{
    public class LocalScoreConverter : IScoreConverter
    {
        private readonly ToolSettings _settings;

        public LocalScoreConverter(IOptions<AppSettings> options)
        {
            _settings = options.Value.ToolSettings;
        }

        // Helper per risolvere i path (gestisce sia assoluti che relativi)
        private string ResolvePath(string path)
        {
            if (Path.IsPathRooted(path))
            {
                return path;
            }
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path);
        }


        public async Task<string> SaveAbcFileAsync(GeneratedScore score, string outputDirectory)
        {
            string targetDir = string.IsNullOrWhiteSpace(outputDirectory)
                ? ResolvePath(_settings.OutputDirectory)
                : outputDirectory;


            // Assicuriamoci che la directory esista
            if (!Directory.Exists(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }

            // Creiamo un nome file univoco: "Score_CMajor_guid.abc"
            string fileName = $"Score_{score.Key}_{Guid.NewGuid().ToString().Substring(0, 8)}.abc";
            string fullPath = Path.Combine(outputDirectory, fileName);

            // Aggiungiamo l'header X:1 se manca (l'LLM a volte lo scorda, ma serve per il file)
            string contentToWrite = score.AbcContent;
            if (!contentToWrite.Contains("X:"))
            {
                contentToWrite = $"X:1\n{contentToWrite}";
            }

            // Scrittura asincrona
            await File.WriteAllTextAsync(fullPath, contentToWrite);

            Console.WriteLine($"[IO] File ABC salvato in: {fullPath}");
            return fullPath;
        }

        public async Task<string> ConvertToMusicXmlAsync(string abcFilePath)
        {
            if (!File.Exists(abcFilePath)) throw new FileNotFoundException("File ABC mancante", abcFilePath);


            string pythonPath = ResolvePath(_settings.PythonVenvPath);
            string scriptPath = ResolvePath(_settings.Abc2XmlScriptPath);

            if (!File.Exists(pythonPath)) throw new FileNotFoundException("Python venv non trovato", pythonPath);
            if (!File.Exists(scriptPath)) throw new FileNotFoundException("Script abc2xml non trovato", scriptPath);

            string outputDir = Path.GetDirectoryName(abcFilePath);

            // Comando: python.exe abc2xml.py "input.abc" -o "outputDir"
            // Nota: abc2xml genera un file con lo stesso nome ma estensione .xml
            var startInfo = new ProcessStartInfo
            {
                FileName = pythonPath,
                Arguments = $"\"{scriptPath}\" \"{abcFilePath}\" -o \"{outputDir}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            Console.WriteLine("[PYTHON] Avvio conversione ABC -> MusicXML...");

            using (var process = new Process { StartInfo = startInfo })
            {
                process.Start();
                string errors = await process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();

                if (process.ExitCode != 0 && !string.IsNullOrWhiteSpace(errors))
                {
                    // abc2xml a volte scrive warning su stderr, ma se l'exit code è 0 va bene.
                    throw new Exception($"Python Error: {errors}");
                }
            }

            // Calcoliamo il path atteso del file XML
            string xmlPath = Path.ChangeExtension(abcFilePath, ".xml");

            // abc2xml a volte usa .xml o .musicxml, verifichiamo
            if (!File.Exists(xmlPath))
            {
                throw new Exception($"Il file XML non è stato generato in: {xmlPath}");
            }

            Console.WriteLine($"[XML] Generato: {xmlPath}");
            return xmlPath;
        }

        public async Task<string> ConvertToPdfAsync(string inputFilePath)
        {
            // Qui ora ci aspettiamo un XML in ingresso, ma MuseScore accetta entrambi
            if (!File.Exists(inputFilePath)) throw new FileNotFoundException("Input file mancante", inputFilePath);

            string outputPath = Path.ChangeExtension(inputFilePath, ".pdf");

            // Comando MuseScore 3: MuseScore3.exe input.xml -o output.pdf
            var startInfo = new ProcessStartInfo
            {
                FileName = _settings.MuseScorePath,
                Arguments = $"\"{inputFilePath}\" -o \"{outputPath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            Console.WriteLine("[MUSESCORE] Avvio rendering PDF...");

            using (var process = new Process { StartInfo = startInfo })
            {
                process.Start();
                // MuseScore scrive molto stderr (debug info Qt), lo ignoriamo se esce con 0
                await process.WaitForExitAsync();
            }

            if (!File.Exists(outputPath))
            {
                throw new Exception("MuseScore non ha generato il PDF.");
            }

            Console.WriteLine($"[PDF] Generato: {outputPath}");
            return outputPath;
        }
    }
}

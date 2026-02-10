using MusicTrainer.Core.Models;
using System.Threading.Tasks;

namespace MusicTrainer.Core.Interfaces
{
    // 1. Responsabile della comunicazione con l'LLM
    public interface IMusicGenerator
    {
        // Restituisce il contenuto ABC grezzo pulito
        Task<GeneratedScore> GenerateScoreAsync(GenerationOptions options);
    }

    // 2. Responsabile della conversione (ABC -> MusicXML -> PDF)
    public interface IScoreConverter
    {
        // Salva il file ABC su disco
        Task<string> SaveAbcFileAsync(GeneratedScore score, string outputDirectory);

        // Converte ABC in MusicXML (restituisce il path del file creato)
        Task<string> ConvertToMusicXmlAsync(string abcFilePath);

        // Converte MusicXML (o ABC diretto) in PDF (restituisce il path del file creato)
        Task<string> ConvertToPdfAsync(string inputFilePath);
    }
}
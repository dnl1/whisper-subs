using System.Threading;
using System.Threading.Tasks;

namespace WhisperSubs.Providers
{
    public interface ITranslationProvider
    {
        Task<string> TranslateSrtAsync(string srtContent, string sourceLanguage, string targetLanguage, CancellationToken cancellationToken);
    }
}

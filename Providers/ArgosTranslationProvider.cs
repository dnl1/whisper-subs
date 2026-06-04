using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace WhisperSubs.Providers
{
    public class ArgosTranslationProvider : ITranslationProvider
    {
        private readonly string _pythonPath;
        private static string? _extractedScriptPath;
        private static readonly object _extractLock = new();

        public ArgosTranslationProvider(string pythonPath)
        {
            _pythonPath = string.IsNullOrWhiteSpace(pythonPath) ? "python3" : pythonPath;
        }

        public async Task<string> TranslateSrtAsync(string srtContent, string sourceLanguage, string targetLanguage, CancellationToken cancellationToken)
        {
            var scriptPath = GetOrExtractScript();
            var inputJson = JsonSerializer.Serialize(new { srt = srtContent, source = sourceLanguage, target = targetLanguage });

            var startInfo = new ProcessStartInfo
            {
                FileName = _pythonPath,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            startInfo.ArgumentList.Add(scriptPath);

            using var process = new Process { StartInfo = startInfo };
            process.Start();

            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();

            await process.StandardInput.WriteAsync(inputJson);
            process.StandardInput.Close();

            try
            {
                await process.WaitForExitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                throw;
            }

            var output = await outputTask;
            var error = await errorTask;

            if (process.ExitCode != 0)
            {
                var msg = string.IsNullOrWhiteSpace(error) ? $"exit code {process.ExitCode}" : error.Trim();
                throw new InvalidOperationException($"Argos translate error: {msg}");
            }

            return output;
        }

        private static string GetOrExtractScript()
        {
            if (_extractedScriptPath != null && File.Exists(_extractedScriptPath))
                return _extractedScriptPath;

            lock (_extractLock)
            {
                if (_extractedScriptPath != null && File.Exists(_extractedScriptPath))
                    return _extractedScriptPath;

                var tempDir = Path.Combine(Path.GetTempPath(), "WhisperSubs");
                Directory.CreateDirectory(tempDir);
                var scriptPath = Path.Combine(tempDir, "translate_srt.py");

                if (!File.Exists(scriptPath))
                {
                    using var stream = Assembly.GetExecutingAssembly()
                        .GetManifestResourceStream("WhisperSubs.Resources.translate_srt.py")
                        ?? throw new InvalidOperationException("Embedded resource 'translate_srt.py' not found");
                    using var fileStream = File.Create(scriptPath);
                    stream.CopyTo(fileStream);
                }

                _extractedScriptPath = scriptPath;
                return scriptPath;
            }
        }
    }
}

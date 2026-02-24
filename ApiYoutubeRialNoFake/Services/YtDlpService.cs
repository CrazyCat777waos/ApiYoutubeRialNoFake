using ApiYoutubeRialNoFake.Models;
using System.Diagnostics;
using System.Text.Json;

namespace ApiYoutubeRialNoFake.Services
{
    public class YtDlpService : IYtDlpService
    {
        private readonly ILogger<YtDlpService> _logger;

        public YtDlpService (ILogger<YtDlpService> logger)
        {
            _logger = logger;
        }

        public async Task<DownloadResult> DownloadAsync(string url, AudioFormat format, CancellationToken ct)
        {
            url = url.Trim();
            ValidateYouTubeUrl(url);

            var sw = Stopwatch.StartNew();
            _logger.LogInformation("Iniciando descarga: {url}", url);    

            var tempFolder =Path.Combine(Path.GetTempPath(), "yt-api");
            var requestFolder = Path.Combine(tempFolder, Guid.NewGuid().ToString());
            Directory.CreateDirectory(requestFolder);

            var outputTemplate = Path.Combine(requestFolder, "%(title)s.%(ext)s");
            var formatArg = format == AudioFormat.Mp3 ? "mp3" : "wav";

            var psi = new ProcessStartInfo
            {
                FileName = "yt-dlp",
                Arguments = $"-x --audio-format {formatArg} --restrict-filenames --no-part --extractor-args \"youtube:player_client=web,mweb\" -o \"{outputTemplate}\" --print after_move:filepath \"{url}\"",
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = psi };
            if(!process.Start())
            {
                _logger.LogError("No se pudo inciar yt-dlp");
                throw new InvalidOperationException("No se pudo inciar yt-dlp");
            }

            string output = await process.StandardOutput.ReadToEndAsync();
            string? filePath = output.Split('\n')
                .LastOrDefault(line => !string.IsNullOrWhiteSpace(line));            

            string errors = await process.StandardError.ReadToEndAsync();

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromMinutes(5));

            await process.WaitForExitAsync(timeoutCts.Token);

            if (process.ExitCode != 0 || string.IsNullOrEmpty(filePath))
            {
                _logger.LogError("yt-dlp falló con error: {errors}", errors);
                throw new InvalidOperationException($"yt-dlp falló: {errors}");
            }

            sw.Stop();
            _logger.LogInformation("Descarga completada en {ms} ms: {filePath}",sw.ElapsedMilliseconds ,filePath);
            if (!System.IO.File.Exists(filePath))
            {
                _logger.LogError("yt-dlp dijo que el archivo existía pero no está: {filePath}", filePath);
                throw new FileNotFoundException("yt-dlp no generó el archivo esperado.");
            }

            return new DownloadResult
            {
                FilePath = filePath,
                FileName = Path.GetFileName(filePath)
            };


        }

        public async Task<List<PlaylistVideoDto>> GetPlaylistAsync(string url)
        {
            url = url.Trim();
            ValidateYouTubeUrl(url);
            _logger.LogInformation("Obteniendo la playlist: {url}", url);

            var psi = new ProcessStartInfo
            {
                FileName = "yt-dlp",
                Arguments = $"--flat-playlist -J \"{url}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = psi };
            process.Start();

            string output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();

            _logger.LogInformation("JSON recibido (primeros 2000 chars): {json}",
    output.Length > 2000 ? output[..2000] : output);


            var playlist = JsonSerializer.Deserialize<PlaylistJsonDto>(output);
            if (playlist?.Entries == null || playlist.Entries.Count == 0)
                return new List<PlaylistVideoDto>();

            var baseUrl = url.Contains("music.youtube.com")
                ? "https://music.youtube.com/watch?v="
                : "https://www.youtube.com/watch?v=";

            // Máximo 4 descargas de info en paralelo para no saturar
            var semaphore = new SemaphoreSlim(4);
            var tasks = playlist.Entries.Select(async entry =>
            {
                var videoUrl = !string.IsNullOrEmpty(entry?.WebpageUrl)
                    ? entry.WebpageUrl
                    : !string.IsNullOrEmpty(entry?.Id)
                        ? $"{baseUrl}{entry.Id}"
                        : null;

                if (string.IsNullOrEmpty(videoUrl))
                    return new PlaylistVideoDto { Title = entry?.Title ?? "Sin título" };

                // Ya tenemos toda la info en el entry, no necesitamos llamar GetVideoInfoAsync
                var thumbnail = entry.Thumbnails?.LastOrDefault()?.Url ?? string.Empty;
                var duration = entry.Duration > 0 ? entry.Duration : 0;

                return new PlaylistVideoDto
                {
                    Id = entry.Id ?? string.Empty,
                    Title = entry.Title ?? "Sin título",
                    Duration = duration,
                    Channel = entry.Uploader ?? entry.Channel ?? string.Empty,
                    Thumbnails = new List<Thumbnail> { new Thumbnail { Url = thumbnail } },
                    Url = videoUrl
                };
            });

            var results = await Task.WhenAll(tasks);
            return results.ToList();
        }
        public async Task<VideoMetadata> GetVideoInfoAsync(string url)
        {
            url = url.Trim();
            ValidateYouTubeUrl(url);
            _logger.LogInformation("Obteniendo información del video: {url}", url);

            var psi = new ProcessStartInfo
            {
                FileName = "yt-dlp",
                Arguments = $"-J --extractor-args \"youtube:player_client=mediaconnect\" \"{url}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = psi };

            if (!process.Start())
            {
                _logger.LogError("No se pudo iniciar yt-dlp para video info");
                throw new InvalidOperationException("No se pudo iniciar yt-dlp");
            }

            string output = await process.StandardOutput.ReadToEndAsync();
            string errors = await process.StandardError.ReadToEndAsync();

            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromMinutes(2));
            await process.WaitForExitAsync(timeoutCts.Token);

            if (process.ExitCode != 0)
            {
                _logger.LogError("yt-dlp falló al obtener info: {errors}", errors);
                throw new InvalidOperationException($"yt-dlp falló: {errors}");
            }

            var json = JsonSerializer.Deserialize<VideoJsonDto>(output);

            return new VideoMetadata
            {
                Title = json.Title,
                Author = json.Uploader,
                Duration = TimeSpan.FromSeconds(json.Duration).ToString(@"hh\:mm\:ss"),
                ThumbnailUrl = json.Thumbnail
            };
        }

        private void ValidateYouTubeUrl(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                !(uri.Host.EndsWith("youtube.com") ||
                  uri.Host.EndsWith("youtu.be") ||
                  uri.Host.EndsWith("music.youtube.com")))
            {
                _logger.LogWarning("URL no permitida: {url}", url);
                throw new ArgumentException("Solo se permiten URLs de YouTube o YouTube Music");
            }
        }


    }

}

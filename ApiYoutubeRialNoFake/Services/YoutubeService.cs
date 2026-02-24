using System.Net;
using YoutubeExplode;
using YoutubeExplode.Videos.Streams;
using ApiYoutubeRialNoFake.Models;
namespace ApiYoutubeRialNoFake.Services
{
    public class YoutubeService
    {
        private readonly YoutubeClient _youtube;
        private readonly string _tempPath;

        public YoutubeService()
        {
            _youtube = new YoutubeClient();

            _tempPath = Path.Combine(Path.GetTempPath(), "YoutubeDownloads");
            Directory.CreateDirectory(_tempPath);
        }

        public async Task<VideoMetadata> GetVideoInfoAsync(string url)
        {
            var video = await _youtube.Videos.GetAsync(url);

            return new VideoMetadata
            {
                Id = video.Id,
                Title = video.Title,
                Author = video.Author.ChannelTitle,
                Duration = video.Duration?.ToString(@"hh\:mm\:ss") ?? "Desconocida",
                ThumbnailUrl = video.Thumbnails[0].Url
            };
        }

        public async Task<DownloadResult> DownloadAudioAsync(string url, CancellationToken cancellationToken = default)
        {
            var video = await _youtube.Videos.GetAsync(url, cancellationToken);
            var manifest = await _youtube.Videos.Streams.GetManifestAsync(video.Id, cancellationToken);

            var audioStreamInfo = manifest
                .GetAudioOnlyStreams()
                .OrderByDescending(s => s.Bitrate)
                .FirstOrDefault();

            if (audioStreamInfo == null)
                throw new Exception("No se encontraron streams de audio en este video.");

            var safeName = SanitizeFileName(video.Title);
            var extension = audioStreamInfo.Container.Name;
            var fileName = $"{safeName}.{extension}";
            var filePath = Path.Combine(_tempPath, Guid.NewGuid().ToString() + "_" + fileName);

            await _youtube.Videos.Streams.DownloadAsync(
                audioStreamInfo,
                filePath,
                cancellationToken: cancellationToken
            );

            return new DownloadResult
            {
                FilePath = filePath,
                FileName = fileName
            };
        }

        public async Task<List<VideoMetadata>> GetPlaylistVideosAsync(string playlistUrl)
        {
            var videos = _youtube.Playlists.GetVideosAsync(playlistUrl);
            var videoMetadataList = new List<VideoMetadata>();

            await foreach (var video in videos)
            {
                videoMetadataList.Add(new VideoMetadata
                {
                    Id = video.Id,
                    Title = video.Title,
                    Author = video.Author.ChannelTitle,
                    Duration = video.Duration?.ToString(@"hh\:mm\:ss") ?? "Desconocida",
                    ThumbnailUrl = video.Thumbnails.FirstOrDefault()?.Url ?? ""
                });
            }

            return videoMetadataList;
        }

        private string SanitizeFileName(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');

            var extras = new[] { '?', ':', '+', '=', '&', '%' };
            foreach (var c in extras)
                name = name.Replace(c, '_');

            while (name.Contains("__"))
                name = name.Replace("__", "_");

            var max = 100;
            if (name.Length > max)
                name = name[..max];

            return name;
        }
    }
}

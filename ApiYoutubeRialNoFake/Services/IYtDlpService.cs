using ApiYoutubeRialNoFake.Models;

namespace ApiYoutubeRialNoFake.Services
{
    public interface IYtDlpService
    {
        Task<DownloadResult> DownloadAsync(string url, AudioFormat format, CancellationToken ct);
        Task<List<PlaylistVideoDto>> GetPlaylistAsync(string url);
        Task<VideoMetadata> GetVideoInfoAsync(string url);
    }
}

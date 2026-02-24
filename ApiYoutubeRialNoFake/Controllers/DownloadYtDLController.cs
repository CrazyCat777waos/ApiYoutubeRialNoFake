using Microsoft.AspNetCore.Mvc;
using ApiYoutubeRialNoFake.Services;
using ApiYoutubeRialNoFake.Models;
using AngleSharp.Io;
using System.Diagnostics;
using System.Text.Json;
namespace ApiYoutubeRialNoFake.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class DownloadYtDLController : ControllerBase
    {
        private readonly IYtDlpService _ytDlpService;

        public DownloadYtDLController(IYtDlpService ytDlpService)
        {
            _ytDlpService = ytDlpService;
        }

        [HttpPost("download")]
        public async Task<IActionResult> DownloadMp3([FromBody] VideoUrlRequest request, CancellationToken ct)
        {
            var result = await _ytDlpService.DownloadAsync(request.Url, request.Format, ct);

            var mimeType = request.Format == AudioFormat.Mp3 ? "audio/mpeg" : "audio/wav";
            var stream = new FileStream(
                result.FilePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read);
            Response.RegisterForDispose(stream);

            Response.OnCompleted(() =>
            {
                try
                {
                    System.IO.File.Delete(result.FilePath);
                }
                catch { }
                return Task.CompletedTask;
            });

            return File(stream, mimeType, result.FileName);

        }
        [HttpPost("playListInfo")]
        public async Task<IActionResult> GetPlaylistAsync([FromQuery]string url)
        {
            var videos = await _ytDlpService.GetPlaylistAsync(url);
            return Ok(videos);
        }
        [HttpPost("info")]
        public async Task<IActionResult> GetVideoInfo([FromBody] VideoUrlRequest request)
        {
            var video = await _ytDlpService.GetVideoInfoAsync(request.Url);
            return Ok(video);
        }


    }
}

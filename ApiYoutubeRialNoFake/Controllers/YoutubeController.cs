using Microsoft.AspNetCore.Mvc;
using ApiYoutubeRialNoFake.Services;
using ApiYoutubeRialNoFake.Models;


namespace ApiYoutubeRialNoFake.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class YoutubeController : Controller
    {
        private readonly YoutubeService _youtubeService;
        private readonly ILogger<YoutubeController> _logger;

        public YoutubeController(YoutubeService youtubeService, ILogger<YoutubeController> logger)
        {
            _youtubeService = youtubeService;
            _logger = logger;
        }

        /// <summary>
        /// Obtiene la información/metadatos de un video de YouTube
        /// </summary>
        /// <param name="request">URL del video</param>
        /// <returns>Metadatos del video</returns>
        [HttpPost("info")]
        [ProducesResponseType(typeof(VideoMetadata), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetVideoInfo([FromBody] VideoUrlRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.Url))
                    return BadRequest(new { error = "La URL del video es requerida" });

                var metadata = await _youtubeService.GetVideoInfoAsync(request.Url);
                return Ok(metadata);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error obteniendo información del video");
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Descarga el audio de un video de YouTube y devuelve el archivo
        /// </summary>
        /// <param name="request">URL del video</param>
        /// <returns>Archivo de audio</returns>
        [HttpPost("download")]
        [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> DownloadAudio([FromBody] VideoUrlRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.Url))
                    return BadRequest(new { error = "La URL del video es requerida" });

                var result = await _youtubeService.DownloadAudioAsync(request.Url);

                // Leer el archivo y devolverlo como respuesta
                var fileBytes = await System.IO.File.ReadAllBytesAsync(result.FilePath);

                // Eliminar el archivo temporal después de leerlo
                System.IO.File.Delete(result.FilePath);

                return File(fileBytes, "audio/mpeg", result.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error descargando audio del video");
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene la lista de videos de una playlist
        /// </summary>
        /// <param name="request">URL de la playlist</param>
        /// <returns>Lista de metadatos de videos</returns>
        [HttpPost("playlist")]
        [ProducesResponseType(typeof(List<VideoMetadata>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetPlaylistVideos([FromBody] PlaylistUrlRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.Url))
                    return BadRequest(new { error = "La URL de la playlist es requerida" });

                var videos = await _youtubeService.GetPlaylistVideosAsync(request.Url);
                return Ok(videos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error obteniendo videos de la playlist");
                return BadRequest(new { error = ex.Message });
            }
        }
    }
}

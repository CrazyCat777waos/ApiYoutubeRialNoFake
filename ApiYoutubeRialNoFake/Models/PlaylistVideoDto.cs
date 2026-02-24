using System.Text.Json.Serialization;

namespace ApiYoutubeRialNoFake.Models
{
    public class PlaylistVideoDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; }
        [JsonPropertyName("title")]
        public string Title { get; set; }
        [JsonPropertyName("duration")]
        public int Duration { get; set; }
        [JsonPropertyName("channel")]
        public string Channel { get; set; }
        [JsonPropertyName("thumbnails")]
        public List<Thumbnail> Thumbnails { get; set; }
        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty; // ← NUEVO
    }
}

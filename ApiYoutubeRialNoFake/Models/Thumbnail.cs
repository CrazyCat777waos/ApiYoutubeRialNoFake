using System.Text.Json.Serialization;

namespace ApiYoutubeRialNoFake.Models
{
    public class Thumbnail
    {
        [JsonPropertyName("url")]
        public string Url { get; set; }
        [JsonPropertyName("width")]
        public int Width { get; set; }
        [JsonPropertyName("height")]
        public int Height { get; set; }

    }
}

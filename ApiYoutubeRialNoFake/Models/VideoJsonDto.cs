using System.Text.Json.Serialization;

namespace ApiYoutubeRialNoFake.Models
{
    public class VideoJsonDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; }
        [JsonPropertyName("title")]
        public string Title { get; set; }
        [JsonPropertyName("uploader")]
        public string Uploader { get; set; }
        [JsonPropertyName("duration")]
        public double Duration { get; set; }
        [JsonPropertyName("thumbnail")]
        public string Thumbnail { get; set; }
    }

}


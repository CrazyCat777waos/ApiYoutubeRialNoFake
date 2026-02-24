using System.Text.Json.Serialization;

namespace ApiYoutubeRialNoFake.Models
{
    public class PlaylistJsonDto
    {
        [JsonPropertyName("entries")]
        public List<PlaylistEntryJsonDto> Entries { get; set; } = new();


    }
}

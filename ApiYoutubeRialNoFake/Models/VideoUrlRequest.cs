namespace ApiYoutubeRialNoFake.Models
{
    public class VideoUrlRequest
    {
        public string Url { get; set; } = string.Empty;
        public AudioFormat Format { get; set; } = AudioFormat.Mp3;
    }
}

using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ResultMessageDto
    {
        public ResultMessageDto() { }

        public ResultMessageDto(int code, string message)
        {
            Code = code;
            Message = message;
        }

        [JsonPropertyName("code")]
        public int Code { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;
    }
}

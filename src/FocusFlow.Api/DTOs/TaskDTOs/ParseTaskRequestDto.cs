using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace FocusFlow.Api.DTOs.TaskDTOs;

public class ParseTaskRequestDto {
    [Required, MaxLength(3000)]
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;
}

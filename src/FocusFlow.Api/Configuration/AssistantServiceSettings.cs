namespace FocusFlow.Api.Configuration;

public class AssistantServiceSettings {
    public const string SectionName = "AssistantService";

    public string ExtractionBaseUrl { get; set; } = "http://localhost:8000/";
    public string DecisionBaseUrl { get; set; } = "http://localhost:8001/";
    public string ApiKey { get; set; } = string.Empty;
}

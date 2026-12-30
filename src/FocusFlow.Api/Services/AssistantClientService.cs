using System.Net.Http.Json;
using System.Text.Json;
using FocusFlow.Api.Configuration;
using FocusFlow.Api.DTOs.AIDTOs;
using Microsoft.Extensions.Options;

namespace FocusFlow.Api.Services;

public class AssistantServiceException(string message, Exception? inner = null)
    : Exception(message, inner);

public class AssistantClientService(
    HttpClient http,
    IOptions<AssistantServiceSettings> settings) {
    private readonly AssistantServiceSettings _settings = settings.Value;

    public async Task<ExtractTasksResponseDto> ExtractTasksAsync(
        string text,
        CancellationToken ct) {
        using var request = CreateRequest(
            _settings.ExtractionBaseUrl,
            "extract_tasks",
            "X-API-Key",
            new ExtractTasksRequestDto { Text = text });

        return await SendAsync<ExtractTasksResponseDto>(
            request,
            "Task extraction failed.",
            ct);
    }

    public async Task<DecisionResponseDto> MakeDecisionAsync(
        DecisionRequestDto requestBody,
        CancellationToken ct) {
        using var request = CreateRequest(
            _settings.DecisionBaseUrl,
            "make_decision",
            "X-API-Key",
            requestBody);

        return await SendAsync<DecisionResponseDto>(
            request,
            "Decision making failed.",
            ct);
    }

    private HttpRequestMessage CreateRequest<T>(
        string baseUrl,
        string path,
        string apiKeyHeader,
        T body) {
        if (string.IsNullOrWhiteSpace(baseUrl))
            throw new AssistantServiceException("Assistant service URL is not configured.");

        var uri = new Uri($"{baseUrl.TrimEnd('/')}/{path}");
        var request = new HttpRequestMessage(HttpMethod.Post, uri) {
            Content = JsonContent.Create(body)
        };

        request.Headers.TryAddWithoutValidation(apiKeyHeader, _settings.ApiKey);
        return request;
    }

    private async Task<T> SendAsync<T>(
        HttpRequestMessage request,
        string failureMessage,
        CancellationToken ct) {
        try {
            using var response = await http.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                ct);

            if (!response.IsSuccessStatusCode) {
                var detail = await TryReadErrorDetailAsync(response, ct);
                var message = string.IsNullOrWhiteSpace(detail)
                    ? $"{failureMessage} ({(int)response.StatusCode})"
                    : $"{failureMessage} {detail}";

                throw new AssistantServiceException(message);
            }

            return await response.Content.ReadFromJsonAsync<T>(ct)
                ?? throw new AssistantServiceException("Empty response from assistant service.");
        }
        catch (AssistantServiceException) {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or NotSupportedException
            || (ex is TaskCanceledException && !ct.IsCancellationRequested)) {
            throw new AssistantServiceException(failureMessage, ex);
        }
    }

    private static async Task<string?> TryReadErrorDetailAsync(
        HttpResponseMessage response,
        CancellationToken ct) {
        try {
            var content = await response.Content.ReadAsStringAsync(ct);
            if (string.IsNullOrWhiteSpace(content))
                return null;

            using var document = JsonDocument.Parse(content);
            if (document.RootElement.TryGetProperty("detail", out var detail)
                && detail.ValueKind == JsonValueKind.String) {
                return detail.GetString();
            }

            return null;
        }
        catch (Exception ex) when (ex is JsonException or HttpRequestException or TaskCanceledException) {
            return null;
        }
    }
}

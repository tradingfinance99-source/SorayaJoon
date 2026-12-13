
using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

public sealed class AiChatService
{
    private const int MaxHistory = 12;

    private readonly HttpClient _http;
    private readonly string _model;
    private readonly string _systemPrompt;

    private readonly ConcurrentDictionary<long, List<(string Role, string Content)>> _history = new();

    public AiChatService(
        string apiKey,
        string baseUrl,
        string model,
        string systemPrompt)
    {
        _model = model;
        _systemPrompt = systemPrompt;

        _http = new HttpClient
        {
            BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromSeconds(60)
        };

        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", apiKey);
    }

    public async Task<string?> ReplyAsync(
        long chatId,
        string userName,
        string message,
        CancellationToken ct)
    {
        var history = _history.GetOrAdd(
            chatId,
            _ => new List<(string Role, string Content)>());

        object[] messages;

        lock (history)
        {
            history.Add(("user", $"{userName}: {message}"));

            while (history.Count > MaxHistory)
                history.RemoveAt(0);

            messages = new object[]
            {
                new { role = "system", content = _systemPrompt }
            }
            .Concat(history.Select(x => (object)new
            {
                role = x.Role,
                content = x.Content
            }))
            .ToArray();
        }

        var body = new
        {
            model = _model,
            messages,
            max_tokens = 300
        };

        using var response = await _http.PostAsJsonAsync(
            "chat/completions",
            body,
            ct);

        var json = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(
                $"AI API Error {(int)response.StatusCode}: {json}");
        }

        using var doc = JsonDocument.Parse(json);

        var reply = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        if (string.IsNullOrWhiteSpace(reply))
            return null;

        lock (history)
        {
            history.Add(("assistant", reply));

            while (history.Count > MaxHistory)
                history.RemoveAt(0);
        }

        return reply.Trim();
    }
}

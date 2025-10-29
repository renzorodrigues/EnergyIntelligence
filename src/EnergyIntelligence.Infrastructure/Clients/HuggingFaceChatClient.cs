namespace EnergyIntelligence.Infrastructure.Clients;

using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using EnergyIntelligence.Infrastructure.Options;
using Microsoft.Extensions.Options;

public sealed class HuggingFaceChatClient
{
    private readonly HttpClient _http;
    private readonly HuggingFaceOptions _opt;

    public HuggingFaceChatClient(HttpClient http, IOptions<HuggingFaceOptions> opt)
    {
        _http = http;
        _opt = opt.Value;

        _http.BaseAddress = new Uri(_opt.BaseUrl.TrimEnd('/') + "/");
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _opt.ApiKey
        );
        _http.Timeout = TimeSpan.FromSeconds(_opt.TimeoutSeconds);
    }

    public async Task<string> ChatAsync(string prompt, CancellationToken ct = default)
    {
        // conversa acumulada (estilo OpenAI)
        var messages = new List<object>
        {
            new
            {
                role = "system",
                content = "Você é um analista de energia da ANEEL. Responda em português, claro e conciso."
            },
            new { role = "user", content = prompt }
        };

        var sb = new StringBuilder();
        const int maxTurns = 3; // até 3 'continues' para completar

        for (int turn = 0; turn < maxTurns; turn++)
        {
            var payload = new
            {
                model = _opt.Model,
                messages,
                max_tokens = _opt.MaxTokens,
                temperature = _opt.Temperature
            };

            using var content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json"
            );
            using var resp = await _http.PostAsync("chat/completions", content, ct);

            var body = await resp.Content.ReadAsStringAsync(ct);
            if (resp.StatusCode == HttpStatusCode.TooManyRequests)
                throw new HttpRequestException(
                    "Rate limit atingido no Hugging Face (429). Tente novamente em instantes."
                );

            if (!resp.IsSuccessStatusCode)
                throw new HttpRequestException($"HF Router erro {(int)resp.StatusCode}: {body}");

            using var doc = JsonDocument.Parse(body);
            var choice = doc.RootElement.GetProperty("choices")[0];
            var piece = choice.GetProperty("message").GetProperty("content").GetString() ?? "";
            var finish = choice.TryGetProperty("finish_reason", out var fr) ? fr.GetString() : null;

            sb.Append(piece);

            // terminou naturalmente? (não por limite)
            if (!string.Equals(finish, "length", StringComparison.OrdinalIgnoreCase))
                break;

            // caso tenha parado por 'length', pedimos para continuar
            messages.Add(new { role = "assistant", content = piece });
            messages.Add(
                new { role = "user", content = "Continue a resposta exatamente de onde parou." }
            );
        }

        return sb.ToString();
    }
}

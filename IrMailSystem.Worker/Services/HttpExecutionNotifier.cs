using System.Net.Http.Headers;
using System.Text.Json;
using System.Text;
using IrMailSystem.Shared.Models.Campaigns;

namespace IrMailSystem.Worker.Services;

public class HttpExecutionNotifier : IExecutionNotifier
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public HttpExecutionNotifier(HttpClient http, IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    public async Task NotifyAsync(ExecutionStatusDto dto, CancellationToken ct = default)
    {
        var key = _config["Internal:Key"];
        var url = _config["Internal:ExecutionNotifyUrl"]?.TrimEnd('/') ?? "/api/internal/executions";
        var target = $"{url}/{dto.ExecutionId}/events";

        var json = JsonSerializer.Serialize(dto);
        using var req = new HttpRequestMessage(HttpMethod.Post, target)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        if (!string.IsNullOrEmpty(key)) req.Headers.Add("X-Internal-Key", key);

        try
        {
            var res = await _http.SendAsync(req, ct);
            // ignore non-success but log
            if (!res.IsSuccessStatusCode)
            {
                // TODO: get logger via DI if needed; swallow here to avoid blocking sending flow
            }
        }
        catch
        {
            // swallow or log
        }
    }
}

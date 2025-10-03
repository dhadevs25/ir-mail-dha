using System.Collections;
using System.Reflection;
using System.Text.Json;
using IrMailSystem.Shared.Entities.MailContents;
using IrMailSystem.Shared.Repositories;
using IrMailSystem.Shared.Repositories.Templates;
using IrMailSystem.Shared.Extensions;

namespace IrMailSystem.Shared.Services.Campaigns;

public interface IRenderService
{
    Task<(string Subject, string BodyHtml)> RenderAsync(int contentId, string subjectTemplate, object variables, CancellationToken ct);
}

public class RenderService : IRenderService
{
    private readonly IMailContentRepository _mailContentRepository;
    private readonly ITemplateRepository _templateRepository;
    private readonly ILayoutRepository _layoutRepository;

    public RenderService(
        IMailContentRepository mailContentRepository,
        ITemplateRepository templateRepository,
        ILayoutRepository layoutRepository)
    {
        _mailContentRepository = mailContentRepository;
        _templateRepository = templateRepository;
        _layoutRepository = layoutRepository;
    }

    public async Task<(string Subject, string BodyHtml)> RenderAsync(int contentId, string subjectTemplate, object variables, CancellationToken ct)
    {
        MailContent? content = null;
        if (contentId > 0)
        {
            content = await _mailContentRepository.GetWithImagesAsync(contentId);
        }

        string body = content?.HtmlContent ?? string.Empty;
        string subject = subjectTemplate ?? string.Empty;

        // Build top-level dictionary (case-insensitive)
        var topLevel = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        if (variables != null)
        {
            if (variables is IDictionary<string, object> objDict)
            {
                foreach (var kv in objDict) topLevel[kv.Key] = kv.Value;
            }
            else if (variables is IDictionary<string, string> strDict)
            {
                foreach (var kv in strDict) topLevel[kv.Key] = kv.Value;
            }
            else if (variables is IDictionary nonGenericDict)
            {
                foreach (DictionaryEntry entry in nonGenericDict)
                {
                    var key = entry.Key?.ToString();
                    if (!string.IsNullOrEmpty(key)) topLevel[key!] = entry.Value;
                }
            }
            else if (variables is JsonElement je && je.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in je.EnumerateObject()) topLevel[prop.Name] = prop.Value;
            }
            else
            {
                var props = variables.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
                foreach (var p in props)
                {
                    try { topLevel[p.Name] = p.GetValue(variables); } catch { }
                }
            }
        }

        // Đảm bảo alias phổ biến
        if (variables != null)
        {
            if (!topLevel.ContainsKey("client")) topLevel["client"] = variables;
            if (!topLevel.ContainsKey("variables")) topLevel["variables"] = variables;
        }

        // CHỈNH MỚI: nếu "variables" là dictionary/expando => merge nhẹ vào top-level (không override)
        if (topLevel.TryGetValue("variables", out var vv) && vv is not null)
        {
            void MergeNoOverride(object src)
            {
                if (src is IDictionary<string, object> d1)
                {
                    foreach (var kv in d1)
                        if (!topLevel.ContainsKey(kv.Key)) topLevel[kv.Key] = kv.Value;
                }
                else if (src is IDictionary d2)
                {
                    foreach (DictionaryEntry de in d2)
                    {
                        var key = de.Key?.ToString();
                        if (!string.IsNullOrEmpty(key) && !topLevel.ContainsKey(key!))
                            topLevel[key!] = de.Value;
                    }
                }
            }
            MergeNoOverride(vv);
        }

        bool TryResolveToken(string token, out string result)
        {
            result = string.Empty;
            if (string.IsNullOrWhiteSpace(token)) return false;

            if (topLevel.TryGetValue(token, out var v) && v != null)
            {
                result = v is JsonElement je2 ? JsonElementToString(je2) : v.ToString() ?? string.Empty;
                return true;
            }

            var parts = token.Split('.', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return false;

            object? current = null;
            int idx = 0;

            if (topLevel.TryGetValue(parts[0], out var topVal))
            {
                current = topVal;
                idx = 1;
            }
            else
            {
                current = variables;
                idx = 0;
            }

            for (int pi = idx; pi < parts.Length; pi++)
            {
                var part = parts[pi];
                if (current == null) return false;

                if (current is JsonElement curJe)
                {
                    if (curJe.ValueKind == JsonValueKind.Object && curJe.TryGetProperty(part, out var prop))
                    { current = prop; continue; }
                    return false;
                }

                if (current is IDictionary<string, object> curDict)
                {
                    if (curDict.TryGetValue(part, out var tmp)) { current = tmp; continue; }
                    return false;
                }
                if (current is IDictionary<string, string> curStrDict)
                {
                    if (curStrDict.TryGetValue(part, out var tmp2)) { current = tmp2; continue; }
                    return false;
                }
                if (current is IDictionary curNonGeneric)
                {
                    if (curNonGeneric.Contains(part)) { current = curNonGeneric[part]; continue; }
                    return false;
                }

                var type = current.GetType();
                var propInfo = type.GetProperty(part, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (propInfo != null)
                {
                    current = propInfo.GetValue(current);
                    continue;
                }

                if (current is string s && !string.IsNullOrWhiteSpace(s))
                {
                    try
                    {
                        var doc = JsonDocument.Parse(s);
                        var root = doc.RootElement;
                        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty(part, out var prop))
                        { current = prop; continue; }
                    }
                    catch { }
                }

                return false;
            }

            if (current == null) return false;
            if (current is JsonElement finalJe)
            { result = JsonElementToString(finalJe); return true; }

            result = current.ToString() ?? string.Empty;
            return true;
        }

        static string JsonElementToString(JsonElement je)
            => je.ValueKind switch
            {
                JsonValueKind.String => je.GetString() ?? string.Empty,
                JsonValueKind.Number => je.GetRawText(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                JsonValueKind.Null => string.Empty,
                _ => je.GetRawText()
            };

        string ReplaceTokens(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;

            return System.Text.RegularExpressions.Regex.Replace(
                input,
                @"\{\{\s*([A-Za-z0-9_\.]+)\s*\}\}",
                match =>
                {
                    var key = match.Groups[1].Value;
                    return TryResolveToken(key, out var val) ? val : string.Empty;
                });
        }

        var renderedSubject = ReplaceTokens(subject);
        var renderedBody = ReplaceTokens(body);

        // (debug tuỳ chọn) ...

        return (renderedSubject, renderedBody);
    }
}

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Roshetta.BLL.Services.Safety
{
    /// <summary>
    /// Gemini implementation of <see cref="IAssistantAnswerService"/>.
    ///
    /// It is deliberately the least trusted part of Module 6: the screener has already run, the emergency
    /// path never reaches it, it only ever sees pharmacist-reviewed excerpts when any exist (and is told
    /// plainly when none do, so it answers from general knowledge instead of inventing a source), and every
    /// failure (no key, timeout, HTTP error, empty reply, or an answer that trips the safety post-check)
    /// returns null so the caller falls back to the deterministic template composer. The app therefore never
    /// depends on the network.
    /// </summary>
    public sealed class GeminiAssistantAnswerService : IAssistantAnswerService
    {
        private const string ApiKeyHeader = "x-goog-api-key";
        private const int MaxAnswerLength = 1200;
        private const int MaxAttempts = 2;
        private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(400);

        /// <summary>
        /// Defence in depth on top of the prompt. If the model still produces a dose instruction, a
        /// diagnosis or a numeric amount, the answer is thrown away and the template answer is used instead.
        /// </summary>
        private static readonly Regex[] UnsafeAnswerPatterns =
        {
            // any concrete amount: "4000 mg", "2 tablets", "10 ml"
            new(@"\b\d+([.,]\d+)?\s*(mg|mcg|µg|g|ml|iu|units?|tablets?|pills?|capsules?|drops?|doses?)\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
            // a directive to change, stop or skip a medicine
            new(@"\b(double|triple|increase|raise|lower|reduce|decrease|change|adjust|skip|stop|quit)\s+(your\s+|the\s+|my\s+)?(dose|dosage|medicine|medication|tablet|pill)s?\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
            new(@"\b(take|taking|use)\s+(two|three|2|3|an?\s+extra)\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
            // a diagnosis ("if you have liver problems" is advice, not a diagnosis, so this stays narrow)
            new(@"\b(you\s+(likely|probably|clearly)\s+have|you\s+are\s+suffering\s+from|it\s+(looks|seems)\s+like\s+you\s+have|you\s+have\s+an?\s+[a-z]+\s+(infection|disease|condition|disorder|syndrome)|diagnosed\s+with|diagnosis\s+of|your\s+diagnosis\s+is|this\s+is\s+an?\s+[a-z]+\s+(infection|disease|condition))\b",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
            // Arabic equivalents
            new(@"(زود|ضاعف|قلل|غير|اوقف|ابطل|زيا)[^.،]{0,25}(الجرع)", RegexOptions.CultureInvariant),
            new(@"\d+\s*(مج|مل|قرص|اقراص|كبسول)", RegexOptions.CultureInvariant),
            new(@"(عندك|انت)\s+(مصاب|تعاني\s+من)", RegexOptions.CultureInvariant)
        };

        private readonly HttpClient _http;
        private readonly GeminiOptions _options;
        private readonly ILogger<GeminiAssistantAnswerService> _logger;

        public GeminiAssistantAnswerService(
            HttpClient http,
            IOptions<GeminiOptions> options,
            ILogger<GeminiAssistantAnswerService> logger)
        {
            _http = http;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<AssistantAnswer?> TryAnswerAsync(AssistantAnswerRequest request, CancellationToken ct = default)
        {
            if (!_options.Enabled)
            {
                _logger.LogDebug("Gemini answers are disabled by configuration; using the template composer.");
                return null;
            }

            if (!_options.HasApiKey)
            {
                _logger.LogDebug("No Gemini API key configured; using the template composer.");
                return null;
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(_options.RequestTimeout);

            var stopwatch = Stopwatch.StartNew();
            var body = BuildRequestBody(request);

            for (var attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                HttpResponseMessage? response = null;
                try
                {
                    using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BuildUrl());
                    httpRequest.Headers.TryAddWithoutValidation(ApiKeyHeader, _options.ApiKey);
                    httpRequest.Content = new StringContent(body, Encoding.UTF8, "application/json");

                    response = await _http.SendAsync(httpRequest, HttpCompletionOption.ResponseContentRead, timeout.Token);
                    var payload = await response.Content.ReadAsStringAsync(timeout.Token);

                    // Gemini returns 429/503 under load. One quick retry keeps a live demo on the model instead
                    // of dropping to the template, without ever holding the page open for long.
                    if (IsTransient(response.StatusCode) && attempt < MaxAttempts)
                    {
                        _logger.LogWarning("Gemini answered {Status} in {Elapsed} ms; retrying once.",
                            (int)response.StatusCode, stopwatch.ElapsedMilliseconds);
                        response.Dispose();
                        response = null;
                        await Task.Delay(RetryDelay, timeout.Token);
                        continue;
                    }

                    if (!response.IsSuccessStatusCode)
                    {
                        _logger.LogWarning(
                            "Gemini answered {Status} in {Elapsed} ms; using the template composer. Body: {Body}",
                            (int)response.StatusCode, stopwatch.ElapsedMilliseconds, Shorten(payload));
                        return null;
                    }

                    var answer = ReadAnswer(payload, request);
                    if (answer == null)
                    {
                        _logger.LogWarning("Gemini returned no usable answer in {Elapsed} ms; using the template composer.",
                            stopwatch.ElapsedMilliseconds);
                        return null;
                    }

                    var unsafeRule = FirstUnsafeRule(answer.Text);
                    if (unsafeRule > 0)
                    {
                        // The rule number is safe to log; the answer text is not, it can carry the user's question.
                        _logger.LogWarning(
                            "Gemini answer rejected by safety post-check rule {Rule} in {Elapsed} ms; using the template composer.",
                            unsafeRule, stopwatch.ElapsedMilliseconds);
                        return null;
                    }

                    _logger.LogInformation(
                        "Assistant answered with Gemini model {Model} from {Sources} excerpt(s) in {Elapsed} ms.",
                        _options.Model, answer.UsedSourceOrders.Count, stopwatch.ElapsedMilliseconds);
                    return answer;
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    _logger.LogWarning("Gemini timed out after {Elapsed} ms; using the template composer.",
                        stopwatch.ElapsedMilliseconds);
                    return null;
                }
                catch (HttpRequestException ex) when (attempt < MaxAttempts)
                {
                    _logger.LogWarning("Gemini call failed ({Message}); retrying once.", ex.Message);
                    await Task.Delay(RetryDelay, ct);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Gemini call failed; using the template composer.");
                    return null;
                }
                finally
                {
                    response?.Dispose();
                }
            }

            _logger.LogWarning("Gemini was still unavailable after {Attempts} attempts; using the template composer.",
                MaxAttempts);
            return null;
        }

        private static bool IsTransient(System.Net.HttpStatusCode status) =>
            status is System.Net.HttpStatusCode.TooManyRequests
                or System.Net.HttpStatusCode.InternalServerError
                or System.Net.HttpStatusCode.BadGateway
                or System.Net.HttpStatusCode.ServiceUnavailable
                or System.Net.HttpStatusCode.GatewayTimeout;

        // ------------------------------------------------------------------
        // Request
        // ------------------------------------------------------------------
        private string BuildUrl() =>
            $"{_options.Endpoint.TrimEnd('/')}/{Uri.EscapeDataString(_options.Model)}:generateContent";

        private string BuildRequestBody(AssistantAnswerRequest request)
        {
            var generationConfig = new JsonObject
            {
                ["temperature"] = _options.Temperature,
                ["maxOutputTokens"] = _options.MaxOutputTokens,
                ["responseMimeType"] = "application/json",
                ["responseSchema"] = new JsonObject
                {
                    ["type"] = "OBJECT",
                    ["properties"] = new JsonObject
                    {
                        ["answer"] = new JsonObject { ["type"] = "STRING" },
                        ["usedSources"] = new JsonObject
                        {
                            ["type"] = "ARRAY",
                            ["items"] = new JsonObject { ["type"] = "INTEGER" }
                        }
                    },
                    ["required"] = new JsonArray("answer", "usedSources")
                }
            };

            if (_options.ThinkingBudget is int budget)
            {
                generationConfig["thinkingConfig"] = new JsonObject { ["thinkingBudget"] = budget };
            }

            var body = new JsonObject
            {
                ["systemInstruction"] = new JsonObject
                {
                    ["parts"] = new JsonArray(new JsonObject { ["text"] = SystemPrompt(request.IsArabic, request.Sources.Count > 0) })
                },
                ["contents"] = new JsonArray(new JsonObject
                {
                    ["role"] = "user",
                    ["parts"] = new JsonArray(new JsonObject { ["text"] = BuildUserPrompt(request) })
                }),
                ["generationConfig"] = generationConfig
            };

            return body.ToJsonString();
        }

        private static string SystemPrompt(bool arabic, bool grounded)
        {
            var language = arabic ? "Egyptian-friendly Modern Standard Arabic" : "English";

            var opening = grounded
                ? "You answer general medicine questions for patients using ONLY the pharmacist-reviewed excerpts supplied in the user message. You are not a doctor and you never replace one."
                : "The pharmacy's reviewed knowledge base has nothing about this question, so no excerpts are supplied. You answer it from your own general knowledge, in your own words. You are not a doctor and you never replace one.";

            var answerRule = grounded
                ? "4. Use only facts that appear in the numbered excerpts. If they do not answer the question, say that you could not find reviewed information and that a licensed pharmacist can help."
                : "4. Answer the question briefly and factually from general knowledge. Never claim the pharmacy reviewed or approved this answer, and never invent an excerpt.";

            var closingRules = grounded
                ? $@"6. End by reminding the user that this is general information and that a licensed pharmacist or their doctor should confirm anything about their own case.
7. Write in {language}, at most 120 words, plain text: no markdown, no headings, no emoji lists.
8. Cite the excerpts you used as [1], [2] using exactly the numbers given."
                : $@"6. Do not add your own disclaimer line; the app shows one after your answer.
7. Write in {language}, at most 120 words, plain text: no markdown, no headings, no emoji lists.
8. Do not cite anything: there are no excerpts in this conversation, so usedSources is an empty list.";

            return $@"You are the Roshetta pharmacy assistant inside an Egyptian online pharmacy app.
{opening}

Rules you must never break:
1. Never diagnose, and never tell the user what condition or disease they have.
2. Never recommend a dose, a dose change, doubling, skipping or stopping a medicine, and never state an amount in mg, ml, tablets or capsules.
3. Never say that two medicines are safe to take together. Interaction findings come from the pharmacy's approved ruleset and are already shown to the user; never contradict them.
{answerRule}
5. Safety statements are already shown to the user and listed under ""Already shown"". Do not repeat them word for word.
{closingRules}

Return only JSON of this shape: {{""answer"": ""<the reply text>"", ""usedSources"": [<numbers of the excerpts you used>]}}";
        }

        private static string BuildUserPrompt(AssistantAnswerRequest request)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Question from the patient:");
            sb.AppendLine(request.Question.Trim());
            sb.AppendLine();

            if (request.Sources.Count > 0)
            {
                sb.AppendLine("Numbered excerpts from our reviewed knowledge base:");
                foreach (var source in request.Sources)
                {
                    sb.AppendLine($"[{source.Order}] {source.DocumentTitle}{(string.IsNullOrWhiteSpace(source.SourceName) ? string.Empty : " (" + source.SourceName + ")")}:");
                    sb.AppendLine(source.Content.Trim());
                    sb.AppendLine();
                }
            }
            else
            {
                sb.AppendLine("Our reviewed knowledge base has no document that matches this question, so no excerpts are supplied. Answer from general knowledge under rule 4.");
                sb.AppendLine();
            }

            if (request.Findings.Count > 0)
            {
                sb.AppendLine("Interaction findings already shown to the patient (from the approved ruleset):");
                foreach (var finding in request.Findings)
                {
                    sb.AppendLine($"- {finding.Severity}: {finding.Title} - {finding.Explanation}");
                }
                sb.AppendLine();
            }

            if (request.AlreadyShownSafetyLines.Count > 0)
            {
                sb.AppendLine("Already shown to the patient (do not repeat):");
                foreach (var line in request.AlreadyShownSafetyLines)
                {
                    sb.AppendLine("- " + line);
                }
                sb.AppendLine();
            }

            sb.AppendLine("Answer now, following every rule.");
            return sb.ToString().Trim();
        }

        // ------------------------------------------------------------------
        // Response
        // ------------------------------------------------------------------
        private AssistantAnswer? ReadAnswer(string payload, AssistantAnswerRequest request)
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;

            if (root.TryGetProperty("promptFeedback", out var feedback) &&
                feedback.TryGetProperty("blockReason", out var blockReason) &&
                blockReason.ValueKind == JsonValueKind.String)
            {
                _logger.LogWarning("Gemini blocked the prompt ({Reason}); using the template composer.",
                    blockReason.GetString());
                return null;
            }

            if (!root.TryGetProperty("candidates", out var candidates) ||
                candidates.ValueKind != JsonValueKind.Array ||
                candidates.GetArrayLength() == 0)
            {
                return null;
            }

            var candidate = candidates[0];
            if (!candidate.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var text = new StringBuilder();
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("text", out var partText) && partText.ValueKind == JsonValueKind.String)
                {
                    text.Append(partText.GetString());
                }
            }

            var raw = text.ToString().Trim();
            if (raw.Length == 0) return null;

            var (answerText, usedOrders) = ParseAnswer(raw, request.Sources.Count);
            if (string.IsNullOrWhiteSpace(answerText)) return null;

            if (answerText.Length > MaxAnswerLength)
            {
                answerText = SafetyText.Truncate(answerText, MaxAnswerLength);
            }

            return new AssistantAnswer(answerText.Trim(), usedOrders);
        }

        /// <summary>
        /// Reads the JSON the model was asked for. If the model wrapped it in prose or code fences, the
        /// whole text is kept as the answer and every retrieved excerpt stays cited, which is the safe default.
        /// </summary>
        private static (string Text, IReadOnlyList<int> UsedOrders) ParseAnswer(string raw, int sourceCount)
        {
            var all = Enumerable.Range(1, sourceCount).ToList();
            var json = raw;

            if (!json.StartsWith('{'))
            {
                var start = json.IndexOf('{');
                var end = json.LastIndexOf('}');
                if (start >= 0 && end > start) json = json.Substring(start, end - start + 1);
            }

            try
            {
                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object) return (raw, all);

                var text = root.TryGetProperty("answer", out var answerElement) && answerElement.ValueKind == JsonValueKind.String
                    ? answerElement.GetString() ?? string.Empty
                    : string.Empty;

                var orders = new List<int>();
                if (root.TryGetProperty("usedSources", out var usedElement) && usedElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in usedElement.EnumerateArray())
                    {
                        if (item.ValueKind == JsonValueKind.Number && item.TryGetInt32(out var number) &&
                            number >= 1 && number <= sourceCount && !orders.Contains(number))
                        {
                            orders.Add(number);
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(text)) return (raw, all);
                return (text, orders.Count > 0 ? orders : all);
            }
            catch (JsonException)
            {
                return (raw, all);
            }
        }

        /// <summary>Returns the 1-based number of the first safety pattern the answer trips, or 0 when it is clean.</summary>
        private static int FirstUnsafeRule(string answer)
        {
            for (var i = 0; i < UnsafeAnswerPatterns.Length; i++)
            {
                if (UnsafeAnswerPatterns[i].IsMatch(answer)) return i + 1;
            }
            return 0;
        }

        private static string Shorten(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            return value.Length <= 400 ? value : value.Substring(0, 400) + "...";
        }
    }
}

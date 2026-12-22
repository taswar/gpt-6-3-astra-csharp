// GPT-6.3 Astra from C#: a side-by-side with 6.2, audio input, and persistent mode.
// Plain HttpClient and System.Text.Json. The only packages read your settings.
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;

// Settings come from .NET user secrets, which live outside the project folder. Environment variables override them.
var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .AddEnvironmentVariables()
    .Build();

var apiKey = config["OPENAI_API_KEY"]
    ?? throw new InvalidOperationException("Set OPENAI_API_KEY. Run: dotnet user-secrets set \"OPENAI_API_KEY\" \"<your-key>\"");
// Any host that serves the same Responses API works: change the base URL, not the code.
var baseUrl = (config["OPENAI_BASE_URL"] ?? "https://api.openai.com/v1").TrimEnd('/');
var oldModel = config["OLD_MODEL"] ?? "gpt-6.2-astra";
var newModel = config["NEW_MODEL"] ?? "gpt-6.3-astra";
var effort = config["EFFORT"] ?? "high";

using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

switch (args.FirstOrDefault() ?? "compare")
{
    case "compare": await CompareAsync(); break;
    case "audio": await AudioAsync(args.ElementAtOrDefault(1) ?? "support-call.wav"); break;
    case "persistent": await PersistentAsync(); break;
    default: Console.WriteLine("Usage: dotnet run -- [compare | audio <file.wav> | persistent]"); break;
}

// ------------------------------------------------------------------ 1. 6.2 against 6.3

async Task CompareAsync()
{
    var tasks = new[]
    {
        new WorkTask("bug-investigation",
            "You are a senior engineer investigating a production bug. Pull both recent error logs and recent commit " +
            "history before concluding a root cause. State your recommended fix, your confidence level, and the next " +
            "action a human reviewer should take.",
            "Users report 'checkout-api' intermittently returns HTTP 500 on order submission since this morning. " +
            "What's going on and what should we do?",
            UseTools: true),
        new WorkTask("pr-triage",
            "You are a C# PR reviewer. Use only the supplied CI evidence. Separate observed facts from hypotheses. " +
            "Suggest one reproducible next test. Do not approve or merge the PR.",
            "PR #418: change to PromoCodeResolver; CI failed: DiscountTests.SinglePromo_WhenExpired expected " +
            "rejection, got success. Other 203 tests passed.",
            UseTools: false)
    };

    var rows = new List<(string Task, string Model, Usage Usage, double Seconds)>();

    foreach (var task in tasks)
    {
        foreach (var model in new[] { oldModel, newModel })
        {
            var timer = Stopwatch.StartNew();
            var (text, usage) = await RunAsync(model, task);
            timer.Stop();

            Console.WriteLine($"###################### {task.Name} / {model} ######################");
            Console.WriteLine(text);
            rows.Add((task.Name, model, usage, timer.Elapsed.TotalSeconds));
        }
    }

    Console.WriteLine();
    Console.WriteLine($"{"task",-18} {"model",-14} {"input",7} {"cached",7} {"output",7} {"reason",7} {"secs",6} {"est. $",9}");
    foreach (var r in rows)
    {
        Console.WriteLine($"{r.Task,-18} {r.Model,-14} {r.Usage.Input,7} {r.Usage.Cached,7} {r.Usage.Output,7} {r.Usage.Reasoning,7} {r.Seconds,6:F1} {r.Usage.Cost(),9:F5}");
    }
}

// Runs one task, answering any tool calls, and adds up the usage of every request it took.
async Task<(string Text, Usage Usage)> RunAsync(string model, WorkTask task)
{
    var total = new Usage();
    string? previousId = null;
    JsonNode input = JsonValue.Create(task.User)!;

    for (var turn = 0; turn < 6; turn++)
    {
        var body = new JsonObject
        {
            ["model"] = model,
            ["instructions"] = task.Instructions,   // not carried over by previous_response_id, so send it every time
            ["input"] = input,
            ["reasoning"] = new JsonObject { ["effort"] = effort }
        };
        if (task.UseTools) body["tools"] = Tools.Definitions();
        if (previousId is not null) body["previous_response_id"] = previousId;

        var response = await PostAsync(body);
        total.Add(response["usage"]);
        previousId = (string?)response["id"];

        var calls = response["output"]!.AsArray()
            .Where(item => (string?)item!["type"] == "function_call")
            .ToList();
        if (calls.Count == 0) return (ReadText(response), total);

        var results = new JsonArray();
        foreach (var call in calls)
        {
            results.Add(new JsonObject
            {
                ["type"] = "function_call_output",
                ["call_id"] = (string)call!["call_id"]!,
                ["output"] = Tools.Run((string)call["name"]!, (string)call["arguments"]!)
            });
        }
        input = results;
    }

    throw new InvalidOperationException($"{model} was still calling tools after six turns.");
}

// ------------------------------------------------------------------ 2. New in 6.3: audio input

async Task AudioAsync(string path)
{
    var audio = Convert.ToBase64String(await File.ReadAllBytesAsync(path));

    var body = new JsonObject
    {
        ["model"] = newModel,
        ["instructions"] = "You triage support calls. Use only what the caller says.",
        ["input"] = new JsonArray(new JsonObject
        {
            ["role"] = "user",
            ["content"] = new JsonArray(
                // Inline audio goes in audio_url as a data URL. For large files, upload once and send file_id instead.
                new JsonObject { ["type"] = "input_audio", ["audio_url"] = $"data:audio/wav;base64,{audio}" },
                new JsonObject { ["type"] = "input_text", ["text"] = "Triage this call." })
        }),
        ["text"] = new JsonObject { ["format"] = CallTriageFormat() }
    };

    var timer = Stopwatch.StartNew();
    var response = await PostAsync(body);
    timer.Stop();

    var usage = new Usage();
    usage.Add(response["usage"]);
    Console.WriteLine(ReadText(response));
    Console.WriteLine($"input={usage.Input} output={usage.Output} reasoning={usage.Reasoning} seconds={timer.Elapsed.TotalSeconds:F1}");
}

static JsonObject CallTriageFormat() => JsonNode.Parse("""
    {
      "type": "json_schema",
      "name": "call_triage",
      "strict": true,
      "schema": {
        "type": "object",
        "additionalProperties": false,
        "required": ["caller", "company", "problem", "team", "urgent", "callback_requested_by"],
        "properties": {
          "caller": { "type": "string" },
          "company": { "type": "string" },
          "problem": { "type": "string" },
          "team": { "type": "string", "enum": ["billing", "engineering", "support"] },
          "urgent": { "type": "boolean" },
          "callback_requested_by": { "type": "string", "description": "Empty if no time was given." }
        }
      }
    }
    """)!.AsObject();

// ------------------------------------------------------------------ 3. New in 6.3: persistent mode (beta)

async Task PersistentAsync()
{
    // This can run for hours and bills for every token it uses. It only runs when you ask for it.
    var body = new JsonObject
    {
        ["model"] = newModel,
        ["background"] = true,
        ["input"] = "Write a test plan that would prove whether a discount pipeline refactor introduced a " +
                    "NullReferenceException when a promo code is expired. List the cases, the expected result of " +
                    "each, and what evidence would change your conclusion.",
        ["tools"] = new JsonArray(new JsonObject { ["type"] = "clock" }),
        // No "effort" here: a fixed effort and persistent reasoning can't be used together.
        ["reasoning"] = new JsonObject
        {
            ["experimental"] = new JsonObject { ["persistent"] = new JsonObject { ["deadline"] = "24h" } }
        }
    };

    var response = await PostAsync(body);
    var id = (string)response["id"]!;
    Console.WriteLine($"Started {id}. Polling every 30 seconds. Ctrl+C stops the waiting, not the run.");

    var giveUp = DateTime.UtcNow.AddMinutes(30);
    while ((string?)response["status"] is "queued" or "in_progress")
    {
        if (DateTime.UtcNow > giveUp)
        {
            Console.WriteLine($"Still running after 30 minutes. Retrieve it later with its id: {id}");
            return;
        }
        await Task.Delay(TimeSpan.FromSeconds(30));
        response = await SendAsync(new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}/responses/{id}"));
    }

    Console.WriteLine($"Status: {response["status"]}");
    if ((string?)response["status"] == "incomplete") Console.WriteLine($"Reason: {response["incomplete_details"]?["reason"]}");
    Console.WriteLine(ReadText(response));
}

// ------------------------------------------------------------------ HTTP and parsing

Task<JsonNode> PostAsync(JsonObject body)
{
    var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/responses")
    {
        Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json")
    };
    return SendAsync(request);
}

async Task<JsonNode> SendAsync(HttpRequestMessage request)
{
    using (request)
    {
        using var response = await http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"{(int)response.StatusCode}: {text}");
        }
        return JsonNode.Parse(text)!;
    }
}

static string ReadText(JsonNode response) => string.Join("\n",
    (response["output"]?.AsArray() ?? [])
        .Where(item => (string?)item!["type"] == "message")
        .SelectMany(item => item!["content"]!.AsArray())
        .Where(part => (string?)part!["type"] == "output_text")
        .Select(part => (string?)part!["text"]));

// ------------------------------------------------------------------ Types go after the top-level code

record WorkTask(string Name, string Instructions, string User, bool UseTools);

/// <summary>Token counts, and an estimate at the short-context list prices (the same for 6.2 and 6.3).</summary>
sealed class Usage
{
    public long Input, Cached, CacheWrite, Output, Reasoning;

    public void Add(JsonNode? usage)
    {
        Input += (long?)usage?["input_tokens"] ?? 0;
        Cached += (long?)usage?["input_tokens_details"]?["cached_tokens"] ?? 0;
        CacheWrite += (long?)usage?["input_tokens_details"]?["cache_write_tokens"] ?? 0;
        Output += (long?)usage?["output_tokens"] ?? 0;                                  // includes reasoning
        Reasoning += (long?)usage?["output_tokens_details"]?["reasoning_tokens"] ?? 0;
    }

    // USD per 1M tokens: input 8, cached input 0.40, 30-minute cache write 10, output 40.
    public decimal Cost() =>
        ((Input - Cached - CacheWrite) * 8.00m + Cached * 0.40m + CacheWrite * 10.00m + Output * 40.00m) / 1_000_000m;
}

/// <summary>Two read-only tools with made-up data, standing in for logs and source control.</summary>
static class Tools
{
    public static JsonArray Definitions() => new(
        Define("get_recent_error_logs", "Gets recent error log entries for a named service."),
        Define("get_recent_commits", "Gets a summary of recent commits merged to a named service's main branch."));

    static JsonObject Define(string name, string description) => new()
    {
        ["type"] = "function",
        ["name"] = name,
        ["description"] = description,
        ["strict"] = true,
        ["parameters"] = new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = new JsonArray("service_name"),
            ["properties"] = new JsonObject { ["service_name"] = new JsonObject { ["type"] = "string" } }
        }
    };

    public static string Run(string name, string argumentsJson)
    {
        var service = (string?)JsonNode.Parse(argumentsJson)?["service_name"];
        if (service != "checkout-api") return "Nothing found for that service.";

        return name == "get_recent_error_logs"
            ? "09:14 NullReferenceException at OrderTotalCalculator.Apply(discount). Occurs on ~8% of requests, only when a promo code is present."
            : "06:40 - 'Refactor discount pipeline to support stacked promo codes' (touches OrderTotalCalculator.cs, PromoCodeResolver.cs).";
    }
}

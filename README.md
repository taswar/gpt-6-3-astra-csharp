# GPT-6.3 Astra for C# Developers

> A runnable .NET 11 console app that calls **GPT-6.3 Astra** through the Responses API with plain `HttpClient` and `System.Text.Json`. It compares 6.3 against 6.2 on two engineering tasks, triages a support call from audio, and starts a persistent-mode run.

![GPT-6.3 Astra for C# Developers](gpt-6-3-astra-csharp-feature-image.png)

[![Build](https://github.com/taswar/gpt-6-3-astra-csharp/actions/workflows/dotnet.yml/badge.svg)](https://github.com/taswar/gpt-6-3-astra-csharp/actions/workflows/dotnet.yml)
![.NET 11](https://img.shields.io/badge/.NET-11-512BD4)
[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen)](CONTRIBUTING.md)

- 📖 Full walkthrough: [GPT-6.3 Astra for C# Developers](https://taswar.zeytinsoft.com/gpt-6-3-astra-csharp-developers-guide/?utm_source=github&utm_medium=readme&utm_campaign=gpt-6-3-astra-csharp&utm_content=walkthrough)
- 🤝 Contributions are welcome: see [CONTRIBUTING.md](CONTRIBUTING.md).
- ⭐ If this sample helps you, star the repo so other .NET developers can find it.
- 🔁 Related: [GPT-6.2 Astra vs Sol C# Sample](https://github.com/taswar/GPT-6.2-Astra-vs-Sol-CSharp-Sample) and [GPT-6.1 Sol C# Demo](https://github.com/taswar/Gpt-6.1-Sol-CSharp-Demo)
- For my free ebook on prompt engineering, see [Prompt Engineering for .NET Developers](https://github.com/taswar/PromptEngineeringForDotNetDevelopers)

It's one `Program.cs` with no SDK or wrapper library. The only NuGet packages read your settings. Each run prints its token usage, so you can see what the work costs before you put it into a pipeline.

## What's inside

| Command | Sample | What it shows |
|---------|--------|---------------|
| `compare` (default) | **6.2 vs 6.3** | Runs a bug investigation (with two read-only tools) and a PR triage (no tools) on both models, then prints a table of tokens, seconds and estimated cost. |
| `audio <file.wav>` | **Audio input** | Sends a call recording as `input_audio` and gets back a strict JSON-schema triage: caller, company, problem, team, urgency and callback time. |
| `persistent` | **Persistent mode (beta)** | Starts a background run with a 24-hour deadline and a `clock` tool, then polls until it finishes. |

The comparison ends with a table like this:

```
task               model          input  cached  output  reason   secs    est. $
bug-investigation  gpt-6.2-astra   ...
bug-investigation  gpt-6.3-astra   ...
```

## Prerequisites

- **.NET 11 SDK**
- An OpenAI API key with access to `gpt-6.2-astra` and `gpt-6.3-astra`

## Run it

**1. Clone the repo and store your key** (user secrets are kept outside the repo):

```bash
git clone https://github.com/taswar/gpt-6-3-astra-csharp.git
cd gpt-6-3-astra-csharp
dotnet user-secrets set "OPENAI_API_KEY" "<your-key>"
```

**2. Run a sample:**

```bash
dotnet run                                  # compare 6.2 and 6.3
dotnet run -- audio support-call.wav        # triage a call from audio
dotnet run -- persistent                    # start a persistent-mode run
```

`support-call.wav` is included, so `audio` works without arguments.

## Settings

Everything is read from user secrets, and environment variables override them.

| Setting | Default | Purpose |
|---------|---------|---------|
| `OPENAI_API_KEY` | none, required | Sent as a bearer token |
| `OPENAI_BASE_URL` | `https://api.openai.com/v1` | Point at any host that serves the same Responses API |
| `OLD_MODEL` | `gpt-6.2-astra` | The baseline in `compare` |
| `NEW_MODEL` | `gpt-6.3-astra` | The model under test, and the one used by `audio` and `persistent` |
| `EFFORT` | `high` | Reasoning effort for `compare` |

## How it works

- **Responses API.** Every call is a `POST {base}/responses`. The tool loop in `RunAsync` answers `function_call` items with `function_call_output` and chains turns with `previous_response_id`.
- **`instructions` are resent every turn,** because `previous_response_id` doesn't carry them over.
- **Audio** goes in as a base64 data URL in `audio_url`. For large files, upload once and send a `file_id` instead.
- **Persistent mode** runs with `background: true` and `reasoning.experimental.persistent`. Don't set `effort` with it: a fixed effort and persistent reasoning can't be used together.
- **Cost estimates** use short-context list prices per 1M tokens: input $8, cached input $0.40, 30-minute cache write $10, output $40. Check them against current pricing.

## Good to know

- **Live calls cost money.** `compare` makes at least four runs at `high` effort, and the bug investigation takes several requests while it uses tools.
- **Persistent mode can run for hours** and bills for every token it uses, so it only runs when you ask for it. Ctrl+C stops the waiting, not the run, and the app gives up polling after 30 minutes and prints the response id so you can retrieve it later.
- **The tools are simulations.** The error logs and commit history are hard-coded in `Program.cs`. Nothing touches a real system.
- **Output varies.** Responses are model-generated and differ between runs. Compare token counts across several runs, not just one.
- **Each request has a 5-minute timeout.**
- **Audio availability varies by host.** A platform can serve this model for text and images and still reject audio with a `400` error. Persistent mode may not be available everywhere either.

## Troubleshooting

| Error | Likely cause | Fix |
|-------|--------------|-----|
| `InvalidOperationException: Set OPENAI_API_KEY` | User secrets are missing | Run the `dotnet user-secrets set` command from inside the project folder |
| `401` | Bad or missing API key | Check the key, or whether an `OPENAI_API_KEY` environment variable is overriding your secret |
| `404` / model not found | No access to the model, or a wrong name | Set `OLD_MODEL` / `NEW_MODEL` to names your account can use |
| `still calling tools after six turns` | A model kept requesting tools | Re-run, or raise the turn limit in `RunAsync` |

## Dependencies

| Package | Version | Purpose |
|---------|---------|---------|
| `Microsoft.Extensions.Configuration.UserSecrets` | 11.0.1 | Local development secrets |
| `Microsoft.Extensions.Configuration.EnvironmentVariables` | 11.0.1 | Environment variable overrides |

## Project layout

```
GPT-6-3-Astra-CSharp-Sample.csproj   Target framework, NuGet references, UserSecretsId
Program.cs                           The three samples, the HTTP helpers, usage and cost reporting
support-call.wav                     Sample recording for the audio command
CONTRIBUTING.md                      How to contribute
.github/workflows/dotnet.yml         Build workflow
LICENSE                              MIT license
```

## License

MIT. See [LICENSE](LICENSE).

If this saved you time, a ⭐ helps other .NET developers find it.

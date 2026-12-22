# Contributing

Thanks for helping improve this sample. It's a small .NET 11 console app that calls GPT-6.3 Astra through the Responses API with plain `HttpClient` and `System.Text.Json`. It has three samples: a 6.2 vs 6.3 comparison, audio input and persistent mode. Contributions that make it clearer, more correct, or more useful to other .NET developers are welcome.

## Ways to contribute

- **Report a bug.** A sample fails, or the README doesn't match what the code does.
- **Fix the docs.** Typos, unclear steps, or a missing troubleshooting case.
- **Improve the sample.** For example, a streaming version of `compare`, or another task in the comparison.
- **Share results.** If you compared 6.2 and 6.3 on your own tasks, an issue with the token counts and timings helps others.

For anything larger than a small fix, open an issue first so we can agree on the approach before you write code.

## Set up

1. Install the [.NET 11 SDK](https://dotnet.microsoft.com/download).
2. Clone the repo and build it:

   ```bash
   git clone https://github.com/taswar/gpt-6-3-astra-csharp.git
   cd gpt-6-3-astra-csharp
   dotnet build
   ```

3. To run it, you need an API key with access to the models. Set it with user secrets, as described in the [README](README.md#run-it):

   ```bash
   dotnet user-secrets set "OPENAI_API_KEY" "<your-key>"
   ```

## Guidelines

- **Never commit secrets.** No keys, base URLs, tokens or screenshots that show them. Settings belong in user secrets or environment variables.
- **Keep the Responses API.** The samples call `/responses`. Don't switch them to Chat Completions.
- **Keep humans in charge.** The bug investigation and PR triage never approve, merge or write anything, and the tools are read-only. Don't add tools that write, merge or send.
- **Keep the tools simulated.** The error logs and commit history are hard-coded. Don't connect a sample to a real system.
- **Keep the usage output.** Every sample prints its token usage, so readers can see the cost. Do the same for any new sample.
- **Keep persistent mode opt-in.** It can run for hours and bills for every token, so it must only run when asked for.
- **Keep it a sample.** The code should stay short and readable in one `Program.cs`. Prefer clarity over abstraction, and add a dependency only when it clearly helps.
- **Match the existing style.** Target `net11.0`, keep nullable reference types on, and follow the layout already in `Program.cs`.
- **Keep the README in sync.** If you add a sample, change settings or change output, update the README in the same pull request, including the "What's inside" and "Settings" tables.
- **One change per pull request.** Small, focused pull requests are easier to review and merge.

## Pull request checklist

- [ ] `dotnet build` succeeds with no new warnings.
- [ ] Any sample you changed runs against your own account, or you explain why you couldn't run it.
- [ ] No secrets, keys or personal data are in the diff.
- [ ] The README reflects any change in samples, settings or output.
- [ ] The pull request description says what changed and why.

The build workflow runs on every pull request and has to pass before a merge.

## Reporting a bug

Open an issue and include:

- Which command failed (`compare`, `audio` or `persistent`) and what you expected.
- The full error message, with any keys and private URLs removed.
- Your .NET SDK version (`dotnet --version`) and operating system.
- The model names you used, and whether the error was a timeout.

## Security issues

Please don't report security problems in a public issue. Use **Security → Report a vulnerability** on the repo to send a private report.

## License

By contributing, you agree that your contributions are licensed under the [MIT License](LICENSE) that covers this project.

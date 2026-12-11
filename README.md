# tomstats

`tomstats` is a macOS command-line app that summarizes up to two CSV files,
asks a local Ollama model a question about them, and writes the answer and
supporting statistics to a PDF. No PDF or CSV NuGet packages are required.

## Requirements

- .NET 10 SDK
- [Ollama](https://ollama.com/) installed and running locally
- A model downloaded into Ollama, for example: `ollama pull llama3.2`

## Download a release

Download the matching ZIP from the [latest GitHub release](https://github.com/jtomrodriguez/tomstats/releases/latest):

- [Download for Apple Silicon Macs](https://github.com/jtomrodriguez/tomstats/releases/download/v1.0.0/tomstats-osx-arm64.zip) (`tomstats-osx-arm64.zip`, M1/M2/M3/M4)
- [Download for Intel Macs](https://github.com/jtomrodriguez/tomstats/releases/download/v1.0.0/tomstats-osx-x64.zip) (`tomstats-osx-x64.zip`)

Unzip the archive, open Terminal in its `tomstats-osx-*` folder, and install
the command for your macOS user:

```sh
sh ./install.sh
```

The installer asks for confirmation, copies tomstats under `~/.local/opt`,
creates the `~/.local/bin/tomstats` command, and adds `~/.local/bin` to your
zsh or bash login path if needed. Open a new Terminal window, then run:

```sh
tomstats --help
```

The downloads are not signed or notarized by Apple, so Gatekeeper may show a
warning. The installer removes quarantine only from the installed tomstats
files after you confirm. Only install downloads from the official GitHub
release. This does not disable Gatekeeper globally. The executable is
self-contained and does not require the .NET SDK; Ollama and a downloaded
model are still required.

## Run

```sh
tomstats --csv sales.csv --csv targets.csv \
  --question "Which regions exceeded their targets?" \
  --output reports/analysis.pdf
```

One CSV is fine. CSVs are optional for general questions:

```sh
tomstats --question "Explain the difference between mean and median."
```

Use `tomstats --help` for all options. `--model` selects an installed
Ollama model. `--ollama-url` changes the server URL; it defaults to
`http://localhost:11434`.

### If tomstats says "Connection refused" on localhost:11434

Ollama must be running before `tomstats` can send it a question. Open the
Ollama app, or start its local server in a separate Terminal window:

```sh
ollama serve
```

Keep that Terminal window open while using tomstats. In another Terminal,
check that Ollama is responding and that the default model is installed:

```sh
ollama list
ollama pull llama3.2
```

Then run the `tomstats` command again. If Ollama is listening on another
address, pass it with `--ollama-url`.

## Build or install from source

Requires the .NET 10 SDK. To build a standalone executable for the current
Intel Mac:

```sh
dotnet publish -c Release -r osx-x64 --self-contained true \
  -o ./artifacts/publish/osx-x64
```

The executable will be `./artifacts/publish/osx-x64/tomstats`.

To install as a .NET global tool instead:

```sh
dotnet pack -c Release --output ./artifacts/packages
dotnet tool install --global --add-source ./artifacts/packages tomstats --version 1.0.0
```

## Publishing GitHub downloads

Pushing a version tag such as `v1.0.0` runs the release workflow. It builds
self-contained Intel and Apple Silicon downloads and attaches their ZIPs to a
GitHub Release.

The app computes row counts, column summaries, basic numeric descriptive
statistics, common category values, and a few sample rows. The question,
summaries, and sample rows are sent to the configured Ollama endpoint; the
full CSV contents are not sent. By default the endpoint is local. The model
answer is generated locally by Ollama, not guaranteed to be statistically
correct, and should be checked for important decisions.

## Your custom statistics

`CustomStatistics.Analyze` in [CustomStatistics.cs](CustomStatistics.cs)
calculates the mean, median, and population standard deviation for each CSV
column containing numeric values. Blank values are ignored; non-numeric,
non-empty values are excluded and reported. The model is instructed to quote
these custom results for statistical questions instead of doing its own
arithmetic. The statistics and the model's explanation are both included in
the PDF.

The method receives the user's question and a list of `CsvDataset` objects.
Each dataset has a `FilePath`, `Headers`, and `Rows` (`string[]` values in
header order). You can extend this method with additional calculations later.

## Ideas for the local model

- Compare columns or groups across two CSVs, after you add custom matching or
  aggregation logic where needed.
- Explain trends and outliers shown in the summaries, while asking it to cite
  the relevant rows or statistics.
- Turn a research question into a list of analysis steps, then use your
  custom method to calculate the requested measures.
- Ask for plain-language interpretations of your custom results, assumptions,
  limitations, and follow-up questions.
- Have it identify missing data or suggest which additional statistics would
  help answer the question.

For dependable numeric answers, calculate exact values in
`CustomStatistics.Analyze` and have the model interpret those values; do not
rely on a language model to do arithmetic from a small sample.

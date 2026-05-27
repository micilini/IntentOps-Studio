<p align="center">
  <img src="images/intentops-studio-logo.png" alt="IntentOps Studio logo" width="140" />
</p>

<h1 align="center">
  IntentOps Studio For Windows (1.0.0)
</h1>

<p align="center">
  A Windows-native offline workspace for turning customer conversations into reviewed intent datasets, local ML.NET intent classifiers, evaluations, recommendations, and business reports.
</p>

<p align="center">
  <a href="https://micilini.com/apps/intentops-studio" target="_blank">
    <img src="images/buttonDownload.png" width="300" alt="Download EternalLoop" />
  </a>
</p>

<p align="center">
  <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white">
  <img alt="WPF" src="https://img.shields.io/badge/WPF-Windows-0078D6?style=for-the-badge&logo=windows&logoColor=white">
  <img alt="Offline" src="https://img.shields.io/badge/Offline-Local%20Analysis-7C48FF?style=for-the-badge">
  <img alt="License" src="https://img.shields.io/badge/License-MIT-green?style=for-the-badge">
</p>

---

> IntentOps Studio is a local Windows desktop application for importing chatbot conversations, reviewing intent samples, building datasets, training local classifiers, evaluating model quality, and generating actionable recommendations without depending on cloud services.

---

# IntentOps Studio

IntentOps Studio helps teams understand what users are asking, where chatbot coverage is weak, and what needs to improve before an assistant, chatbot, support flow, or intent classifier can be trusted in production.

Everything runs locally. Imported conversations, reviewed samples, datasets, trained models, evaluations, recommendations, and reports stay on the user's computer.

<p align="center">
  <img src="images/intentops-welcome.png" alt="IntentOps Studio Welcome Screen" width="800">
</p>

<p align="center">
  <img src="images/intentops-project-home.png" alt="IntentOps Studio Project Screen" width="800">
</p>

<p align="center">
  <img src="images/intentops-reviewed-samples.png" alt="IntentOps Studio Reviewed Samples Screen" width="800">
</p>

<p align="center">
  <img src="images/intentops-train-screen.png" alt="IntentOps Studio Train Model Screen" width="800">
</p>

## Highlights

- Windows-native desktop app built with WPF and .NET 8.
- Offline-first workflow for intent operations and chatbot quality analysis.
- Local project workspaces with optional encrypted project databases.
- Business Profile editor for business context, products, glossary, intents, and routing rules.
- Conversation import flow using structured JSON exports.
- Customer-message sample extraction from imported conversations.
- Human review workflow for confirming, correcting, marking unknown, or discarding samples.
- Dataset builder with minimum examples, maximum samples per intent, weak-intent filtering, and class balancing.
- Dataset export as JSON, JSONL, CSV, and IntentOps dataset package.
- Local ML.NET text classification training.
- Training run history and model family workflow.
- Model export/import using IntentOps model package files.
- Duplicate dataset and duplicate model import protection.
- Evaluation screen with accuracy, Macro F1, Micro F1, LogLoss, confusion matrix, and per-intent metrics.
- Recommendations engine for surfacing weak intents, coverage gaps, and improvement actions.
- Recommendations and gaps export as JSON.
- Reports screen for Import Analysis, Dataset Summary, Model Evaluation, and Recommendations reports.
- Recent reports browser.
- Project backup and restore support.
- SQLCipher-oriented encrypted database workflow for local project data.
- Dark polished WPF interface using MaterialDesignThemes.
- Self-contained Windows release build support.
- Installer-friendly output for tools such as InstallBunker.

## What IntentOps Studio Is For

IntentOps Studio is useful when you need to answer questions like:

- What are customers actually asking?
- Which intents are underrepresented?
- Which intents are confusing the model?
- Which chatbot flows need more examples?
- Which samples should be reviewed before training?
- Which model version performed better?
- Which reports can explain the current state of the assistant?
- What should be improved next?

It is especially useful for:

- chatbot dataset preparation;
- intent classification experiments;
- offline AI workflow demos;
- customer support conversation analysis;
- business-domain intent mapping;
- internal assistant evaluation;
- model-quality documentation;
- portfolio and proof-of-concept AI tooling.

## Screens

IntentOps Studio includes these main screens:

| Screen | Purpose |
|---|---|
| Splash Screen | Starts the application and shows the product identity. |
| Welcome | Creates, opens, restores, and manages local projects. |
| New Project | Creates encrypted or unencrypted local workspaces. |
| Project Dashboard | Shows project progress and step-by-step workflow state. |
| Business Profile | Defines business context, products, glossary, intents, and routing rules. |
| Import Conversations | Imports structured conversation exports into the project. |
| Review Samples | Lets humans confirm, correct, mark unknown, or discard extracted samples. |
| Dataset | Builds, imports, exports, and packages reviewed intent datasets. |
| Training | Trains local intent classifiers and manages model families/runs. |
| Evaluation | Displays model metrics, confusion matrix, and per-intent performance. |
| Recommendations | Shows improvement actions and intent gaps. |
| Reports | Generates business-readable HTML reports. |
| Settings | Stores local app preferences and project-related settings. |

## Workflow Overview

### 1. Create a Project

A project is a local workspace that stores all imported conversations, business profile data, reviewed samples, datasets, trained models, evaluations, recommendations, and reports.

Projects can be created with local database encryption enabled.

```text
New Project
    ├─ Name
    ├─ Description
    ├─ Language
    ├─ Industry
    └─ Optional encrypted local project database
```

### 2. Define the Business Profile

The Business Profile gives IntentOps Studio context about the company, product, domain, vocabulary, expected intents, and routing priorities.

```text
Business Profile
    ├─ Business information
    ├─ Products / services
    ├─ Glossary
    ├─ Intents
    └─ Routing rules
```

This makes intent review and recommendations more meaningful.

### 3. Import Conversations

IntentOps Studio imports structured conversation JSON files.

A conversation export contains:

```text
Source metadata
Business information
Conversation list
Customer messages
Agent messages
Outcomes
Channels
Timestamps
```

The app extracts useful customer messages and prepares them for review.

### 4. Review Samples

The review step is where raw customer messages become reliable training data.

Each sample can be:

| Action | Meaning |
|---|---|
| Confirm | Accept the suggested intent. |
| Correct | Change the intent manually. |
| Unknown | Keep the sample as unresolved or unclear. |
| Discard | Remove noisy or low-value samples from dataset creation. |

This human-in-the-loop step is one of the most important parts of the workflow.

### 5. Build a Dataset

Reviewed samples are turned into a dataset.

The dataset builder supports:

- minimum examples per intent;
- max samples per intent;
- weak-intent filtering;
- class balancing;
- dataset name;
- dataset notes;
- dataset history;
- JSON export;
- JSONL export;
- CSV export;
- dataset package export/import.

Dataset packages are protected against duplicate imports.

### 6. Train a Local Model

IntentOps Studio trains a local intent classifier from the selected dataset.

Training supports:

- brand-new model creation;
- adding a new training run to an existing model family;
- model naming;
- test split configuration;
- deterministic seed;
- max iterations;
- minimum sample rules;
- training notes;
- model history;
- model package export/import.

Model packages are protected against duplicate imports.

### 7. Evaluate the Model

Evaluation shows the quality of the selected model.

Metrics include:

| Metric | Meaning |
|---|---|
| Accuracy | Overall prediction correctness. |
| Macro F1 | Balanced per-intent F1 average. |
| Micro F1 | Global F1 across samples. |
| LogLoss | Prediction confidence/loss signal. |
| Confusion Matrix | Which intents are being confused. |
| Per-intent Metrics | Quality indicators for each intent. |

Small datasets may produce unstable metrics. IntentOps Studio makes that visible so the dataset can be improved.

### 8. Generate Recommendations

Recommendations convert evaluation and dataset signals into practical improvement actions.

IntentOps Studio can surface:

- weak intents;
- low-support intents;
- confusing intents;
- dataset imbalance;
- model-quality warnings;
- next-step suggestions;
- gaps export;
- recommendations export.

A recommendation such as:

```text
Improve intent: Payment Issue
```

means that the intent likely needs more reviewed examples, clearer samples, or better coverage before the model can reliably classify it.

### 9. Generate Reports

Reports produce readable HTML outputs for project documentation.

Current report types include:

| Report | Purpose |
|---|---|
| Import Analysis | Summarizes imported conversations and message structure. |
| Dataset Summary | Summarizes dataset composition and intent distribution. |
| Model Evaluation | Documents model metrics and evaluation status. |
| Recommendations | Summarizes improvement actions and detected gaps. |

Reports are stored locally and can be opened from the recent reports list.

## Data Formats

IntentOps Studio uses structured local files for interchange and backup.

### Business Profile

Business Profile JSON describes:

```text
business
products
glossary
intents
routingRules
```

### Conversation Export

Conversation export JSON describes:

```text
format
version
source
business
conversations
messages
outcome
```

### Dataset

Datasets can be exported as:

| Format | Purpose |
|---|---|
| JSON | Full structured dataset metadata and samples. |
| JSONL | Training-friendly line-based format. |
| CSV | Spreadsheet-friendly dataset view. |
| IntentOps Dataset Package | Portable dataset archive for import/export. |

### Model

Models can be exported as:

| File | Purpose |
|---|---|
| IntentOps Model Package | Portable model archive. |
| Model manifest | Metadata, metrics, dataset id, intents, and model type. |
| Model binary | Local trained model artifact. |

## Local Storage

IntentOps Studio stores project data locally on the user's machine.

Typical stored data includes:

```text
Project metadata
Business profile JSON
Imported conversation database
Reviewed samples
Datasets
Models
Evaluations
Recommendations
Reports
Backups
```

Encrypted projects require the correct project password to open their local database.

IntentOps Studio cannot recover lost project passwords.

## Security and Privacy

IntentOps Studio is designed for local workflows.

- Conversation data stays on the user's machine.
- Training runs locally.
- Evaluation runs locally.
- Recommendations are generated locally.
- Reports are generated locally.
- Project databases can be encrypted.
- No external AI API is required for the main workflow.

Users are responsible for handling imported customer data according to applicable privacy, security, and compliance requirements.

## Architecture Overview

```text
WPF application layer
        │
        ├─ Views
        ├─ ViewModels
        ├─ Dialogs
        ├─ Navigation
        ├─ UI services
        └─ App composition
        │
        ▼
Contracts
        ├─ Models
        ├─ Schemas
        ├─ Options
        └─ Shared abstractions
        │
        ▼
Core
        ├─ Project persistence
        ├─ Business profile handling
        ├─ Conversation import
        ├─ Sample extraction
        ├─ Dataset building
        ├─ Local model training
        ├─ Evaluation
        ├─ Recommendations
        ├─ Reports
        ├─ Packaging
        └─ Backup / restore
```

The project is split into three main assemblies:

| Project | Responsibility |
|---|---|
| `IntentOps.App` | WPF UI, navigation, dialogs, view models, themes, startup, and desktop services. |
| `IntentOps.Contracts` | Shared models, schemas, interfaces, and contracts. |
| `IntentOps.Core` | Import, persistence, dataset, training, evaluation, recommendations, reports, and packaging logic. |

## Built With

- C# / .NET 8
- Windows Presentation Foundation (WPF)
- ML.NET
- SQLite / SQLCipher-oriented local persistence
- CommunityToolkit.Mvvm
- MaterialDesignThemes
- MaterialDesignColors
- Microsoft.Extensions.Hosting
- Microsoft.Extensions.DependencyInjection
- Microsoft.Extensions.Logging
- Microsoft.Xaml.Behaviors.Wpf

## Requirements

For the installed release:

- Windows 10 or Windows 11
- x64 operating system
- Local disk access for project workspaces

For development:

- Windows 10 or Windows 11 x64
- Visual Studio 2022 or newer
- .NET 8 SDK
- .NET desktop development workload

## How to Run Locally

Steps:

1. Clone the repository.
2. Open the solution file in Visual Studio.
3. Restore NuGet packages.
4. Build the solution.
5. Run the WPF application with `F5`.

Command line:

```powershell
dotnet restore .\IntentOps.slnx
dotnet build .\IntentOps.slnx --configuration Debug
dotnet run --project .\IntentOps.App\IntentOps.App.csproj
```

## Testing

Run the automated test suite with:

```powershell
dotnet test .\IntentOps.slnx --configuration Debug
```

Recommended pre-release validation:

```powershell
dotnet restore .\IntentOps.slnx
dotnet build .\IntentOps.slnx -c Release
dotnet test .\IntentOps.Core.Tests\IntentOps.Core.Tests.csproj -c Release
```

Suggested manual smoke test:

1. Create an encrypted project.
2. Close and reopen the app.
3. Unlock the project.
4. Import a Business Profile.
5. Import conversations.
6. Review samples.
7. Build a dataset.
8. Export dataset JSON, JSONL, CSV, and package.
9. Train a local model.
10. Export and re-import the model package.
11. Run Evaluation.
12. Generate Recommendations.
13. Export recommendations and gaps JSON.
14. Generate all reports.
15. Backup and restore the project.

## Release Build

Recommended Windows release publish command:

```powershell
dotnet publish .\IntentOps.App\IntentOps.App.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=false `
  -p:PublishReadyToRun=true `
  -p:PublishTrimmed=false `
  -o .\publish\IntentOps-win-x64
```

Recommended release settings:

| Option | Value |
|---|---|
| Target framework | `net8.0-windows` |
| Runtime | `win-x64` |
| Self-contained | Yes |
| App single file | No |
| ReadyToRun | Yes |
| Trimming | No |
| Native AOT | No |
| Installer single file | Yes, if using an installer packager such as InstallBunker |

The app publish output should remain multi-file for maximum compatibility with WPF, MaterialDesignThemes, ML.NET, SQLite/SQLCipher-related dependencies, and native assets.

The installer itself can still be packaged as a single product file.

## Release Smoke Test

After installing the packaged release on another machine:

1. Open IntentOps Studio.
2. Confirm the splash screen appears.
3. Create a new encrypted project.
4. Close and reopen the application.
5. Unlock the project.
6. Import a Business Profile JSON.
7. Import a Conversation Export JSON.
8. Review and confirm samples.
9. Build a dataset.
10. Train a model.
11. Open Evaluation.
12. Open Recommendations.
13. Generate Reports.
14. Export packages.
15. Confirm the app opens again after restart.

## Project Status

IntentOps Studio 1.0.0 is the first public release focused on the complete local workflow:

```text
Import
Review
Dataset
Train
Evaluate
Recommend
Report
```

This version is designed to prove the full product loop and provide a practical offline workspace for intent operations.

## Roadmap Ideas

Possible future improvements:

- larger dataset management tools;
- dataset merge workflow;
- richer report templates;
- model comparison dashboard;
- batch evaluation;
- active learning suggestions;
- advanced confusion analysis;
- direct chatbot platform integrations;
- additional import adapters;
- improved sample extraction heuristics;
- project templates;
- organization-level workspaces;
- richer visualization for intent drift and coverage gaps.

## Version History

### Version 1.0.0

Initial public release.

Highlights:

- Added local project creation.
- Added optional encrypted local project database workflow.
- Added Business Profile import/export and editor.
- Added structured conversation import.
- Added sample extraction and review workflow.
- Added dataset builder.
- Added dataset export as JSON, JSONL, CSV, and package.
- Added duplicate dataset package protection.
- Added local model training.
- Added model family and training run workflow.
- Added model package export/import.
- Added duplicate model package protection.
- Added evaluation metrics and confusion matrix.
- Added recommendations and gaps.
- Added recommendations/gaps JSON export.
- Added reports generation and recent reports.
- Added project backup and restore.
- Added polished dark WPF interface.
- Added release-ready Windows installer workflow.

## License

IntentOps Studio is released under the MIT License.

See:

```text
LICENSE
```

Third-party libraries remain under their respective licenses.

## Author

Created by **Micilini Roll**.

- Website: https://micilini.com
- GitHub: https://github.com/micilini

---

IntentOps Studio was built to make intent operations practical, local, and understandable.

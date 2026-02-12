# POS Offline

Offline-first POS solution built with .NET MAUI (XAML + C#).

## Projects
- `src/POS.App`: .NET MAUI application shell.
- `src/POS.Domain`: domain entities and business rules.
- `src/POS.Application`: application services and use cases.
- `src/POS.Infrastructure`: SQLite persistence and external adapters.
- `tests/POS.Tests`: unit tests.

## Quick Start
1. Install .NET SDK 10.0.102 or compatible.
2. Install MAUI workload:
   - `dotnet workload install maui`
3. Restore and build:
   - `dotnet restore POS.Offline.sln`
   - `dotnet build POS.Offline.sln`

## QA
- Manual accessibility checklist:
  - `docs/QA/ACCESSIBILITY_CHECKLIST.md`

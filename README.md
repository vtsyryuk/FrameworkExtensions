# .NET FrameworkExtensions

[![CI](https://github.com/vtsyryuk/FrameworkExtensions/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/vtsyryuk/FrameworkExtensions/actions/workflows/ci.yml)

A .NET Framework utility library with asynchronous queues, task schedulers, request tracking, and stream and disposal helpers.

<!-- ci-status:start -->
## CI Status

| Build | Line Coverage | Branch Coverage | Instruction Coverage | Workflow Run |
| --- | ---: | ---: | ---: | --- |
| ✅ Passing | 55.01% | N/A | N/A | [#15](https://github.com/vtsyryuk/FrameworkExtensions/actions/runs/46710106132) |

Last updated from `master` at 2026-12-01 18:03 UTC for commit `c897731`.
<!-- ci-status:end -->

## Project Links

- [CI and coverage artifacts](https://github.com/vtsyryuk/FrameworkExtensions/actions/workflows/ci.yml)
- [SonarCloud project](https://sonarcloud.io/project/overview?id=vtsyryuk_FrameworkExtensions)
- [SonarCloud workflow](https://github.com/vtsyryuk/FrameworkExtensions/actions/workflows/sonarcloud.yml)
- [SonarCloud setup](.github/SONARCLOUD.md)

## Requirements

- Windows with MSBuild, NuGet and the .NET Framework 4.8 Developer Pack.
- .NET 10 SDK and PowerShell 7 to run the CI build script. The script installs the NUnit runner and Microsoft’s coverage collector.

## Build and Test

From the repository root:

```powershell
./.github/scripts/sonar-dotnet.ps1
```

CI uses the installed .NET Framework 4.8 reference pack. The project files retain their original targets.

## Test and Coverage

- Microsoft code coverage XML: `build/coverage.xml`
- NUnit results: `build/test-results.xml`

The CI status table refreshes after each default-branch build. It counts distinct source lines from the test coverage report. Branch and instruction coverage display N/A because this report provides line and block coverage.

## Basic Usage

```csharp
using System.Threading;

using (var queue = new AsyncQueue())
{
    int result = await queue.Enqueue(() => 42);
}
```

See the [NUnit tests](System.FrameworkExtensions.Tests) for more library examples.

## SonarCloud

The Actions workflow builds and tests the solution, collects Microsoft code coverage data, and enforces the quality gate when analysis is enabled. See the [setup guide](.github/SONARCLOUD.md).

## Demo and Cloud E2E

FrameworkExtensions is a library. The NUnit suite exercises the library directly. A hosted demo and cloud E2E would apply if a separate application exposes its behavior over a network.

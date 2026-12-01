param([switch]$Analyze)
$ErrorActionPreference = 'Stop'
function Invoke-Checked([scriptblock]$Command) {
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "Command failed with exit code $LASTEXITCODE" }
}
New-Item -ItemType Directory -Force build | Out-Null
Invoke-Checked { nuget restore System.FrameworkExtensions.sln -NonInteractive -Source https://api.nuget.org/v3/index.json }
Invoke-Checked { nuget install NUnit.Runners -Version 2.6.4 -OutputDirectory build/tools -NonInteractive -Source https://api.nuget.org/v3/index.json }
Invoke-Checked { dotnet tool install --tool-path build/tools/coverage dotnet-coverage --version 18.12.0 }
if ($Analyze) {
    Invoke-Checked { dotnet tool install --global dotnet-sonarscanner --version 12.1.0 }
    # The workflow executes this PowerShell entry point. Import coverage for the C# library and Python updater.
    Invoke-Checked { dotnet sonarscanner begin /k:"$env:SONAR_PROJECT_KEY" /o:"$env:SONAR_ORGANIZATION" /d:sonar.token="$env:SONAR_TOKEN" /d:sonar.host.url="https://sonarcloud.io" /d:sonar.cs.vscoveragexml.reportsPaths="build/coverage.xml" /d:sonar.python.version=3.12 /d:sonar.python.coverage.reportPaths="build/python-coverage.xml" /d:sonar.exclusions="build/**,packages/**,.github/tests/**" /d:sonar.coverage.exclusions=".github/scripts/sonar-dotnet.ps1" /d:sonar.qualitygate.wait=true /d:sonar.qualitygate.timeout=300 }
}
# Use the installed reference pack for CI without changing the library's project files.
Invoke-Checked { msbuild System.FrameworkExtensions.sln /t:Rebuild /p:Configuration=Release /p:TargetFrameworkVersion=v4.8 /p:RestorePackages=false /nodeReuse:false }
$runner = (Resolve-Path 'build/tools/NUnit.Runners.2.6.4/tools/nunit-console-x86.exe').Path
$tests = 'System.FrameworkExtensions.Tests/bin/Release/System.FrameworkExtensions.Tests.dll'
Invoke-Checked {
    & build/tools/coverage/dotnet-coverage.exe collect --settings .github/scripts/coverage.config --output-format xml --output build/coverage.xml -- $runner $tests /noshadow /framework:net-4.0 /xml:build/test-results.xml
}
[xml]$coverageReport = Get-Content 'build/coverage.xml' -Raw
if (-not $coverageReport.SelectSingleNode('//range')) {
    throw 'The coverage collector did not report any library source ranges.'
}
if ($Analyze) {
    Invoke-Checked { dotnet sonarscanner end /d:sonar.token="$env:SONAR_TOKEN" }
}

<#
.SYNOPSIS
    Line coverage of the core (D135): runs the unit tests and the integration tests with coverage, then prints the
    line coverage of the core domain files and of the core application handlers.

.DESCRIPTION
    Core domain files: Domain/Common (totals, money, documents, status machine), Domain/{Stock,Purchasing,Sales,Payments}
    and Domain/Settings/Settings.cs (numbering). Core handlers: Application/{Purchasing,Stock,Sales,Payments,Partners}.
    A line counts as covered when either run hits it (unit + integration merged).

    The integration run needs the test database (MD_IT_DATABASE, a *_test database, see docs/tests/CORE_TESTS.md) and
    takes more than 10 minutes through the SSH tunnel. -UnitOnly skips it (domain figure only).

.EXAMPLE
    powershell -File backend/tools/coverage/core-coverage.ps1
    powershell -File backend/tools/coverage/core-coverage.ps1 -UnitOnly
    powershell -File backend/tools/coverage/core-coverage.ps1 -ArtifactsPath C:\build\md   # build output on another drive
#>
param(
    [switch] $UnitOnly,
    [switch] $NoRun,
    [string] $ArtifactsPath
)

$ErrorActionPreference = 'Stop'
$backend = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$results = Join-Path $backend 'TestResults\coverage'
New-Item -ItemType Directory -Force -Path $results | Out-Null

function Invoke-Coverage([string] $project, [string] $file) {
    # Build options (--artifacts-path) before the test platform options, or they are passed on to MSBuild as-is.
    $arguments = @('test', '--project', (Join-Path $backend $project))
    if ($ArtifactsPath) { $arguments += @('--artifacts-path', $ArtifactsPath) }
    $arguments += @('--coverage', '--coverage-output-format', 'cobertura', '--coverage-output', $file, '--results-directory', $results)
    Write-Host "dotnet $($arguments -join ' ')"
    & dotnet @arguments | Select-String -Pattern 'total:|failed:|succeeded:|skipped:|error' | ForEach-Object { Write-Host $_.Line }
    if ($LASTEXITCODE -ne 0) { Write-Warning "$project finished with exit code $LASTEXITCODE (coverage still read)" }
}

if (-not $NoRun) {
    Invoke-Coverage 'tests\MedicalDentaire.UnitTests' 'unit.cobertura.xml'
    if (-not $UnitOnly) { Invoke-Coverage 'tests\MedicalDentaire.IntegrationTests' 'integration.cobertura.xml' }
}

# file (relative to src) → line number → hit (merged over the reports)
function Read-Lines([string[]] $reports) {
    $files = @{}
    foreach ($report in $reports) {
        if (-not (Test-Path $report)) { continue }
        [xml] $xml = Get-Content -Raw -Path $report
        foreach ($class in $xml.SelectNodes('//class')) {
            $name = ($class.filename -replace '\\', '/')
            $index = $name.IndexOf('/src/')
            if ($index -lt 0) { continue }
            $relative = $name.Substring($index + 5)
            if (-not $files.ContainsKey($relative)) { $files[$relative] = @{} }
            $lines = $files[$relative]
            foreach ($line in $class.SelectNodes('lines/line')) {
                $hit = [int] $line.hits -gt 0
                $lines[$line.number] = $lines[$line.number] -or $hit
            }
        }
    }
    return $files
}

function Show-Coverage([string] $title, $files, [scriptblock] $isCore) {
    $covered = 0; $total = 0
    Write-Host ''
    Write-Host $title
    foreach ($key in ($files.Keys | Where-Object { & $isCore $_ } | Sort-Object)) {
        $lines = $files[$key]
        $c = @($lines.Values | Where-Object { $_ }).Count
        $t = $lines.Count
        $covered += $c; $total += $t
        Write-Host ('  {0,-70} {1,5}/{2,5} {3,6:N1} %' -f $key, $c, $t, $(if ($t) { 100 * $c / $t } else { 100 }))
    }
    if ($total -gt 0) { Write-Host ('  TOTAL {0}/{1} = {2:N1} %' -f $covered, $total, (100 * $covered / $total)) }
    else { Write-Host '  (no data)' }
}

$domainCore = {
    param($f)
    $f -match '^MedicalDentaire\.Domain/(Stock|Purchasing|Sales|Payments)/' -or
    $f -match '^MedicalDentaire\.Domain/Common/(DocumentTotals|Documents|Money|IStatusMachine)\.cs$' -or
    $f -eq 'MedicalDentaire.Domain/Settings/Settings.cs'
}
$handlersCore = { param($f) $f -match '^MedicalDentaire\.Application/(Purchasing|Stock|Sales|Payments|Partners)/' }

$unit = Join-Path $results 'unit.cobertura.xml'
$integration = Join-Path $results 'integration.cobertura.xml'
Show-Coverage 'Core domain - unit tests' (Read-Lines @($unit)) $domainCore
if (-not $UnitOnly) {
    $merged = Read-Lines @($unit, $integration)
    Show-Coverage 'Core domain - unit + integration' $merged $domainCore
    Show-Coverage 'Core handlers (Application) - unit + integration' $merged $handlersCore
}

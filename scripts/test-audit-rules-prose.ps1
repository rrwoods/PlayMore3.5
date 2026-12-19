<#
.SYNOPSIS
    Automated fixture tests for scripts/audit-rules-prose.ps1.
#>
$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$auditScript = Join-Path $scriptDir "audit-rules-prose.ps1"

function New-TempRepo {
    $tempRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("playmore35-prose-test-" + [System.Guid]::NewGuid().ToString("N"))
    $rulesDir = Join-Path $tempRoot "docs/rules"
    New-Item -ItemType Directory -Path $rulesDir -Force | Out-Null
    return $tempRoot
}

function Invoke-Audit {
    param([string]$RepoRoot)
    $output = & powershell -NoProfile -ExecutionPolicy Bypass -File $auditScript -RepoRoot $RepoRoot 2>&1
    $code = $LASTEXITCODE
    return @{
        ExitCode = $code
        Output   = ($output | Out-String)
    }
}

$passed = 0
$failed = 0

function Assert-True {
    param([bool]$Condition, [string]$Message)
    if ($Condition) {
        $script:passed++
    } else {
        $script:failed++
        Write-Host "FAIL: $Message" -ForegroundColor Red
    }
}

# Test 1: Detects multi-sentence non-bullet prose file and ignores clean structured file; exits 0
$repo1 = New-TempRepo
try {
    $cleanPath = Join-Path $repo1 "docs/rules/clean.md"
    $prosePath = Join-Path $repo1 "docs/rules/prose.md"

    [System.IO.File]::WriteAllText($cleanPath, @"
# Fireball

- **School**: Evocation [Fire] (PHB, p. 231).
- **Damage**: 1d6/level (max 10d6), Reflex half.
"@)

    [System.IO.File]::WriteAllText($prosePath, @"
# Narrative Spell

A glowing streak flashes from your pointing finger to a point you choose within range. It blossoms with a low roar into an explosion of flame that deals fire damage to all creatures in the area.
"@)

    $res = Invoke-Audit -RepoRoot $repo1
    Assert-True ($res.ExitCode -eq 0) "Test 1: Expected exit code 0, got $($res.ExitCode)"
    Assert-True ($res.Output -match "prose\.md") "Test 1: Expected prose.md in output. Output:`n$($res.Output)"
    Assert-True ($res.Output -notmatch "clean\.md") "Test 1: Did not expect clean.md in output. Output:`n$($res.Output)"
} finally {
    if (Test-Path $repo1) { Remove-Item -Path $repo1 -Recurse -Force }
}

# Test 2: Ranks candidate files by multi-sentence prose block count descending
$repo2 = New-TempRepo
try {
    $lowPath = Join-Path $repo2 "docs/rules/low.md"
    $highPath = Join-Path $repo2 "docs/rules/high.md"

    [System.IO.File]::WriteAllText($lowPath, @"
# Low Prose

First sentence here. Second sentence here.
"@)

    [System.IO.File]::WriteAllText($highPath, @"
# High Prose

Block one sentence one. Block one sentence two.

Block two sentence one. Block two sentence two.

Block three sentence one. Block three sentence two.
"@)

    $res = Invoke-Audit -RepoRoot $repo2
    Assert-True ($res.ExitCode -eq 0) "Test 2: Expected exit code 0, got $($res.ExitCode)"
    $highIdx = $res.Output.IndexOf("high.md")
    $lowIdx = $res.Output.IndexOf("low.md")
    Assert-True ($highIdx -ge 0 -and $lowIdx -ge 0) "Test 2: Expected both high.md and low.md in output. Output:`n$($res.Output)"
    Assert-True ($highIdx -lt $lowIdx) "Test 2: Expected high.md before low.md in ranked output. Output:`n$($res.Output)"
} finally {
    if (Test-Path $repo2) { Remove-Item -Path $repo2 -Recurse -Force }
}

# Test 3: Ignores fenced code blocks, headings, tables, and structured bullets with multiple sentences
$repo3 = New-TempRepo
try {
    $structuredPath = Join-Path $repo3 "docs/rules/structured.md"

    [System.IO.File]::WriteAllText($structuredPath, @"
# Heading one. Heading two.

- Bullet sentence one. Bullet sentence two (PHB, p. 123).
* Asterisk bullet one. Asterisk bullet two.
1. Numbered item one. Numbered item two.

| Column A | Column B |
| --- | --- |
| Cell sentence one. Cell sentence two. | Another cell. With two sentences. |

``````markdown
Code block sentence one. Code block sentence two.
More prose inside a fence. Still ignored.
``````

Single-sentence summary with citation (PHB, p. 231).
"@)

    $res = Invoke-Audit -RepoRoot $repo3
    Assert-True ($res.ExitCode -eq 0) "Test 3: Expected exit code 0, got $($res.ExitCode)"
    Assert-True ($res.Output -notmatch "structured\.md") "Test 3: Did not expect structured.md to be flagged. Output:`n$($res.Output)"
} finally {
    if (Test-Path $repo3) { Remove-Item -Path $repo3 -Recurse -Force }
}

if ($failed -gt 0) {
    Write-Host "$failed assertion(s) failed, $passed passed." -ForegroundColor Red
    exit 1
}

Write-Host "All $passed assertion(s) passed." -ForegroundColor Green
exit 0

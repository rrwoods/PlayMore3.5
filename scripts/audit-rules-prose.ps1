<#
.SYNOPSIS
    Non-gating structural prose pre-filter for docs/rules/.
    Scans markdown files under docs/rules/, ignores fenced code blocks, headings,
    tables, and structured bullet/metadata lines, and outputs a ranked triage
    list of files containing multi-sentence non-bullet prose blocks.
#>
[CmdletBinding()]
param(
    [string]$RepoRoot = ""
)

$ErrorActionPreference = "Stop"
if ([string]::IsNullOrWhiteSpace($RepoRoot)) {
    $scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
    $RepoRoot = (Resolve-Path (Join-Path $scriptDir "..")).Path
}
$rulesRoot = Join-Path $RepoRoot "docs/rules"
if (-not (Test-Path $rulesRoot)) {
    Write-Error "docs/rules not found at $rulesRoot"
    exit 1
}

$abbrevRegex = [regex]::new('(?i)\b(?:p|pp|vs|etc|fig|ch|sec|vol|no|approx|e\.g|i\.e)\.', [System.Text.RegularExpressions.RegexOptions]::Compiled)
$sentenceEndRegex = [regex]::new('[.!?](?=["'')\]]*(?:\s|$))', [System.Text.RegularExpressions.RegexOptions]::Compiled)

function Get-SentenceCount {
    param([string]$Paragraph)
    $cleaned = $abbrevRegex.Replace($Paragraph, '')
    return $sentenceEndRegex.Matches($cleaned).Count
}

function Get-ProseBlockStats {
    param([string[]]$Lines)

    $proseBlocks = 0
    $totalSentences = 0
    $buffer = [System.Collections.Generic.List[string]]::new()
    $inFence = $false

    $flushBuffer = {
        if ($buffer.Count -gt 0) {
            $paragraph = ($buffer -join ' ').Trim()
            $buffer.Clear()
            if (-not [string]::IsNullOrWhiteSpace($paragraph)) {
                $sentences = Get-SentenceCount -Paragraph $paragraph
                if ($sentences -ge 2) {
                    $proseBlocks++
                    $totalSentences += $sentences
                }
            }
        }
    }

    foreach ($line in $Lines) {
        if ($line -match '^\s*```') {
            . $flushBuffer
            $inFence = -not $inFence
            continue
        }
        if ($inFence) {
            continue
        }

        if ([string]::IsNullOrWhiteSpace($line)) {
            . $flushBuffer
            continue
        }

        # Ignore headings, tables, horizontal rules, and structured bullet/list lines
        if ($line -match '^\s*#{1,6}(?:\s|$)' -or
            $line -match '^\s*\|' -or
            $line -match '^\s*[-*+]\s+' -or
            $line -match '^\s*\d+[.)]\s+' -or
            $line -match '^\s*(?:---+|\*\*\*+|___+)\s*$') {
            . $flushBuffer
            continue
        }

        $buffer.Add($line.Trim())
    }

    . $flushBuffer

    return [PSCustomObject]@{
        ProseBlocks    = $proseBlocks
        TotalSentences = $totalSentences
    }
}

$mdFiles = Get-ChildItem -Path $rulesRoot -Recurse -Filter "*.md" -File
$candidates = [System.Collections.Generic.List[PSCustomObject]]::new()

foreach ($file in $mdFiles) {
    $lines = [System.IO.File]::ReadAllLines($file.FullName)
    $stats = Get-ProseBlockStats -Lines $lines
    if ($stats.ProseBlocks -gt 0) {
        $rel = $file.FullName.Substring($RepoRoot.Length).TrimStart('\', '/').Replace('\', '/')
        $candidates.Add([PSCustomObject]@{
            RelativePath   = $rel
            ProseBlocks    = $stats.ProseBlocks
            TotalSentences = $stats.TotalSentences
        })
    }
}

if ($candidates.Count -eq 0) {
    Write-Host "No multi-sentence non-bullet prose blocks found across $($mdFiles.Count) markdown file(s)." -ForegroundColor Green
    exit 0
}

$ranked = $candidates | Sort-Object -Property @(
    @{ Expression = "ProseBlocks"; Descending = $true },
    @{ Expression = "TotalSentences"; Descending = $true },
    @{ Expression = "RelativePath"; Descending = $false }
)

Write-Host "Prose triage queue: $($ranked.Count) candidate file(s) out of $($mdFiles.Count) scanned (non-gating):" -ForegroundColor Yellow
foreach ($item in $ranked) {
    Write-Host ("  [{0} block(s), {1} sentence(s)] {2}" -f $item.ProseBlocks, $item.TotalSentences, $item.RelativePath)
}

exit 0

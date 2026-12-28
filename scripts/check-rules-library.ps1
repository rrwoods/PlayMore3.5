<#
.SYNOPSIS
    Validates structural and formatting invariants for docs/rules/.
    Run when files under docs/rules/ or PlayMore35/Resources/*.json are modified.
#>
[CmdletBinding()]
param(
    [string]$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
)

$ErrorActionPreference = "Stop"
$rulesRoot = Join-Path $RepoRoot "docs/rules"
if (-not (Test-Path $rulesRoot)) {
    Write-Error "docs/rules not found at $rulesRoot"
    exit 1
}

$failures = [System.Collections.Generic.List[string]]::new()
$mdFiles = Get-ChildItem -Path $rulesRoot -Recurse -Filter "*.md" -File

# 1. Line cap (<= 300 lines, except spells-fox-fur.md <= 350)
foreach ($file in $mdFiles) {
    $lines = [System.IO.File]::ReadAllLines($file.FullName)
    $cap = if ($file.Name -eq "spells-fox-fur.md") { 350 } else { 300 }
    if ($lines.Length -gt $cap) {
        $rel = $file.FullName.Substring($RepoRoot.Length + 1)
        $failures.Add("Line cap exceeded ($($lines.Length) > $cap): $rel")
    }
}

# 2. Content root must not contain loose .md files
$contentRoot = Join-Path $rulesRoot "content"
if (Test-Path $contentRoot) {
    foreach ($loose in Get-ChildItem -Path $contentRoot -Filter "*.md" -File) {
        $failures.Add("Loose markdown file in docs/rules/content/: $($loose.Name)")
    }
}

# 3. Mechanics must not have numbered split files (-1.md, -2.md, ...)
$mechanicsRoot = Join-Path $rulesRoot "mechanics"
if (Test-Path $mechanicsRoot) {
    foreach ($file in Get-ChildItem -Path $mechanicsRoot -Recurse -Filter "*.md" -File) {
        if ($file.BaseName -match '-\d+$') {
            $rel = $file.FullName.Substring($RepoRoot.Length + 1)
            $failures.Add("Numbered split file in mechanics/: $rel")
        }
    }
}

# 4. Per-file content checks: BOM/mojibake, soft hyphens/ligatures, checklist syntax, empty headings, relative links, unescaped brackets
$utf8Strict = [System.Text.UTF8Encoding]::new($false, $true)
$linkRegex = [regex]'\[[^\]]*\]\(([^)]+)\)'
$bracketStripRegex = [regex]'(`[^`]*`|\[[^\]]*\]\([^)]*\)|\[[^\]]*\]\[[^\]]*\])'

foreach ($file in $mdFiles) {
    $rel = $file.FullName.Substring($RepoRoot.Length + 1)
    $bytes = [System.IO.File]::ReadAllBytes($file.FullName)

    if ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) {
        $failures.Add("UTF-8 BOM detected: $rel")
    }

    try {
        $text = $utf8Strict.GetString($bytes)
    } catch {
        $failures.Add("Invalid UTF-8 encoding: $rel")
        continue
    }

    if ($text.IndexOf([char]0x00AD) -ge 0) {
        $failures.Add("Stray soft hyphen (U+00AD): $rel")
    }
    if ($text -match '[\uFB00-\uFB06]') {
        $failures.Add("Corrupted Unicode ligature (U+FB00..U+FB06): $rel")
    }
    if ($text -match 'Ã[\u0080-\u00BF]|â€™|â€œ|â€\x9D|â€”|â€“') {
        $failures.Add("Suspected UTF-8 mojibake: $rel")
    }

    $lines = $text -split "`r?`n"
    $inFence = $false
    for ($i = 0; $i -lt $lines.Length; $i++) {
        $line = $lines[$i]
        if ($line -match '^\s*```') {
            $inFence = -not $inFence
            continue
        }
        if ($inFence) { continue }

        if ($line -match '^\s*-\s+\[\s*[xX ]?\s*\]') {
            $failures.Add("Checklist syntax (- [ ]) at ${rel}:$($i + 1)")
        }

        if ($line -match '^###\s+(.+)$') {
            $j = $i + 1
            while ($j -lt $lines.Length -and [string]::IsNullOrWhiteSpace($lines[$j])) { $j++ }
            if ($j -ge $lines.Length -or $lines[$j].Trim() -match '^#{1,3}\s') {
                $failures.Add("Empty ### section heading at ${rel}:$($i + 1)")
            }
        }

        foreach ($m in $linkRegex.Matches($line)) {
            $target = $m.Groups[1].Value.Trim()
            if ($target -match '^(https?://|mailto:|#)') { continue }
            $pathPart = ($target -split '#')[0]
            if ([string]::IsNullOrWhiteSpace($pathPart)) { continue }
            $resolved = Join-Path $file.DirectoryName $pathPart
            if (-not (Test-Path $resolved)) {
                $failures.Add("Broken relative link '$target' at ${rel}:$($i + 1)")
            }
        }

        $stripped = $bracketStripRegex.Replace($line, '')
        if ($stripped -match '(?<!\\)[\[\]]') {
            $failures.Add("Unescaped literal bracket at ${rel}:$($i + 1)")
        }

        if ($line -match '^(\s*)-\s+\*\*Rules (Dysfunction|Oversight)\*\*(.*)$') {
            $remIndent = $Matches[1].Length
            $remKind = $Matches[2]
            $remRest = $Matches[3]
            $tagPattern = if ($remKind -eq 'Oversight') { '^\s*\(`oversight:[a-z0-9-]+`\):' } else { '^\s*\(`(?:dysfunction:)?[a-z0-9-]+`\):' }
            if ($remRest -notmatch $tagPattern) {
                $failures.Add("Invalid Rules $remKind tag syntax at ${rel}:$($i + 1)")
            }

            $paired = $false
            for ($j = $i + 1; $j -lt $lines.Length; $j++) {
                $nextLine = $lines[$j]
                if ($nextLine -match '^#{1,6}\s') { break }
                if ($nextLine -match '^(\s*)-\s+') {
                    $nextIndent = $Matches[1].Length
                    if ($nextIndent -lt $remIndent) { break }
                    if ($nextIndent -eq $remIndent) {
                        if ($nextLine -match '^\s*-\s+\*\*(Human-Approved Correction|Table Ruling Options)\*\*:') {
                            $paired = $true
                        }
                        break
                    }
                }
            }
            if (-not $paired) {
                $failures.Add("Unpaired Rules $remKind at ${rel}:$($i + 1) (expected - **Human-Approved Correction**:)")
            }
        }
    }
}

# 5. Substitution-level schema invariants (docs/rules/content/substitution-levels/*.md)
$subLevelsRoot = Join-Path $rulesRoot "content/substitution-levels"
if (Test-Path $subLevelsRoot) {
    $sourcePattern = '^- \*\*Source\*\*:\s+\*[^*]+\*(?:\s+\([^)]+\))?,\s+(?:p\.\s+\d+|pp\.\s+\d+(?:[–\-]\d+|,\s*\d+))\s*$'
    foreach ($file in Get-ChildItem -Path $subLevelsRoot -Filter "*.md" -File) {
        $rel = $file.FullName.Substring($RepoRoot.Length + 1)
        $lines = [System.IO.File]::ReadAllLines($file.FullName)
        $hasSource = $false
        $hasClass = $false
        $hasFeaturesHeading = $false
        foreach ($line in $lines) {
            if ($line -match $sourcePattern) { $hasSource = $true }
            if ($line -match '^- \*\*Class\*\*:\s+\S+') { $hasClass = $true }
            if ($line -match '^## Substitution Features\s*$') { $hasFeaturesHeading = $true }
        }
        if (-not $hasSource) {
            $failures.Add("Missing or malformed '- **Source**: *<Book>*, p(p). <Page>' in substitution level: $rel")
        }
        if (-not $hasClass) {
            $failures.Add("Missing '- **Class**: <Base class>' in substitution level: $rel")
        }
        if (-not $hasFeaturesHeading) {
            $failures.Add("Missing '## Substitution Features' heading in substitution level: $rel")
        }
    }
}

# 6. Class-modification entry schema invariants (ACFs, CFVs, Class Variants)
$classModSpecs = @(
    @{
        Dir = "content/alternative-class-features"
        Label = "alternative class feature"
        Fields = @(
            @{ Name = "- **Source**:"; Pattern = '^- \*\*Source\*\*:\s+\S+' },
            @{ Name = "- **Class**:"; Pattern = '^- \*\*Class\*\*:\s+\S+' },
            @{ Name = "- **Replaces**:"; Pattern = '^- \*\*Replaces\*\*:\s+\S+' },
            @{ Name = "- **Benefit**:"; Pattern = '^- \*\*Benefit\*\*:' }
        )
    },
    @{
        Dir = "content/class-feature-variants"
        Label = "class feature variant"
        Fields = @(
            @{ Name = "- **Source**:"; Pattern = '^- \*\*Source\*\*:\s+\S+' },
            @{ Name = "- **Class**:"; Pattern = '^- \*\*Class\*\*:\s+\S+' },
            @{ Name = "- **Replaces**:"; Pattern = '^- \*\*Replaces\*\*:\s+\S+' },
            @{ Name = "- **Counts As**:"; Pattern = '^- \*\*Counts As\*\*:\s+\S+' },
            @{ Name = "- **Benefit**:"; Pattern = '^- \*\*Benefit\*\*:' }
        )
    },
    @{
        Dir = "content/class-variants"
        Label = "class variant"
        Fields = @(
            @{ Name = "- **Source**:"; Pattern = '^- \*\*Source\*\*:\s+\S+' },
            @{ Name = "- **Base Class**:"; Pattern = '^- \*\*Base Class\*\*:\s+\S+' }
        )
    }
)

foreach ($spec in $classModSpecs) {
    $specRoot = Join-Path $rulesRoot $spec.Dir
    if (-not (Test-Path $specRoot)) { continue }
    foreach ($file in Get-ChildItem -Path $specRoot -Filter "*.md" -File) {
        $rel = $file.FullName.Substring($RepoRoot.Length + 1)
        $lines = [System.IO.File]::ReadAllLines($file.FullName)
        $currentHeading = $null
        $foundFields = @{}

        for ($i = 0; $i -lt $lines.Length; $i++) {
            $line = $lines[$i]
            if ($line -match '^###\s+(.+)$') {
                if ($null -ne $currentHeading) {
                    foreach ($field in $spec.Fields) {
                        if (-not $foundFields[$field.Name]) {
                            $failures.Add("Missing '$($field.Name)' in $($spec.Label) '$currentHeading': $rel")
                        }
                    }
                }
                $currentHeading = $Matches[1].Trim()
                $foundFields = @{}
                continue
            }
            if ($null -ne $currentHeading) {
                foreach ($field in $spec.Fields) {
                    if ($line -match $field.Pattern) {
                        $foundFields[$field.Name] = $true
                    }
                }
            }
        }
        if ($null -ne $currentHeading) {
            foreach ($field in $spec.Fields) {
                if (-not $foundFields[$field.Name]) {
                    $failures.Add("Missing '$($field.Name)' in $($spec.Label) '$currentHeading': $rel")
                }
            }
        }
    }
}

if ($failures.Count -gt 0) {
    Write-Host "Rules library check failed with $($failures.Count) issue(s):" -ForegroundColor Red
    foreach ($f in $failures) {
        Write-Host "  - $f" -ForegroundColor Red
    }
    exit 1
}

Write-Host "Rules library check passed ($($mdFiles.Count) markdown files verified)." -ForegroundColor Green
exit 0

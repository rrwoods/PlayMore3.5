---
name: fetch-sourcebook
description: Locate a D&D 3.5e sourcebook on archive.org (preferring OCR'd Text PDFs) and download it into the reference books library.
disable-model-invocation: true
---

# Fetch Sourcebook

Locate a D&D 3.5e sourcebook on `archive.org` and download it into `C:\Users\rickr\Documents\D&D notes\resources\books\<Book Name>.pdf`, preferring unrestricted OCR'd PDFs (*Text PDF* / *PDF with text*) and falling back to image-only PDFs if needed.

## Preconditions

- **Dedicated Python Environment**: Run the bundled helper script with `C:\Users\rickr\Envs\dnd_pdf\Scripts\python.exe`.
- **Sandbox Bypass**: Execute `run_command` with `BypassSandbox: true` so the script can access `archive.org` over HTTPS, run `dnd_pdf`, and write to `C:\Users\rickr\Documents\D&D notes\resources\books\`.

## Workflow

### 1. Check for Existing File

Determine the canonical book title (e.g., `Complete Warrior`) and target path:
`C:\Users\rickr\Documents\D&D notes\resources\books\<Book Name>.pdf`

If the target file already exists, stop and ask the user whether to overwrite it or cancel. Only pass `--overwrite` after explicit user confirmation.

### 2. Search, Download, and Verify

Run the bundled script:

```powershell
& "C:\Users\rickr\Envs\dnd_pdf\Scripts\python.exe" .agents/skills/fetch-sourcebook/scripts/fetch_archive_book.py "<Book Name>"
```

Optional flags:
- `--identifier <id>`: Skip search and inspect/download a specific `archive.org` item identifier.
- `--dry-run`: Search, score candidates, and print the selected item/file without downloading.
- `--overwrite`: Replace an existing `<Book Name>.pdf` (use only after user confirmation).

What the script does automatically:
1. Queries `archive.org/advancedsearch.php` for matching `texts` items, excluding `inlibrary` / borrow-only items.
2. Inspects `archive.org/metadata/<identifier>` for top candidates, skipping `access-restricted-item` items and private files.
3. Selects the best unrestricted PDF: prefers `Text PDF` (*PDF with text* derivative) or items with OCR metadata, falling back to the top unrestricted image-only PDF if no OCR'd copy is available.
4. Downloads the file to `C:\Users\rickr\Documents\D&D notes\resources\books\<Book Name>.pdf`.
5. Verifies the PDF with `pymupdf` (`dnd_pdf`) by sampling interior pages for extractable text.

### 3. Handle Gaps or Blocks

- If the script finds no matching item, use `search_web` on `archive.org` to locate the exact identifier and re-run with `--identifier <id>`.
- If `archive.org` returns a CAPTCHA, anti-bot gate, or only borrow-only (`access-restricted-item`) copies exist, stop and report the block to the user.

### 4. Report Result

Report:
- Saved file path (`C:\Users\rickr\Documents\D&D notes\resources\books\<Book Name>.pdf`)
- `archive.org` identifier and details URL
- Selected file format (e.g., `Text PDF` vs. original `PDF`) and size
- `pymupdf` verification result: total page count and whether a usable text layer was detected (or if it is an image-only scan)

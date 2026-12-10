"""Search archive.org for a D&D 3.5e sourcebook PDF, download it, and verify its text layer."""

from __future__ import annotations

import argparse
import json
import os
import re
import sys
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path
from typing import Any

import pymupdf

DEFAULT_DEST_DIR = Path(r"C:\Users\rickr\Documents\D&D notes\resources\books")
USER_AGENT = "PlayMore35-SourcebookFetcher/1.0 (https://archive.org/developers/)"
SEARCH_URL = "https://archive.org/advancedsearch.php"
METADATA_URL = "https://archive.org/metadata/{identifier}"
DOWNLOAD_URL = "https://archive.org/download/{identifier}/{filename}"

PREFERRED_COLLECTIONS = {
    "role-playing-gamebooks",
    "folkscanomy_games",
    "folkscanomy",
}


def http_get_json(url: str, timeout: int = 30) -> dict[str, Any]:
    req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))


def normalize_tokens(text: str) -> set[str]:
    return set(re.findall(r"[a-z0-9]+", text.lower()))


def search_candidates(title: str, rows: int = 12) -> list[dict[str, Any]]:
    queries = [
        f'title:("{title}") AND mediatype:texts AND -collection:inlibrary',
        f'("{title}") AND (3.5 OR dnd OR "d&d" OR dungeons) AND mediatype:texts AND -collection:inlibrary',
        f'("{title}") AND mediatype:texts AND -collection:inlibrary',
    ]
    seen: set[str] = set()
    results: list[dict[str, Any]] = []

    for q in queries:
        params = urllib.parse.urlencode(
            {
                "q": q,
                "fl[]": ["identifier", "title", "collection", "downloads", "subject"],
                "rows": rows,
                "page": 1,
                "output": "json",
            },
            doseq=True,
        )
        data = http_get_json(f"{SEARCH_URL}?{params}")
        docs = data.get("response", {}).get("docs", [])
        for doc in docs:
            ident = doc.get("identifier")
            if ident and ident not in seen:
                seen.add(ident)
                results.append(doc)
        if len(results) >= rows:
            break

    return results[:rows]


def pick_best_pdf(meta: dict[str, Any], target_title: str) -> tuple[int, dict[str, Any]] | None:
    item_meta = meta.get("metadata", {})
    if str(item_meta.get("access-restricted-item", "")).lower() == "true":
        return None

    collections = item_meta.get("collection", [])
    if isinstance(collections, str):
        collections = [collections]
    if "inlibrary" in collections or "printdisabled" in collections:
        # Lending items generally do not offer unrestricted PDFs.
        pass

    files = meta.get("files", [])
    pdfs = [
        f
        for f in files
        if str(f.get("name", "")).lower().endswith(".pdf")
        and str(f.get("private", "")).lower() != "true"
    ]
    if not pdfs:
        return None

    target_tokens = normalize_tokens(target_title)
    item_title = str(item_meta.get("title", ""))
    item_tokens = normalize_tokens(item_title)
    has_ocr_meta = bool(item_meta.get("ocr") or item_meta.get("ocr_detected_lang"))

    # Item-level relevance score
    item_score = 0
    if target_tokens and target_tokens.issubset(item_tokens):
        item_score += 40
    else:
        overlap = len(target_tokens & item_tokens)
        item_score += overlap * 8

    # Prefer exact/short title matches over huge compilation bundles
    extra_tokens = len(item_tokens - target_tokens)
    item_score -= min(extra_tokens * 2, 20)

    if any(c in PREFERRED_COLLECTIONS for c in collections):
        item_score += 15

    subject_text = " ".join(
        item_meta.get("subject", [])
        if isinstance(item_meta.get("subject"), list)
        else [str(item_meta.get("subject", ""))]
    ).lower()
    if any(k in subject_text or k in item_title.lower() for k in ("3.5", "dnd", "d&d", "dungeons")):
        item_score += 10

    best_file: dict[str, Any] | None = None
    best_file_score = -10**9

    for f in pdfs:
        fmt = str(f.get("format", "")).lower()
        name = str(f.get("name", "")).lower()
        source = str(f.get("source", "")).lower()

        f_score = 0
        if fmt == "text pdf" or name.endswith("_text.pdf"):
            f_score += 100
        elif "image container pdf" in fmt:
            f_score += 10
        elif fmt == "pdf" or source == "original":
            f_score += 50 if has_ocr_meta else 25

        if f_score > best_file_score:
            best_file_score = f_score
            best_file = f

    if best_file is None:
        return None

    return item_score + best_file_score, best_file


def download_file(url: str, dest_path: Path) -> int:
    dest_path.parent.mkdir(parents=True, exist_ok=True)
    tmp_path = dest_path.with_suffix(".pdf.part")
    req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
    total_bytes = 0
    with urllib.request.urlopen(req, timeout=120) as resp, open(tmp_path, "wb") as out:
        while True:
            chunk = resp.read(1024 * 256)
            if not chunk:
                break
            out.write(chunk)
            total_bytes += len(chunk)
    os.replace(tmp_path, dest_path)
    return total_bytes


def verify_pdf_text_layer(pdf_path: Path) -> dict[str, Any]:
    doc = pymupdf.open(pdf_path)
    try:
        page_count = len(doc)
        if page_count == 0:
            return {"page_count": 0, "sampled_pages": 0, "pages_with_text": 0, "has_text_layer": False}

        sample_count = min(10, page_count)
        start = max(0, int(page_count * 0.1))
        end = max(start + 1, int(page_count * 0.85))
        step = max(1, (end - start) // sample_count)
        indices = list(range(start, min(page_count, end), step))[:sample_count]
        if not indices:
            indices = [0]

        pages_with_text = 0
        for idx in indices:
            text = doc[idx].get_text().strip()
            if len(text) >= 40:
                pages_with_text += 1

        return {
            "page_count": page_count,
            "sampled_pages": len(indices),
            "pages_with_text": pages_with_text,
            "has_text_layer": pages_with_text > 0,
        }
    finally:
        doc.close()


def main() -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")

    parser = argparse.ArgumentParser(description="Fetch a D&D 3.5e sourcebook PDF from archive.org.")
    parser.add_argument("title", help='Canonical sourcebook title (e.g. "Complete Warrior")')
    parser.add_argument("--dest-dir", type=Path, default=DEFAULT_DEST_DIR, help="Destination directory")
    parser.add_argument("--identifier", help="Specific archive.org item identifier to inspect/download")
    parser.add_argument("--overwrite", action="store_true", help="Overwrite destination file if it exists")
    parser.add_argument("--dry-run", action="store_true", help="Find and print best candidate without downloading")
    args = parser.parse_args()

    dest_path = args.dest_dir / f"{args.title}.pdf"
    if dest_path.exists() and not args.overwrite and not args.dry_run:
        print(f"EXISTS: Target file already exists: {dest_path}")
        print("Re-run with --overwrite after confirming with the user.")
        return 2

    if args.identifier:
        candidate_ids = [args.identifier]
    else:
        docs = search_candidates(args.title)
        if not docs:
            print(f"NOT_FOUND: No archive.org candidates found for '{args.title}'.")
            return 1
        candidate_ids = [d["identifier"] for d in docs if d.get("identifier")]

    best_choice: tuple[int, str, dict[str, Any], dict[str, Any]] | None = None
    for ident in candidate_ids[:8]:
        try:
            meta = http_get_json(METADATA_URL.format(identifier=urllib.parse.quote(ident)))
        except urllib.error.HTTPError as exc:
            print(f"WARN: Metadata fetch failed for {ident}: HTTP {exc.code}", file=sys.stderr)
            continue
        except urllib.error.URLError as exc:
            print(f"WARN: Metadata fetch failed for {ident}: {exc.reason}", file=sys.stderr)
            continue

        picked = pick_best_pdf(meta, args.title)
        if picked is None:
            continue
        score, file_entry = picked
        if best_choice is None or score > best_choice[0]:
            best_choice = (score, ident, meta, file_entry)

    if best_choice is None:
        print(f"NO_UNRESTRICTED_PDF: No unrestricted downloadable PDF found for '{args.title}'.")
        return 1

    score, ident, meta, file_entry = best_choice
    filename = str(file_entry["name"])
    file_format = str(file_entry.get("format", "unknown"))
    details_url = f"https://archive.org/details/{ident}"
    dl_url = DOWNLOAD_URL.format(identifier=urllib.parse.quote(ident), filename=urllib.parse.quote(filename))

    print(f"SELECTED_IDENTIFIER: {ident}")
    print(f"DETAILS_URL: {details_url}")
    print(f"SELECTED_FILE: {filename}")
    print(f"SELECTED_FORMAT: {file_format}")
    print(f"DOWNLOAD_URL: {dl_url}")
    print(f"DESTINATION: {dest_path}")

    if args.dry_run:
        print("DRY_RUN: Skipping download.")
        return 0

    try:
        byte_count = download_file(dl_url, dest_path)
    except urllib.error.HTTPError as exc:
        print(f"ERROR: Download failed with HTTP {exc.code}: {exc.reason}", file=sys.stderr)
        return 1

    verification = verify_pdf_text_layer(dest_path)
    size_mb = byte_count / (1024 * 1024)
    print(f"DOWNLOADED_BYTES: {byte_count} ({size_mb:.2f} MB)")
    print(f"PAGE_COUNT: {verification['page_count']}")
    print(
        f"TEXT_LAYER: {'USABLE' if verification['has_text_layer'] else 'IMAGE_ONLY'} "
        f"({verification['pages_with_text']}/{verification['sampled_pages']} sampled pages had text)"
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

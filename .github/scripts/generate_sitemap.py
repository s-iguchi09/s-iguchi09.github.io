#!/usr/bin/env python3
"""
Generate sitemap.xml for s-iguchi09.github.io.

This script scans all HTML pages and Markdown pages in the repository,
builds a multilingual sitemap with hreflang annotations
for English and Japanese pages, and writes sitemap.xml.

URL structure:
  - Base URL: loaded from _config.yml (url), fallback to DEFAULT_BASE_URL
  - English pages: <base-url>/<path>
  - Japanese pages: <base-url>/ja/<path>
  - index.html  → trailing-slash URL  (e.g. / or /ja/)
"""

import os
import re
import sys
import glob
import html
import datetime
import subprocess
import tempfile
import xml.etree.ElementTree as ET
from typing import Optional
from xml.sax.saxutils import escape as xml_escape

REPO_ROOT = os.path.join(os.path.dirname(__file__), "..", "..")
NOW_UTC = datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
DEFAULT_BASE_URL = "https://s-iguchi09.github.io"


def load_base_url() -> str:
    """Load site URL from _config.yml, falling back to DEFAULT_BASE_URL."""
    config_path = os.path.join(REPO_ROOT, "_config.yml")
    try:
        with open(config_path, encoding="utf-8", errors="replace") as fh:
            content = fh.read()
    except OSError:
        return DEFAULT_BASE_URL

    match = re.search(r'^\s*url:\s*["\']?([^"\n\']+)', content, re.MULTILINE)
    if not match:
        return DEFAULT_BASE_URL

    return match.group(1).strip().rstrip("/") or DEFAULT_BASE_URL


def load_config_excludes() -> set:
    """Return the top-level names listed under `exclude:` in _config.yml.

    Jekyll never publishes those paths, so any HTML found under them would be
    written into the sitemap as a URL that answers 404. Search engines report a
    sitemap full of 404 URLs as an error, so the scan has to honour the same
    exclusion list the site build uses.
    """
    config_path = os.path.join(REPO_ROOT, "_config.yml")
    try:
        with open(config_path, encoding="utf-8", errors="replace") as fh:
            lines = fh.read().splitlines()
    except OSError:
        return set()

    names = set()
    in_exclude = False
    for line in lines:
        if re.match(r"^exclude:\s*(#.*)?$", line):
            in_exclude = True
            continue
        if not in_exclude:
            continue
        # A quoted entry may contain spaces ('- "draft pages"'), so the quoted
        # forms are matched whole; only an unquoted value ends at whitespace.
        item = re.match(r"""^\s+-\s*(?:"([^"]*)"|'([^']*)'|([^"'#\s]+))""", line)
        if item:
            value = next(group for group in item.groups() if group is not None)
            if value:
                # Only the leading path segment matters (e.g. "docs/rules" -> "docs")
                names.add(value.strip("/").split("/")[0])
            continue
        # Blank lines and comments are skipped wherever they sit; an indented
        # comment belongs to the block and must not be read as its end.
        if line.strip() == "" or line.strip().startswith("#"):
            continue
        # A non-indented line ends the exclude block
        in_exclude = False
    return names


BASE_URL = load_base_url()

# Directories to exclude from scanning.
# The list from _config.yml (docs, tools, ...) is merged in so that HTML under
# directories the site build drops never reaches the sitemap.
EXCLUDE_DIRS = {"_includes", "_layouts", "_site", ".github", ".git"} | load_config_excludes()

# Pages whose front matter sets `noindex: true` are excluded from the sitemap.
# So are pages that only redirect (`redirect_to:`, _layouts/redirect.html):
# they point their canonical at the target, which is listed on its own.
# This mirrors the condition in _includes/head.html, which emits
# <meta name="robots" content="noindex"> for the same pages; listing them here
# would send search engines a contradictory signal.
#
# Until 2026-08-29 this matched a hard-coded path fragment
# ("wpf-standard-control-demo/") instead. That coupled the sitemap to one
# directory and had to be kept in sync with head.html by hand. Reading the front
# matter keeps the two in step on their own.
# Front matter is scanned rather than parsed as YAML: the workflow installs a
# bare Python via actions/setup-python, so PyYAML is not available and pulling it
# in for one boolean is not worth the dependency. The pattern is therefore pinned
# to what head.html actually reads:
#
#   - the key must sit at column 0, so a nested `seo:\n  noindex: true` does not
#     match; Liquid's `page.noindex` only sees top-level keys
#   - the value matches what Jekyll's YAML parser resolves to boolean true.
#     Psych compares case-insensitively against yes/true/on, so `tRuE` and `oN`
#     are booleans too; Liquid then compares them equal to true:
#       BOOLEAN_TRUE = /^(yes|true|on)$/i
#     (ruby/psych, lib/psych/scalar_scanner.rb). Matching the spec's enumeration
#     of fixed capitalisations instead would miss those spellings.
#   - a trailing `# comment` is allowed, but only with whitespace in front of the
#     `#`; YAML starts a comment only after a space, so `true#x` is the string
#     "true#x" and must not count
#   - the colon needs at least one space after it, because `noindex:true` is a
#     plain scalar in YAML rather than a mapping, and Liquid then sees nothing
#   - a quoted "true" is a string, not a boolean, so it is left out on purpose
NOINDEX_FRONT_MATTER_RE = re.compile(
    r"^noindex[ \t]*:[ \t]+(?i:true|yes|on)"
    r"(?:[ \t]+#.*|[ \t]*)$"
)

# Pages that only forward to another URL (_layouts/redirect.html) set a
# top-level `redirect_to:`. They are left out of the sitemap too: listing a URL
# that immediately moves elsewhere would advertise a page that is not the
# canonical one. Any non-empty value counts, because the layout only needs a
# path to forward to.
REDIRECT_FRONT_MATTER_RE = re.compile(r"^redirect_to[ \t]*:[ \t]+\S")


def is_excluded_from_sitemap(rel_path: str) -> bool:
    """Return True if the page must not appear in the sitemap.

    That is a noindex page or a page that only redirects (`redirect_to:`).
    For noindex, only a top-level boolean true counts, matching
    `page.noindex == true` in _includes/head.html. A quoted `"true"` or
    `"false"` is a YAML string, which neither side treats as noindex.
    """
    path = os.path.join(REPO_ROOT, rel_path)
    try:
        # utf-8-sig so a byte order mark does not hide the opening delimiter.
        with open(path, encoding="utf-8-sig") as handle:
            # Front matter has to start on the first line, or there is none.
            if handle.readline().strip() != "---":
                return False
            for line in handle:
                if line.strip() == "---":
                    return False
                if NOINDEX_FRONT_MATTER_RE.match(line) or REDIRECT_FRONT_MATTER_RE.match(line):
                    return True
    except OSError:
        # An unreadable page is left in the sitemap rather than silently dropped.
        return False
    return False


def is_pair_excluded_from_sitemap(*rel_paths: Optional[str]) -> bool:
    """Return True when any side of an English/Japanese pair is excluded.

    The two languages are emitted together, so a noindex or redirect page on
    either side has to drop both. Otherwise the sitemap would advertise a page
    that head.html tells search engines to leave out, or one that only redirects.
    """
    return any(path and is_excluded_from_sitemap(path) for path in rel_paths)

# Priority rules (matched in order, first match wins)
PRIORITY_RULES = [
    # index pages
    (lambda p: p in ("index.html", "ja/index.html"), "1.0", "weekly"),
    # top-level app pages
    (lambda p: p.startswith("apps/") and p.count("/") == 1, "0.9", "weekly"),
    (lambda p: p.startswith("ja/apps/") and p.count("/") == 2, "0.9", "weekly"),
    # article pages
    (lambda p: p.startswith("articles/"), "0.8", "monthly"),
    (lambda p: p.startswith("ja/articles/"), "0.8", "monthly"),
    # about
    (lambda p: os.path.basename(p) == "about.html", "0.8", "monthly"),
    # contact
    (lambda p: os.path.basename(p) == "contact.html", "0.5", "monthly"),
    # privacy
    (lambda p: os.path.basename(p) == "privacy.html", "0.3", "monthly"),
    # app detail pages (default)
    (lambda p: True, "0.6", "monthly"),
]


def get_priority_and_freq(rel_path: str):
    for rule, priority, freq in PRIORITY_RULES:
        if rule(rel_path):
            return priority, freq
    return "0.5", "monthly"


def to_utc_w3c(stamp: str) -> str:
    """Convert an RFC 3339 timestamp with any offset to UTC "YYYY-MM-DDThh:mm:ssZ".

    Every <lastmod> is written in this one fixed form so that two values can be
    compared as plain strings. submit-indexnow.mjs relies on that when it checks
    whether the published sitemap has caught up with the one just pushed.
    """
    moment = datetime.datetime.fromisoformat(stamp).astimezone(datetime.timezone.utc)
    return moment.strftime("%Y-%m-%dT%H:%M:%SZ")


def get_git_lastmod(rel_path: str) -> str:
    """Return the last-modified time of a file from git history for <lastmod>.

    Until 2026-09-23 this returned only the date. Two changes to the same page on
    one day then produced the same <lastmod>, and the IndexNow submission, which
    looks for changed <lastmod> values, silently skipped the second one. The
    sitemap protocol accepts a full W3C Datetime, so the time is kept.

    Falls back to NOW_UTC if the file has no git history.
    """
    stamp = get_git_lastmod_iso(rel_path)
    return to_utc_w3c(stamp) if stamp else NOW_UTC


def get_git_lastmod_iso(rel_path: str) -> Optional[str]:
    """Return a file's last-modified timestamp from git history as RFC 3339.

    The offset is the committer's own, so get_git_lastmod() normalizes it to UTC
    for the sitemap. Atom's <updated> takes this value as it is.
    """
    try:
        result = subprocess.run(
            ["git", "log", "--format=%cI", "-1", "--", rel_path],
            cwd=REPO_ROOT,
            capture_output=True,
            text=True,
            check=True,
        )
        stamp = result.stdout.strip()
        if stamp:
            return stamp
    except subprocess.CalledProcessError:
        pass
    return None


def generate_lastmod_data() -> str:
    """Build _data/lastmod.yml, mapping each article slug to its git mtime.

    Atom's <updated> means "when this entry last changed", which is not the
    front matter `date`: that is the publication date and does not move when an
    article is rewritten. Reusing `date` for <updated> would leave the feed
    asserting that nothing has changed, defeating the reason the feed exists —
    telling Google that articles updated after the last crawl are new.

    The only record of real modification dates is git history, and Liquid cannot
    read it: jekyll-last-modified-at is not on the GitHub Pages plugin
    whitelist, so `page.last_modified_at` is always nil there. The timestamps
    are therefore written out here, from the same git history the sitemap
    already reads, and picked up by feed.xml / ja/feed.xml as site.data.lastmod.
    """
    lines = [
        "# このファイルは .github/scripts/generate_sitemap.py が生成する。手で編集しない。",
        "# 各記事の最終更新日時(git のコミット日時、RFC 3339)。feed.xml が <updated> に使う。",
    ]
    for collection in ("articles_en", "articles_ja"):
        entries = []
        collection_dir = os.path.join(REPO_ROOT, f"_{collection}")
        if os.path.isdir(collection_dir):
            for md_file in sorted(glob.glob(os.path.join(collection_dir, "*.md"))):
                slug = os.path.splitext(os.path.basename(md_file))[0]
                # The slug is interpolated into a double-quoted YAML scalar, so a
                # quote or a backslash in a filename would corrupt the output.
                if not re.fullmatch(r"[A-Za-z0-9._-]+", slug):
                    print(
                        f"warning: skipping slug with unexpected characters: {slug}",
                        file=sys.stderr,
                    )
                    continue
                stamp = get_git_lastmod_iso(f"_{collection}/{slug}.md")
                if stamp:
                    entries.append(f'  "{slug}": "{stamp}"')
        if entries:
            lines.append(f"{collection}:")
            lines.extend(entries)
        else:
            # A bare "collection:" with nothing under it parses as null rather
            # than as an empty map, and site.data.lastmod.articles_en[slug]
            # would then fail instead of returning nil.
            lines.append(f"{collection}: {{}}")
    return "\n".join(lines) + "\n"


def image_element(url: str) -> str:
    """Build one <image:image> entry, XML-escaping the URL.

    An image URL can legitimately contain '&' (query strings, for example),
    which must not be written into the sitemap verbatim.
    """
    return f"    <image:image><image:loc>{xml_escape(url)}</image:loc></image:image>"


def extract_images_from_file(abs_path: str) -> list:
    """Return a list of absolute image URLs found in an HTML or Markdown file.

    Looks for HTML <img src="..."> tags in every file type, and additionally for
    ![...](src) syntax in Markdown files. Articles wrap figures in
    <figure class="article-figure"><img ...></figure> so that a caption can be
    attached, so Markdown files must be scanned for both notations.
    Only site-relative paths (starting with a single /) are included; a
    protocol-relative "//host/..." reference points at another host, so
    prefixing it with BASE_URL would produce a bogus URL.
    """
    if not os.path.isfile(abs_path):
        return []
    try:
        with open(abs_path, encoding="utf-8", errors="replace") as fh:
            content = fh.read()
    except OSError:
        return []

    def is_site_relative(src: str) -> bool:
        return src.startswith("/") and not src.startswith("//")

    images = []
    if abs_path.endswith(".md"):
        # Markdown image syntax: ![alt](path), including the ![alt](<path> "title") form.
        # Destinations can carry HTML entities too, so decode before matching and
        # let image_element() re-escape for XML on output.
        for src in re.findall(r'!\[[^\]]*\]\(([^)]+)\)', content):
            src = src.strip()
            if not src:  # e.g. "![alt]( )"
                continue
            if src.startswith("<"):
                # Angle-bracketed destination: everything up to the closing '>'
                src = src[1:].split(">", 1)[0]
            else:
                src = src.split()[0]  # strip optional title (e.g. "url title")
            src = html.unescape(src)
            if is_site_relative(src):
                images.append(BASE_URL + src)
    # HTML <img src="..."> (also handles single quotes).
    # The attribute value is HTML-escaped in the source, so "&amp;" must be decoded
    # back to "&" here; image_element() re-escapes it for XML on output.
    for src in re.findall(r'<img\s[^>]*\bsrc=["\']([^"\']+)["\']', content, re.IGNORECASE):
        src = html.unescape(src)
        if is_site_relative(src):
            images.append(BASE_URL + src)
    # Deduplicate while preserving order
    seen = set()
    unique = []
    for url in images:
        if url not in seen:
            seen.add(url)
            unique.append(url)
    return unique


PERMALINK_FRONT_MATTER_RE = re.compile(
    r"""^permalink[ \t]*:[ \t]+(?:"([^"]*)"|'([^']*)'|([^\s#]+))"""
)


def read_front_matter_permalink(rel_path: str) -> Optional[str]:
    """Return the top-level `permalink:` of a page's front matter, or None.

    Front matter is scanned line by line for the same reason as
    is_excluded_from_sitemap(): PyYAML is not available in the workflow.
    """
    path = os.path.join(REPO_ROOT, rel_path)
    try:
        with open(path, encoding="utf-8-sig") as handle:
            if handle.readline().strip() != "---":
                return None
            for line in handle:
                if line.strip() == "---":
                    return None
                match = PERMALINK_FRONT_MATTER_RE.match(line)
                if match:
                    return next(g for g in match.groups() if g is not None)
    except OSError:
        return None
    return None


def has_front_matter(rel_path: str) -> bool:
    """Return True if the file starts with a front matter delimiter.

    Jekyll renders a Markdown file into a page only when it has front matter;
    without it the .md file is copied as it is and never becomes an HTML page.
    """
    try:
        with open(os.path.join(REPO_ROOT, rel_path), encoding="utf-8-sig") as handle:
            return handle.readline().strip() == "---"
    except OSError:
        return False


def output_path(rel_path: str) -> str:
    """Return the path Jekyll writes a page to, relative to the site root.

    A Markdown page (apps/foo/bar.md) is published as apps/foo/bar.html unless
    its front matter sets a permalink. The HTML pages that were rewritten in
    Markdown set permalink to that same .html path, so their URLs did not move.
    """
    rel_path = rel_path.replace("\\", "/")
    permalink = read_front_matter_permalink(rel_path)
    if permalink:
        stripped = permalink.lstrip("/")
        return stripped + "index.html" if stripped.endswith("/") or not stripped else stripped
    if rel_path.endswith(".md"):
        return rel_path[: -len(".md")] + ".html"
    return rel_path


def rel_path_to_url(rel_path: str) -> str:
    """Convert a relative source file path to the public URL."""
    # index.html files → directory-style URL
    parts = output_path(rel_path).split("/")
    if parts[-1] == "index.html":
        dir_part = "/".join(parts[:-1])
        return f"{BASE_URL}/{dir_part}/" if dir_part else f"{BASE_URL}/"
    return f"{BASE_URL}/{'/'.join(parts)}"


def collect_english_paths() -> list:
    """Return sorted list of English page source paths relative to REPO_ROOT.

    Both .html pages and Markdown pages (.md with front matter) are collected.
    Directories starting with "_" are skipped for Markdown: they hold
    collections (_articles_en, ...) handled separately, and data or layouts
    that are never published as pages. Directories starting with "." (such as
    .claude, whose SKILL.md files carry front matter) are never published by
    Jekyll either; glob already leaves them out, and the check below keeps it
    that way if include_hidden is ever turned on.
    """
    paths = []
    sources = glob.glob(os.path.join(REPO_ROOT, "**", "*.html"), recursive=True)
    sources += glob.glob(os.path.join(REPO_ROOT, "**", "*.md"), recursive=True)
    for source_file in sources:
        rel = os.path.relpath(source_file, REPO_ROOT).replace("\\", "/")
        # Skip files inside excluded directories
        top_dir = rel.split("/")[0]
        if top_dir in EXCLUDE_DIRS:
            continue
        if rel.endswith(".md") and (top_dir.startswith(("_", ".")) or not has_front_matter(rel)):
            continue
        # Skip Japanese pages (handled separately via pairing)
        if rel.startswith("ja/"):
            continue
        # Skip noindex and redirect pages, on either side of the en/ja pair
        if is_pair_excluded_from_sitemap(rel, find_ja_counterpart(rel)):
            continue
        paths.append(rel)
    return sorted(paths)


def find_ja_counterpart(en_path: str) -> Optional[str]:
    """Return the Japanese counterpart source path if it exists, else None.

    The two languages are converted to Markdown one page at a time, so the
    counterpart of apps/x.md may still be ja/apps/x.html and vice versa.
    Both extensions are tried. A Markdown candidate counts only when it has
    front matter, the same condition collect_english_paths() applies: without
    it Jekyll copies the .md file as it is and publishes no HTML page, so the
    sitemap would advertise a Japanese URL that answers 404.
    """
    stem, ext = os.path.splitext(en_path)
    for candidate_ext in (ext, ".md" if ext == ".html" else ".html"):
        ja_path = "ja/" + stem + candidate_ext
        if not os.path.exists(os.path.join(REPO_ROOT, ja_path)):
            continue
        if candidate_ext == ".md" and not has_front_matter(ja_path):
            continue
        return ja_path
    return None


def collect_article_en_paths() -> list:
    """Return sorted list of English article slugs from _articles_en/*.md."""
    slugs = []
    collection_dir = os.path.join(REPO_ROOT, "_articles_en")
    if os.path.isdir(collection_dir):
        for md_file in glob.glob(os.path.join(collection_dir, "*.md")):
            slug = os.path.splitext(os.path.basename(md_file))[0]
            # Skip noindex articles, on either side of the en/ja pair
            ja_md = (
                f"_articles_ja/{slug}.md"
                if find_ja_article_counterpart(slug)
                else None
            )
            if is_pair_excluded_from_sitemap(f"_articles_en/{slug}.md", ja_md):
                continue
            slugs.append(slug)
    return sorted(slugs)


def find_ja_article_counterpart(slug: str) -> bool:
    """Return True if a Japanese article counterpart exists for the given slug."""
    ja_path = os.path.join(REPO_ROOT, "_articles_ja", slug + ".md")
    return os.path.exists(ja_path)


def build_article_url_entry(slug: str, has_ja: bool) -> str:
    """Build one or two <url> XML blocks for an English (and optional Japanese) article."""
    en_rel = f"articles/{slug}/"
    ja_rel = f"ja/articles/{slug}/"
    en_url = f"{BASE_URL}/{en_rel}"
    ja_url = f"{BASE_URL}/{ja_rel}"
    priority, changefreq = get_priority_and_freq(en_rel)

    en_md_rel = f"_articles_en/{slug}.md"
    en_lastmod = get_git_lastmod(en_md_rel)
    en_images = extract_images_from_file(os.path.join(REPO_ROOT, en_md_rel))

    lines = []

    # English entry
    lines.append("  <url>")
    lines.append(f"    <loc>{en_url}</loc>")
    lines.append(f'    <xhtml:link rel="alternate" hreflang="en" href="{en_url}" />')
    if has_ja:
        lines.append(f'    <xhtml:link rel="alternate" hreflang="ja" href="{ja_url}" />')
    lines.append(f'    <xhtml:link rel="alternate" hreflang="x-default" href="{en_url}" />')
    for img_url in en_images:
        lines.append(image_element(img_url))
    lines.append(f"    <lastmod>{en_lastmod}</lastmod>")
    lines.append(f"    <changefreq>{changefreq}</changefreq>")
    lines.append(f"    <priority>{priority}</priority>")
    lines.append("  </url>")

    if has_ja:
        ja_priority, ja_changefreq = get_priority_and_freq(ja_rel)
        ja_md_rel = f"_articles_ja/{slug}.md"
        ja_lastmod = get_git_lastmod(ja_md_rel)
        ja_images = extract_images_from_file(os.path.join(REPO_ROOT, ja_md_rel))
        lines.append("")
        lines.append("  <url>")
        lines.append(f"    <loc>{ja_url}</loc>")
        lines.append(f'    <xhtml:link rel="alternate" hreflang="en" href="{en_url}" />')
        lines.append(f'    <xhtml:link rel="alternate" hreflang="ja" href="{ja_url}" />')
        lines.append(f'    <xhtml:link rel="alternate" hreflang="x-default" href="{en_url}" />')
        for img_url in ja_images:
            lines.append(image_element(img_url))
        lines.append(f"    <lastmod>{ja_lastmod}</lastmod>")
        lines.append(f"    <changefreq>{ja_changefreq}</changefreq>")
        lines.append(f"    <priority>{ja_priority}</priority>")
        lines.append("  </url>")

    return "\n".join(lines)


def build_url_entry(en_path: str, ja_path: Optional[str]) -> str:
    """Build one or two <url> XML blocks for an English (and optional Japanese) page."""
    en_url = rel_path_to_url(en_path)
    priority, changefreq = get_priority_and_freq(en_path)

    en_lastmod = get_git_lastmod(en_path)
    en_images = extract_images_from_file(os.path.join(REPO_ROOT, en_path))

    lines = []

    # English entry
    lines.append("  <url>")
    lines.append(f"    <loc>{en_url}</loc>")
    lines.append(
        f'    <xhtml:link rel="alternate" hreflang="en" href="{en_url}" />'
    )
    if ja_path:
        ja_url = rel_path_to_url(ja_path)
        lines.append(
            f'    <xhtml:link rel="alternate" hreflang="ja" href="{ja_url}" />'
        )
    # x-default points to the English version
    lines.append(
        f'    <xhtml:link rel="alternate" hreflang="x-default" href="{en_url}" />'
    )
    for img_url in en_images:
        lines.append(image_element(img_url))
    lines.append(f"    <lastmod>{en_lastmod}</lastmod>")
    lines.append(f"    <changefreq>{changefreq}</changefreq>")
    lines.append(f"    <priority>{priority}</priority>")
    lines.append("  </url>")

    if ja_path:
        ja_url = rel_path_to_url(ja_path)
        ja_priority, ja_changefreq = get_priority_and_freq(ja_path)
        ja_lastmod = get_git_lastmod(ja_path)
        ja_images = extract_images_from_file(os.path.join(REPO_ROOT, ja_path))
        lines.append("")
        lines.append("  <url>")
        lines.append(f"    <loc>{ja_url}</loc>")
        lines.append(
            f'    <xhtml:link rel="alternate" hreflang="en" href="{en_url}" />'
        )
        lines.append(
            f'    <xhtml:link rel="alternate" hreflang="ja" href="{ja_url}" />'
        )
        # x-default points to the English version
        lines.append(
            f'    <xhtml:link rel="alternate" hreflang="x-default" href="{en_url}" />'
        )
        for img_url in ja_images:
            lines.append(image_element(img_url))
        lines.append(f"    <lastmod>{ja_lastmod}</lastmod>")
        lines.append(f"    <changefreq>{ja_changefreq}</changefreq>")
        lines.append(f"    <priority>{ja_priority}</priority>")
        lines.append("  </url>")

    return "\n".join(lines)


def generate_sitemap() -> str:
    en_paths = collect_english_paths()
    blocks = []
    for en_path in en_paths:
        ja_path = find_ja_counterpart(en_path)
        blocks.append(build_url_entry(en_path, ja_path))

    for slug in collect_article_en_paths():
        has_ja = find_ja_article_counterpart(slug)
        blocks.append(build_article_url_entry(slug, has_ja))

    body = "\n\n".join(blocks)
    sitemap = (
        '<?xml version="1.0" encoding="UTF-8"?>\n'
        '<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"\n'
        '        xmlns:xhtml="http://www.w3.org/1999/xhtml"\n'
        '        xmlns:image="http://www.google.com/schemas/sitemap-image/1.1">\n\n'
        + body
        + "\n\n</urlset>\n"
    )
    return sitemap


SITEMAP_NS = "http://www.sitemaps.org/schemas/sitemap/0.9"

# Limits defined by the sitemap protocol (sitemaps.org).
MAX_URLS = 50000
MAX_BYTES = 50 * 1024 * 1024

SITEMAP_FILENAME = "sitemap.xml"
LASTMOD_DATA_FILENAME = "_data/lastmod.yml"


def validate_sitemap(sitemap: str) -> int:
    """Raise ValueError if the generated sitemap would be rejected by a crawler.

    Search Console reports a malformed or oversized sitemap as an error and
    keeps the previously submitted one in that state, so a broken sitemap must
    never be written out and pushed. Checks performed here:

      - the document is well-formed XML and the root is the sitemap <urlset>
      - every entry carries a non-empty <loc> under BASE_URL
      - the protocol limits on URL count and uncompressed size are respected

    Returns the number of URLs on success.
    """
    try:
        root = ET.fromstring(sitemap)
    except ET.ParseError as exc:
        raise ValueError(f"sitemap.xml is not well-formed XML: {exc}") from exc

    if root.tag != f"{{{SITEMAP_NS}}}urlset":
        raise ValueError(f"unexpected root element: {root.tag}")

    urls = root.findall(f"{{{SITEMAP_NS}}}url")
    if not urls:
        raise ValueError("sitemap.xml contains no <url> entry")
    if len(urls) > MAX_URLS:
        raise ValueError(f"sitemap.xml has {len(urls)} URLs (limit is {MAX_URLS})")

    size = len(sitemap.encode("utf-8"))
    if size > MAX_BYTES:
        raise ValueError(f"sitemap.xml is {size} bytes (limit is {MAX_BYTES})")

    for url in urls:
        loc = url.find(f"{{{SITEMAP_NS}}}loc")
        if loc is None or not (loc.text or "").strip():
            raise ValueError("a <url> entry has no <loc>")
        if not loc.text.strip().startswith(BASE_URL + "/"):
            raise ValueError(f"<loc> points outside the site: {loc.text.strip()}")

    return len(urls)


def write_output(filename: str, content: str) -> str:
    """Write content to filename, replacing the destination atomically.

    open(path, "w") truncates the destination the moment it is opened, so a
    write that fails part way through (a full disk, a killed process) would
    leave a truncated sitemap on disk — exactly the broken file the validation
    above exists to prevent, and the workflow would commit and push it. The
    content is staged in a temporary file next to the destination and moved
    into place with os.replace(), which is atomic within one filesystem. On
    failure the staged file is removed and the previous, already validated
    sitemap stays untouched.
    """
    output_path = os.path.join(REPO_ROOT, filename)
    directory = os.path.dirname(output_path) or "."
    os.makedirs(directory, exist_ok=True)
    # prefix にはベース名だけを渡す。filename ("_data/lastmod.yml") をそのまま
    # 渡すと、mkstemp が dir の下にさらに "_data/" を作ろうとして
    # FileNotFoundError になる。
    fd, tmp_path = tempfile.mkstemp(
        dir=directory, prefix=f"{os.path.basename(filename)}.", suffix=".tmp"
    )
    try:
        with os.fdopen(fd, "w", encoding="utf-8") as fh:
            fh.write(content)
            fh.flush()
            os.fsync(fh.fileno())
        os.replace(tmp_path, output_path)
    except BaseException:
        if os.path.exists(tmp_path):
            os.remove(tmp_path)
        raise
    return output_path


def main():
    sitemap = generate_sitemap()
    try:
        url_count = validate_sitemap(sitemap)
    except ValueError as exc:
        print(f"error: {exc}", file=sys.stderr)
        return 1

    print(f"{SITEMAP_FILENAME} written to {write_output(SITEMAP_FILENAME, sitemap)} ({url_count} URLs)")

    lastmod_data = generate_lastmod_data()
    print(f"{LASTMOD_DATA_FILENAME} written to {write_output(LASTMOD_DATA_FILENAME, lastmod_data)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())

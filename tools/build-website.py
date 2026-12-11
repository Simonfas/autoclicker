#!/usr/bin/env python3
"""Build a static GitHub Pages site from the canonical repository Markdown."""
import argparse
import html
import posixpath
import re
import shutil
import subprocess
from pathlib import Path
from urllib.parse import quote, unquote, urlsplit

from markdown_it import MarkdownIt

ROOT = Path(__file__).resolve().parents[1]
REPO = "https://github.com/Simonfas/autoclicker"
PAGES = "https://simonfas.github.io/autoclicker/"
# Only public, explicitly selected documentation is copied to the site.
DOCS = [
    ("README.md", "documentation", "Documentation", "Dokumentation"),
    ("docs/TESTING.md", "testing", "Testing guide", "Testvejledning"),
    ("ROADMAP.md", "roadmap", "Roadmap", "Roadmap"),
    ("CHANGELOG.md", "changelog", "Changelog", "Changelog"),
    ("CONTRIBUTING.md", "contributing", "Contributing", "Bidrag"),
    ("QUICKSTART.md", "quickstart", "Quick start", "Kom hurtigt i gang"),
    ("docs/ARCHITECTURE.md", "architecture", "Architecture", "Arkitektur"),
    ("RELEASING.md", "releasing", "Release guide", "Udgivelsesvejledning"),
    ("distribution/README.md", "distribution", "Distribution", "Distribution"),
    ("benchmarks/README.md", "benchmark-protocol", "Benchmark protocol", "Benchmarkmetode"),
    ("benchmarks/results/1.1.0/README.md", "benchmark-results", "Benchmark results", "Benchmarkresultater"),
]
SLUGS = {p: slug for p, slug, *_ in DOCS}
POLICIES = {"PRIVACY.md": "privacy", "docs/CODE_SIGNING.md": "code-signing"}
MD = MarkdownIt("commonmark", {"html": False, "linkify": False}).enable("table")
# Relative links are resolved against their original Markdown file, not the web page.
MEDIA = {".png", ".jpg", ".jpeg", ".gif", ".webp", ".svg", ".avif"}

def e(value):
    return html.escape(str(value), quote=True)

def encoded(path):
    return quote(path, safe="/")

def doc_url(slug, lang):
    return slug + ("-da" if lang == "da" else "") + ".html"

def commit_sha():
    try:
        return subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=ROOT, text=True).strip()
    except (OSError, subprocess.CalledProcessError):
        return "main"

def slugify(text, used):
    slug = re.sub(r"[^\w\- ]", "", text.lower()).replace(" ", "-") or "section"
    result = slug
    n = 1
    while result in used:
        result = f"{slug}-{n}"
        n += 1
    used.add(result)
    return result

def plain(token):
    return "".join(t.content for t in (token.children or []) if t.type in ("text", "code_inline", "softbreak"))

def rewrite_url(url, source, lang, output, revision, image=False):
    parsed = urlsplit(url)
    if parsed.scheme or parsed.netloc:
        # Never turn external Markdown into executable or data URLs.
        return url if parsed.scheme in ("https", "http", "mailto") and not image else (
            url if parsed.scheme == "https" and image else ""
        )
    if not parsed.path:
        return ("#" + parsed.fragment) if parsed.fragment else ""
    if parsed.path.startswith("/"):
        return REPO + "/blob/" + revision + "/" + encoded(unquote(parsed.path).lstrip("/"))
    target = posixpath.normpath(posixpath.join(posixpath.dirname(source), unquote(parsed.path)))
    if target == ".." or target.startswith("../"):
        return ""
    local = (ROOT / target).resolve()
    if not local.is_relative_to(ROOT.resolve()):
        return ""
    suffix = ("#" + parsed.fragment) if parsed.fragment else ""
    if target in SLUGS and not image:
        return doc_url(SLUGS[target], lang) + suffix
    if target in POLICIES and not image:
        return "../" + doc_url(POLICIES[target], lang) + suffix
    if image and local.is_file() and local.suffix.lower() in MEDIA:
        dest = output / "guide" / "assets" / target
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(local, dest)
        return "assets/" + encoded(target) + suffix
    if not image and local.is_file() and local.suffix.lower() == ".csv":
        dest = output / "guide" / "assets" / target
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(local, dest)
        return "assets/" + encoded(target) + suffix
    if image:
        return ""
    kind = "tree" if local.is_dir() else "blob"
    return f"{REPO}/{kind}/{revision}/{encoded(target)}{suffix}"

def render_markdown(source, lang, output, revision):
    markdown = (ROOT / source).read_text(encoding="utf-8-sig")
    env = {}
    tokens = MD.parse(markdown, env)
    used = set()
    toc = []
    for i, token in enumerate(tokens):
        if token.type == "heading_open":
            label = plain(tokens[i + 1])
            anchor = slugify(label, used)
            token.attrSet("id", anchor)
            level = int(token.tag[1:])
            if level in (2, 3):
                toc.append((level, anchor, label))
        for child in token.children or []:
            if child.type in ("link_open", "image"):
                attr = "src" if child.type == "image" else "href"
                value = rewrite_url(child.attrGet(attr) or "", source, lang, output, revision,
                                    image=child.type == "image")
                if value:
                    child.attrSet(attr, value)
                else:
                    # An invalid URL remains inert.
                    child.attrs.pop(attr, None)
                if child.type == "image":
                    child.attrSet("loading", "lazy")
                    child.attrSet("decoding", "async")
    content = MD.renderer.render(tokens, MD.options, env)
    # Keep real table semantics and give wide tables their own scroll region.
    table_label = "Tabel – rul vandret" if lang == "da" else "Table – scroll horizontally"
    content = content.replace("<table>", f'<div class="doc-table" role="region" aria-label="{e(table_label)}" tabindex="0"><table>').replace("</table>", "</table></div>")
    return content, toc

def make_page(item, lang, output, revision):
    source, slug, title_en, title_da = item
    da = lang == "da"
    title = title_da if da else title_en
    home = "../index-da.html" if da else "../index.html"
    other = doc_url(slug, "en" if da else "da")
    switch = "English" if da else "Dansk"
    other_lang = "en" if da else "da"
    nav_label = "Dokumentation" if da else "Documentation"
    source_label = "Se Markdown på GitHub" if da else "View Markdown on GitHub"
    edit_label = "Foreslå ændring" if da else "Suggest an edit"
    home_label = "Forside" if da else "Home"
    contents_label = "På denne side" if da else "On this page"
    skip = "Spring til indhold" if da else "Skip to content"
    note = ("Navigationen er på dansk. Dokumentets originaltekst vises på engelsk direkte fra repositoryet."
            if da else "Rendered from the original Markdown in the repository.")
    menu_items = []
    for p, s, en, dn in DOCS:
        current = ' aria-current="page"' if s == slug else ""
        menu_items.append(f'<a href="{doc_url(s, lang)}"{current}>{e(dn if da else en)}</a>')
    content, toc = render_markdown(source, lang, output, revision)
    index = DOCS.index(item)
    pager = []
    for idx, label, cls in (
        (index - 1, "Forrige" if da else "Previous", "previous"),
        (index + 1, "Næste" if da else "Next", "next"),
    ):
        if 0 <= idx < len(DOCS):
            _, s, en, dn = DOCS[idx]
            pager.append(f'<a class="{cls}" href="{doc_url(s, lang)}"><small>{label}</small><strong>{e(dn if da else en)} {"→" if cls == "next" else ""}</strong></a>')
    toc_html = ""
    if toc:
        links = "".join(f'<a class="toc-level-{level}" href="#{e(anchor)}">{e(label)}</a>' for level, anchor, label in toc)
        toc_html = f'<aside class="doc-toc"><h2>{contents_label}</h2><nav aria-label="{contents_label}">{links}</nav></aside>'
    body = f"""<!doctype html>
<html lang="{lang}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">
<meta name="theme-color" content="#13171c">
<meta name="description" content="{e(title)} — SF Autoclicker">
<title>{e(title)} | SF Autoclicker</title>
<link rel="canonical" href="{PAGES}guide/{doc_url(slug, lang)}">
<link rel="alternate" hreflang="en" href="{PAGES}guide/{doc_url(slug, 'en')}">
<link rel="alternate" hreflang="da" href="{PAGES}guide/{doc_url(slug, 'da')}">
<link rel="stylesheet" href="../layout-20261211-v3.css">
<link rel="stylesheet" href="../documentation-v1.css">
<script src="../documentation-v1.js" defer></script>
</head>
<body class="doc-page">
<a class="skip" href="#article">{skip}</a>
<header class="site-header"><div class="wrap doc-header">
<a class="brand" href="{home}"><span class="mark" aria-hidden="true">SF</span><span>SF Autoclicker</span></a>
<div class="doc-header-links"><a href="{home}#download">Download</a><a class="language" lang="{other_lang}" href="{other}">{switch}</a></div>
</div></header>
<main class="wrap doc-main">
<nav class="doc-breadcrumb" aria-label="{e(nav_label)}"><a href="{home}">{home_label}</a><span aria-hidden="true">/</span><a href="{doc_url('documentation', lang)}">{nav_label}</a><span aria-hidden="true">/</span><span aria-current="page">{e(title)}</span></nav>
<div class="doc-layout">
<aside class="doc-side"><details class="doc-navigation"><summary>{nav_label}<span aria-hidden="true">☰</span></summary><nav aria-label="{nav_label}">{''.join(menu_items)}</nav></details></aside>
<div class="doc-center">
<div class="doc-source"><div><p class="eyebrow">{nav_label}</p><p>{e(note)}</p><code>{e(source)}</code></div><div class="doc-source-actions"><a href="{REPO}/blob/{revision}/{encoded(source)}">{source_label} ↗</a><a href="{REPO}/edit/main/{encoded(source)}">{edit_label} ↗</a></div></div>
<article id="article" class="markdown-body" lang="en" tabindex="-1">{content}</article>
<nav class="doc-pager" aria-label="{"Dokumentnavigation" if da else "Document navigation"}">{''.join(pager)}</nav>
</div>
{toc_html}
</div>
</main>
<footer class="wrap footer"><div><a class="brand" href="{home}"><span class="mark" aria-hidden="true">SF</span> SF Autoclicker</a><p class="sub">MIT · {e(revision[:12])}</p></div><div class="footer-links"><a href="{home}">{home_label}</a><a href="../{doc_url('privacy', lang)}">{"Privatliv" if da else "Privacy"}</a><a href="{REPO}">GitHub</a></div></footer>
</body>
</html>
"""
    dest = output / "guide" / doc_url(slug, lang)
    dest.parent.mkdir(parents=True, exist_ok=True)
    dest.write_text(body, encoding="utf-8")
    print(f"{source} -> {dest.name} ({len(toc)} sections)")

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()
    output = args.output.resolve()
    # Do not delete or overwrite a source directory.
    if output == ROOT or ROOT.is_relative_to(output) or output == (ROOT / "website").resolve():
        raise SystemExit("Choose a separate output directory.")
    shutil.copytree(ROOT / "website", output, dirs_exist_ok=True)
    revision = commit_sha()
    for item in DOCS:
        for lang in ("en", "da"):
            make_page(item, lang, output, revision)
    expected = [output / "guide" / doc_url(s, lang) for _, s, *_ in DOCS for lang in ("en", "da")]
    if not all(p.is_file() and p.stat().st_size > 1000 for p in expected):
        raise SystemExit("Documentation build incomplete.")
    (output / ".nojekyll").touch()
    print(f"Generated and checked {len(expected)} documentation pages in {output}.")

if __name__ == "__main__":
    main()

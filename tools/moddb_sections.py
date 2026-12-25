"""Refreshes the sections the mod page shares with the author's other mods, in docs/moddb-description.html and .md.

    python -X utf8 tools/moddb_sections.py [--keep]

ai-top.html (the AI line under the requirements) and ai-transparency.html (the last section) come from the shared tool in
"../VS AI Transparency"; more-mods.html (before Notes and credits) from tools/moddb/more_mods.py in "../VS OPE" (Modern Power
Tools), which also hosts its logos. All three are written to docs/moddb and put on the page in this page's colours and margin.
Don't edit their wording here: it is the same on every mod page. --keep puts the files on the page as they are, without
counting again.
"""
import html
import os
import re
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PROJECTS = os.path.dirname(ROOT)
PARTS = os.path.join(ROOT, "docs", "moddb")
PAGE = os.path.join(ROOT, "docs", "moddb-description")
MARGIN = "20px 32px"
AI_OPTIONS = ["--accent", "#f3d56b", "--head", "#2b2722", "--head-text", "#f3d56b", "--line", "#e3d9bd", "--card", "#faf6ea",
              "--muted", "#6a6252", "--button", "#fff8dc", "--button-text", "#2b2722", "--margin", MARGIN]


def read(path):
    with open(path, encoding="utf-8") as f:
        return f.read()


def write(path, text):
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)


def refresh():
    subprocess.run([sys.executable, "-X", "utf8", os.path.join(PROJECTS, "VS AI Transparency", "ai_transparency.py"), ROOT, *AI_OPTIONS], check=True)
    strip = subprocess.run([sys.executable, "-X", "utf8", os.path.join(PROJECTS, "VS OPE", "tools", "moddb", "more_mods.py"), "--page", "backrooms"],
                           check=True, capture_output=True, text=True, encoding="utf-8").stdout
    write(os.path.join(PARTS, "more-mods.html"), strip.replace("margin: 20px 3%", "margin: " + MARGIN, 1).strip() + "\n")


def cut(page, title):
    """The page without the section of this title (a top-level div, its first child the title strip)."""
    at = page.find(f">{title}</div>")
    if at < 0:
        return page
    start = page.rindex('<div style="margin: ', 0, at)
    depth = 0
    for m in re.finditer(r"<(/?)div\b", page[start:]):
        depth += -1 if m[1] else 1
        if not depth:
            return page[:start] + page[page.index(">", start + m.start()) + 1:].lstrip("\n")
    sys.exit("unbalanced divs in " + title)


def before(page, anchor, text):
    if page.count(anchor) != 1:
        sys.exit(f"{page.count(anchor)} places for {anchor!r}")
    return page.replace(anchor, text + anchor)


def plain(text):
    text = re.sub(r"</?strong>", "**", re.sub(r"<br ?/?>", " ", text))
    return html.unescape(re.sub(r"<[^>]+>", "", text)).strip()


def main():
    if "--keep" not in sys.argv:
        refresh()
    top, more, ai = (read(os.path.join(PARTS, n + ".html")) for n in ("ai-top", "more-mods", "ai-transparency"))

    page = read(PAGE + ".html")
    page = re.sub(r"<p [^>]*><strong>AI Disclosure:</strong>.*?</p>\n", "", page)
    page = cut(cut(page, "More mods by eXception386"), "Development &amp; AI Transparency").rstrip()
    page, n = re.subn(r"(<p [^>]*><strong>Requires Vintage Story.*?</p>\n)", lambda m: m[1] + top, page)
    if n != 1 or not page.endswith("\n</div>"):
        sys.exit("the page has another shape: check the requirements line and the closing div")
    page = before(page, '<div style="margin: 20px 32px 24px;">\n<div class="spoiler"', more + "\n")
    write(PAGE + ".html", page[:-len("</div>")].rstrip() + "\n\n" + ai + "\n</div>\n")

    # The same in the text copy
    cards = re.findall(r'<a [^>]*href="([^"]+)".*?<strong>(.*?)</strong><br ?/?>(.*?)</span></a>', more, re.S)
    more_md = "## More mods by eXception386\n\n" + "\n".join(f"- [{plain(n)}]({u}): {plain(t)}" for u, n, t in cards) + "\n\n---\n\n"
    tiles = re.findall(r'line-height: 1.2;">(.*?)</div>\n<div [^>]*>(.*?)</div>\n<div [^>]*>(.*?)</div>', ai)
    paragraphs = [plain(p) for p in re.findall(r"<p [^>]*>(.*?)</p>", ai, re.S)]
    links = " · ".join(f"[{t}]({u})" for u, t in re.findall(r'<a [^>]*href="([^"]+)"[^>]*>(.*?)</a>', ai))
    ai_md = "\n\n".join(["## Development & AI Transparency", *paragraphs[:3], "\n".join(f"- **{n}** {plain(a)}: {plain(b)}" for n, a, b in tiles),
                         *paragraphs[3:], *([links] if links else [])]) + "\n"
    text = read(PAGE + ".md")
    text = re.sub(r"\*\*AI Disclosure:\*\*.*\n\n", "", text)
    text = re.sub(r"## More mods by eXception386\n.*?\n---\n\n", "", text, flags=re.S)
    text = re.sub(r"\n---\n\n## Development & AI Transparency\n.*", "", text, flags=re.S).rstrip()
    text, n = re.subn(r"(\*\*Requires Vintage Story.*\n\n)", lambda m: m[1] + plain(top) + "\n\n", text)
    if n != 1:
        sys.exit("no requirements line in the .md")
    write(PAGE + ".md", before(text, "## Notes and credits\n", more_md) + "\n\n---\n\n" + ai_md)


if __name__ == "__main__":
    main()

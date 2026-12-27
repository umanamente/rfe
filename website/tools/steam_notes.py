"""Prints the newest release notes in the markup of Steam, in every translated language, as JSON for the page /steam/notes/.

    python3 steam_notes.py <mod> <content/releases>

The mod turns its notes into this markup itself when it sends the English text to Steam, so its own code is used here.
"""
import json, re, sys
from pathlib import Path

mod, releases = map(Path, sys.argv[1:3])
sys.path.insert(0, str(mod / "Build/Release"))
sys.dont_write_bytecode = True
from steam_text import steam_text

SITE = "https://umanamente.github.io/rfe/"
ENGLISH = "https://steamcommunity.com/sharedfiles/filedetails/changelog/3861838116?l=english"
LIMIT = 8000
# The languages that most players of Steam use come first, so that stopping early still helps most of them.
FIRST = "schinese russian spanish brazilian german japanese french polish koreana tchinese turkish latam italian ukrainian".split()


def size(text):
    """Steam counts bytes in UTF-8, and a line break counts twice."""
    return len(text.encode()) + text.count("\n")


def shortened(text, tail):
    """Leaves out links to the site and then points from the end of the longest list, until the text fits. The site has the whole text."""
    text = re.sub(r" (?:· )?\[url=" + re.escape(SITE) + r"[^\]]*\][^\[]*\[/url\]", "", text)
    while size(text + tail) >= LIMIT:
        points = max(re.findall(r"\[list\]\n(.*?)\n\[/list\]", text, re.S), key=len, default="")
        kept = points.rpartition("\n[*]")[0]
        if not kept:
            sys.exit("The release notes are too long for Steam even without their lists.")
        text = text.replace(points, kept)
    return text + tail


def note(markdown, version, more):
    text, title = steam_text(markdown).strip(), f"RimFactory Evolved {version}\n"
    # The note about the translation leads to the English text on Steam. The first line of Steam's list has to be the name of the version.
    remark, body = text.replace(f"{SITE}releases/{version}/]", ENGLISH + "]").split(title)
    text = f"{title}\n{remark.strip()}\n\n{body.strip()}"
    return text if size(text) < LIMIT else shortened(text, f"\n\n[url={SITE}releases/#{version}]{more}[/url]")


if __name__ == "__main__":
    version = json.loads((releases / "versions.json").read_text(encoding="utf-8"))[0]["version"]
    languages = json.loads((mod / "Build/Release/steam_languages.json").read_text(encoding="utf-8"))
    texts = []
    for steam in sorted(languages, key=lambda l: FIRST.index(l) if l in FIRST else len(FIRST)):
        file = releases / version / f"translations/{steam}.md"
        if file.exists():
            text = note(file.read_text(encoding="utf-8"), version, languages[steam]["links"]["more"])
            texts.append({"steam": steam, "text": text, "size": size(text)})
    print(json.dumps({"version": version, "languages": texts}))

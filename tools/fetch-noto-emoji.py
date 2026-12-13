#!/usr/bin/env python3
"""Fetch the Noto Color Emoji glyphs that the mobile shell draws.

The app bar and the overflow menu use the pictograms of the shipped
"Vault One" app.  They come from the Noto Color Emoji project, which
publishes one PNG per glyph.  The files are pulled through the GitHub
contents API and kept in ``tools/noto`` so that the assets can be rebuilt
without a network connection.

Usage:  python3 tools/fetch-noto-emoji.py
"""

import base64
import json
import os
import subprocess
import sys

REPO = "googlefonts/noto-emoji"
SIZE = 128
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DEST = os.path.join(ROOT, "tools", "noto")

# The glyphs the mobile shell draws.
GLYPHS = {
    "1f6e0": "hammer and wrench, the Settings entry of the overflow menu",
    "26a0": "warning sign, the badge of the Logs entry",
}


def fetch(code):
    url = "repos/%s/contents/2D/png/%d/emoji_u%s.png" % (REPO, SIZE, code)
    res = subprocess.run(["gh", "api", url], capture_output=True, text=True)
    if res.returncode != 0:
        sys.stderr.write("could not fetch %s: %s\n" % (code, res.stderr.strip()))
        return False
    data = json.loads(res.stdout)
    with open(os.path.join(DEST, "emoji_u%s.png" % code), "wb") as fh:
        fh.write(base64.b64decode(data["content"]))
    print("wrote tools/noto/emoji_u%s.png" % code)
    return True


def main():
    os.makedirs(DEST, exist_ok=True)
    for code in GLYPHS:
        fetch(code)


if __name__ == "__main__":
    main()

#!/usr/bin/env python3
"""Check that every StaticResource in the XAML is defined.

A missing resource does not stop the build: the property falls back to its
default, so the screen renders with the wrong colour instead of failing.
This script compares the keys that the XAML asks for with the keys that the
theme files and the file itself define.
"""

from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent

# x:Key="Name" in a resource dictionary
KEY = re.compile(r'x:Key="([^"]+)"')
# {StaticResource Name} and {DynamicResource Name}
USE = re.compile(r'\{(?:Static|Dynamic)Resource\s+([A-Za-z0-9_.]+)\}')

# The resource dictionaries of the application.
THEMES = [
    ROOT / "XBVault" / "Assets" / "Themes" / "BladesTheme.axaml",
    ROOT / "XBVault" / "App.axaml",
]

# Resources that the framework or the Fluent theme provides.  A ControlTheme
# is resolved by name at runtime, so it never appears as a key.
FRAMEWORK = {
    "SystemControlForeground",
    "FluentTreeViewExpandCollapseChevron",
}


def collect_defined(paths: list[Path]) -> set[str]:
    defined: set[str] = set()
    for path in paths:
        if not path.exists():
            continue
        text = path.read_text(encoding="utf-8")
        defined.update(KEY.findall(text))
    return defined


def main() -> int:
    global_defined = collect_defined(THEMES)
    problems: list[tuple[str, str]] = []

    for path in sorted(ROOT.rglob("*.axaml")):
        if ".git" in path.parts or "bin" in path.parts or "obj" in path.parts:
            continue
        text = path.read_text(encoding="utf-8")
        # A resource dictionary can define its own keys.
        local_defined = collect_defined([path])
        for name in USE.findall(text):
            if name in global_defined or name in local_defined or name in FRAMEWORK:
                continue
            problems.append((str(path.relative_to(ROOT)), name))

    if problems:
        print(f"{len(problems)} resource(s) are used but never defined:")
        for where, name in problems:
            print(f"  {where}: {name}")
        return 1

    print(f"every StaticResource is defined ({len(global_defined)} global keys)")
    return 0


if __name__ == "__main__":
    sys.exit(main())

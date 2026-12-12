#!/usr/bin/env python3
"""Lightweight C# syntax checker (tree-sitter based).

Reports files that contain tree-sitter ERROR nodes, which usually means a
syntax error. It is a heuristic — the grammar does not know every recent C#
construct — so every hit is reviewed by hand.
"""
import sys
import pathlib
from tree_sitter import Language, Parser
import tree_sitter_c_sharp

LANG = Language(tree_sitter_c_sharp.language())
PARSER = Parser(LANG)

root = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else ".")
only = sys.argv[2] if len(sys.argv) > 2 else None

files = sorted(p for p in root.rglob("*.cs") if p.is_file())
if only:
    files = [p for p in files if only in str(p)]

bad = 0
for path in files:
    try:
        source = path.read_bytes()
    except Exception as exc:  # pragma: no cover
        print(f"READ-FAIL {path}: {exc}")
        continue
    tree = PARSER.parse(source)
    errors = []
    stack = [tree.root_node]
    while stack:
        node = stack.pop()
        if node.type == "ERROR" or node.is_missing:
            errors.append(node)
        stack.extend(node.children)
    if errors:
        bad += 1
        print(f"\n=== {path} ===")
        for node in errors[:6]:
            row, col = node.start_point
            snippet = source[node.start_byte:node.end_byte][:120]
            print(f"  line {row + 1}:{col + 1} {node.type} :: {snippet!r}")

print(f"\nchecked {len(files)} files, {bad} with syntax errors")
sys.exit(1 if bad else 0)

"""Cross-check every x:Name in the mobile XAML against the code-behind.

Avalonia resolves these names at compile time, so a mismatch is a build
error.  The C# syntax checker cannot see it, which is why the CI build is
the real gate.
"""
import glob
import os
import re
import xml.etree.ElementTree as ET

XAML = '{http://schemas.microsoft.com/winfx/2006/xaml}'
problems = []

for axaml in sorted(glob.glob('XBault/Views/*.axaml')):
    cs = os.path.splitext(axaml)[0] + '.axaml.cs'
    if not os.path.exists(cs):
        continue
    tree = ET.parse(axaml)
    names = set()
    for el in tree.iter():
        n = el.get(XAML + 'Name')
        if n:
            names.add(n)
    src = open(cs, encoding='utf-8').read()
    # every "x.SomeName" reference in the code-behind
    for ref in set(re.findall(r'\bx\.([A-Za-z_]\w*)', src)):
        if ref in names:
            continue
        # it may be a property of the class itself
        if re.search(r'\b(?:public|internal|protected|private)\s+[\w?<>,\[\]\. ]*\b' +
                     re.escape(ref) + r'\b', src):
            continue
        problems.append((axaml, cs, ref))

for axaml, cs, ref in problems:
    print('MISSING  %s  ->  %s  references x.%s' % (axaml, cs, ref))
print('%d problems' % len(problems))

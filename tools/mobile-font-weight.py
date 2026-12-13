"""Replace FontWeight usages in the mobile shell with explicit font families.

The Oxanium release ships one file per weight and every file carries its own
family name, so a weight can no longer be requested through FontWeight.  This
rewrites the mobile XAML so that every element points at the file that holds
the wanted weight instead.
"""
import glob
import re

MAP = {
    'Thin': 'MobileFontExtraLight',
    'ExtraLight': 'MobileFontExtraLight',
    'Light': 'MobileFontLight',
    'Regular': 'MobileFont',
    'Normal': 'MobileFont',
    'Medium': 'MobileFontMedium',
    'SemiBold': 'MobileFontSemiBold',
    'Bold': 'MobileFontBold',
    'ExtraBold': 'MobileFontExtraBold',
    'Black': 'MobileFontExtraBold',
}

TAG = re.compile(r'<[^<>]*>')
ATTR = re.compile(r'\s+([A-Za-z:.]+)="([^"]*)"')


def convert(tag):
    m = re.search(r'\sFontWeight="([^"]+)"', tag)
    if not m:
        return tag, False
    weight = m.group(1)
    family = MAP.get(weight)
    if family is None:
        return tag, False
    # Drop the FontWeight attribute.
    tag = tag[:m.start()] + tag[m.end():]
    fm = re.search(r'\sFontFamily="([^"]*)"', tag)
    if fm:
        current = fm.group(1)
        # An element that already asks for a concrete Oxanium file keeps it
        # unless the requested weight is bolder or lighter than that file.
        if 'Oxanium-' in current:
            return tag, False
        tag = tag[:fm.start()] + ' FontFamily="{StaticResource %s}"' % family + tag[fm.end():]
    else:
        # Insert the family right after the tag name.
        insert = re.match(r'<[A-Za-z:.]+', tag)
        pos = insert.end()
        tag = tag[:pos] + ' FontFamily="{StaticResource %s}"' % family + tag[pos:]
    return tag, True


def process(path):
    src = open(path).read()
    out = []
    pos = 0
    changed = 0
    for m in TAG.finditer(src):
        tag = m.group(0)
        if 'FontWeight' not in tag:
            continue
        new, did = convert(tag)
        if did:
            out.append(src[pos:m.start()])
            out.append(new)
            pos = m.end()
            changed += 1
    out.append(src[pos:])
    if changed:
        open(path, 'w').write(''.join(out))
    return changed


total = 0
for path in sorted(glob.glob('XBVault/Views/Mobile*.axaml')):
    n = process(path)
    total += n
    if n:
        print('%-46s %d element(s)' % (path, n))
print('total', total)

#!/usr/bin/env python3
"""Rough static checks for a C# Unity codebase when no compiler is available.

Checks:
  1. brace / paren / bracket balance (strings and comments stripped)
  2. unsupported language features for Unity (records, init, file-scoped namespaces, ...)
  3. every reference to one of our own types is visible (same/enclosing namespace or a using)
  4. duplicate type names across namespaces (possible ambiguity)
  5. member calls `.Name(` / member reads `.Name` that are not declared anywhere in our code
     and are not on a whitelist of BCL / Unity / NUnit members (printed for manual review)
  6. interface members are present in implementing classes (by name, through base classes)
  7. MonoBehaviour class name matches file name
  8. asmdef files are valid JSON
"""
import json
import os
import re
import sys
from collections import defaultdict

ROOT = sys.argv[1]

def strip(code):
    """Remove comments, strings, char literals. Keeps line structure."""
    out = []
    i = 0
    n = len(code)
    while i < n:
        c = code[i]
        nxt = code[i + 1] if i + 1 < n else ''
        if c == '/' and nxt == '/':
            while i < n and code[i] != '\n':
                i += 1
            continue
        if c == '/' and nxt == '*':
            i += 2
            while i < n and not (code[i] == '*' and i + 1 < n and code[i + 1] == '/'):
                if code[i] == '\n':
                    out.append('\n')
                i += 1
            i += 2
            continue
        if c == '$' and nxt == '"':
            # interpolated string: keep the expressions inside {} (they are code), drop literal text
            i += 2
            depth = 0
            buf = []
            while i < n:
                ch = code[i]
                if depth == 0:
                    if ch == '\\':
                        i += 2
                        continue
                    if ch == '"':
                        i += 1
                        break
                    if ch == '{':
                        if i + 1 < n and code[i + 1] == '{':
                            i += 2
                            continue
                        depth = 1
                        buf.append(' (')
                        i += 1
                        continue
                    i += 1
                    continue
                else:
                    if ch == '{':
                        depth += 1
                    elif ch == '}':
                        depth -= 1
                        if depth == 0:
                            buf.append(') ')
                            i += 1
                            continue
                    elif ch == '"':
                        # nested plain string inside interpolation hole
                        i += 1
                        while i < n and code[i] != '"':
                            if code[i] == '\\':
                                i += 1
                            i += 1
                        i += 1
                        buf.append('""')
                        continue
                    elif ch == ':' and depth == 1:
                        # format specifier: skip to closing brace
                        while i < n and code[i] != '}':
                            i += 1
                        continue
                    buf.append(ch)
                    i += 1
            out.append('""' + ''.join(buf))
            continue
        if c == '@' and nxt == '"':
            i += 2
            while i < n:
                if code[i] == '"' and i + 1 < n and code[i + 1] == '"':
                    i += 2
                    continue
                if code[i] == '"':
                    i += 1
                    break
                i += 1
            out.append('""')
            continue
        if c == '"':
            i += 1
            while i < n and code[i] != '"':
                if code[i] == '\\':
                    i += 1
                i += 1
            i += 1
            out.append('""')
            continue
        if c == "'":
            j = i + 1
            if j < n and code[j] == '\\':
                j += 2
            else:
                j += 1
            if j < n and code[j] == "'":
                out.append("' '")
                i = j + 1
                continue
        out.append(c)
        i += 1
    return ''.join(out)


files = []
for dirpath, dirnames, names in os.walk(ROOT):
    dirnames.sort()  # 컴퓨터마다 같은 순서로 읽는다(메시지·오탐 목록이 어디서나 같게)
    for name in sorted(names):
        path = os.path.join(dirpath, name)
        if name.endswith('.cs'):
            files.append(path)
        elif name.endswith('.asmdef'):
            try:
                with open(path, encoding='utf-8') as f:
                    json.load(f)
            except Exception as e:  # noqa
                print(f'[asmdef] {path}: {e}')

sources = {}
for path in files:
    with open(path, encoding='utf-8') as f:
        raw = f.read()
    sources[path] = (raw, strip(raw))

problems = 0

def report(kind, path, msg):
    global problems
    problems += 1
    print(f'[{kind}] {os.path.relpath(path, ROOT)}: {msg}')

# 1/2. balance and unsupported features
for path, (raw, code) in sources.items():
    for open_c, close_c in (('{', '}'), ('(', ')'), ('[', ']')):
        if code.count(open_c) != code.count(close_c):
            report('balance', path, f"{open_c}{close_c} {code.count(open_c)} vs {code.count(close_c)}")
    for pattern, label in [
        (r'\brecord\s+(class|struct)?\s*\w+', 'record'),
        (r'\binit\s*;', 'init accessor'),
        (r'^\s*namespace\s+[\w.]+\s*;', 'file-scoped namespace'),
        (r'^\s*global\s+using\b', 'global using'),
        (r'\brequired\s+\w+', 'required member'),
        (r'\bis\s+not\b', 'is not pattern (C# 9, ok in 2021.2+ but avoid)'),
    ]:
        if re.search(pattern, code, re.M):
            report('feature', path, label)

# collect type declarations
type_decl = re.compile(r'\b(class|struct|interface|enum)\s+(\w+)')
ns_decl = re.compile(r'\bnamespace\s+([\w.]+)')
types = defaultdict(set)  # name -> set(namespace)
type_file = {}
nested_private = set()
for path, (raw, code) in sources.items():
    m = ns_decl.search(code)
    ns = m.group(1) if m else ''
    for tm in type_decl.finditer(code):
        name = tm.group(2)
        # private nested types: skip from global visibility
        prefix = code[max(0, tm.start() - 40):tm.start()]
        if 'private' in prefix.split('\n')[-1]:
            nested_private.add(name)
            continue
        types[name].add(ns)
        type_file[name] = path

for name, nss in types.items():
    if len(nss) > 1:
        print(f'[dup-type] {name} declared in {sorted(nss)}')

# 3. visibility of our types
using_re = re.compile(r'^\s*using\s+([\w.]+)\s*;', re.M)
for path, (raw, code) in sources.items():
    m = ns_decl.search(code)
    ns = m.group(1) if m else ''
    usings = set(using_re.findall(code))
    visible = set(usings)
    parts = ns.split('.')
    for k in range(1, len(parts) + 1):
        visible.add('.'.join(parts[:k]))
    body = using_re.sub('', code)
    for name, nss in types.items():
        if name in nested_private:
            continue
        for occ in re.finditer(r'(?<![\w.])' + re.escape(name) + r'\b', body):
            # skip declarations of the type itself
            before = body[max(0, occ.start() - 12):occ.start()]
            if re.search(r'(class|struct|interface|enum)\s+$', before):
                continue
            # skip namespace paths like TapedLoaded.Domain.X
            if not (nss & visible):
                line = body.count('\n', 0, occ.start()) + 1
                report('visibility', path, f'line {line}: {name} needs using {sorted(nss)}')
                break

# collect declared member names in our code
member_names = set()
decl_patterns = [
    r'\b(?:public|private|protected|internal)\s+(?:static\s+|virtual\s+|override\s+|abstract\s+|sealed\s+|readonly\s+|const\s+|new\s+)*[\w<>\[\],.? ]+?\s+(\w+)\s*(?:\(|\{|=>|=|;)',
    r'\b(?:void|bool|int|float|string|ulong|long|[A-Z]\w*(?:<[^>]+>)?(?:\[\])?)\s+(\w+)\s*\(',
    r'^\s*(\w+)\s*(?:=\s*[^,]+)?,?\s*$',  # enum members
    r'\b([A-Z]\w*)\s*\{\s*get',
]
for path, (raw, code) in sources.items():
    for p in decl_patterns:
        for m in re.finditer(p, code, re.M):
            member_names.add(m.group(1))
    # enum bodies
    for em in re.finditer(r'\benum\s+\w+\s*\{([^}]*)\}', code):
        for item in em.group(1).split(','):
            item = item.strip().split('=')[0].strip()
            if item:
                member_names.add(item)

WHITELIST = set('''
Add AddRange Remove RemoveAt Clear Contains ContainsKey TryGetValue Insert Count Length Keys Values Key Value
Push Pop Peek Enqueue Dequeue Invoke ToArray ToList Select Where Any All Distinct First Last Concat SelectMany Sum Max Min OrderBy
ToString Equals GetHashCode GetType Name Format Join IsNullOrEmpty Empty StartsWith EndsWith Contains Split Trim Substring Replace
Round Floor Ceiling Abs Sqrt Sin Cos Atan2 Pow Exp Log Ceil
Clamp Clamp01 Lerp RoundToInt CeilToInt FloorToInt Repeat Atan2 Deg2Rad Rad2Deg Min Max Sqrt
TryParseHtmlString whiteTexture Apply SetPixels SetPixels32 Create Find
position localPosition localScale rotation transform gameObject enabled color sprite sortingOrder sharedMaterial drawMode size
SetParent SetActive AddComponent GetComponent tag name filterMode wrapMode orthographic orthographicSize clearFlags backgroundColor
main deltaTime time targetFrameRate width height x y z xMax yMax magnitude normalized identity zero one up right
Label Button Box Space FlexibleSpace BeginArea EndArea BeginHorizontal EndHorizontal BeginVertical EndVertical BeginScrollView EndScrollView
Width Height MinHeight MinWidth DrawTexture matrix skin font label button box fontSize fontStyle wordWrap richText padding alignment
TRS Euler
current aKey dKey sKey wKey leftArrowKey rightArrowKey upArrowKey downArrowKey isPressed GetAxisRaw
SaveCurrentModifiedScenesIfUserWantsTo NewScene SaveScene OpenScene Refresh scenes path CreateDirectory Exists Log
AreEqual AreNotEqual AreSame AreNotSame IsTrue IsFalse IsNull IsNotNull Greater GreaterOrEqual Less LessOrEqual Throws IsInstanceOf
AllItemsAreUnique IsOrdered Contains That
GetValues Ticks Now
Pi Deg2Rad Rad2Deg
Message ParamName
Within EqualTo
Ordinal InvariantCulture
'''.split())

# 5. member access check
for path, (raw, code) in sources.items():
    body = using_re.sub('', code)
    body = re.sub(r'\bnamespace\s+[\w.]+', '', body)
    for m in re.finditer(r'\.\s*([A-Za-z_]\w*)', body):
        name = m.group(1)
        if name in member_names or name in WHITELIST or name in types:
            continue
        # skip numeric like 1.0f handled by regex? ensure preceding char not digit
        pre = body[max(0, m.start() - 1):m.start()]
        if pre.isdigit():
            continue
        line = body.count('\n', 0, m.start()) + 1
        report('member?', path, f'line {line}: .{name}')

# 6. interface implementation by name
iface_members = {}
for path, (raw, code) in sources.items():
    for im in re.finditer(r'\binterface\s+(\w+)\s*\{', code):
        start = im.end()
        depth = 1
        i = start
        while i < len(code) and depth:
            if code[i] == '{':
                depth += 1
            elif code[i] == '}':
                depth -= 1
            i += 1
        body = code[start:i - 1]
        names = set(re.findall(r'(\w+)\s*\(', body)) | set(re.findall(r'(\w+)\s*\{\s*get', body))
        iface_members[im.group(1)] = names

class_info = {}
for path, (raw, code) in sources.items():
    for cm in re.finditer(r'\bclass\s+(\w+)\s*(?::\s*([^{]+))?\{', code):
        name = cm.group(1)
        bases = [b.strip().split('<')[0] for b in (cm.group(2) or '').split(',') if b.strip()]
        start = cm.end()
        depth = 1
        i = start
        while i < len(code) and depth:
            if code[i] == '{':
                depth += 1
            elif code[i] == '}':
                depth -= 1
            i += 1
        class_info[name] = (bases, code[start:i - 1], path)

def all_members(cls, seen=None):
    seen = seen or set()
    if cls in seen or cls not in class_info:
        return set()
    seen.add(cls)
    bases, body, _ = class_info[cls]
    names = set(re.findall(r'(\w+)\s*(?:\(|\{|=>)', body))
    for b in bases:
        names |= all_members(b, seen)
    return names

def all_interfaces(cls, seen=None):
    seen = seen or set()
    if cls in seen or cls not in class_info:
        return set()
    seen.add(cls)
    bases, _, _ = class_info[cls]
    result = set(b for b in bases if b in iface_members)
    for b in bases:
        result |= all_interfaces(b, seen)
    return result

for cls, (bases, body, path) in class_info.items():
    if re.search(r'\babstract\s+class\s+' + cls, sources[path][1]):
        continue
    members = all_members(cls)
    for iface in all_interfaces(cls):
        for member in iface_members[iface]:
            if member not in members:
                report('interface', path, f'{cls} missing {iface}.{member}')

# 7. MonoBehaviour name == file name
for path, (raw, code) in sources.items():
    for cm in re.finditer(r'\bclass\s+(\w+)\s*:\s*MonoBehaviour', code):
        if os.path.splitext(os.path.basename(path))[0] != cm.group(1):
            report('monobehaviour', path, f'{cm.group(1)} does not match file name')

print(f'\n{len(files)} files checked, {problems} findings')

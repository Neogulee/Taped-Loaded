import os, re, sys
from collections import defaultdict
sys.path.insert(0, os.path.dirname(__file__))
from cscheck_strip import strip

ROOT = sys.argv[1]
sources = {}
for dirpath, dirnames, names in os.walk(ROOT):
    dirnames.sort()  # 컴퓨터마다 같은 순서로 읽는다(메시지·오탐 목록이 어디서나 같게)
    for name in sorted(names):
        if name.endswith('.cs'):
            p = os.path.join(dirpath, name)
            sources[p] = strip(open(p, encoding='utf-8').read())

def match_paren(s, i):
    """s[i] == '(' ; return index of matching ')'"""
    depth = 0
    for j in range(i, len(s)):
        c = s[j]
        if c in '([{':
            depth += 1
        elif c in ')]}':
            depth -= 1
            if depth == 0:
                return j
    return -1

GENERIC = re.compile(r'(\w)\s*<[\w\s,.\[\]?<>]*?>(?=\s*[\(\{\[\]\)\s,;.>=])')
def split_args(argstr):
    argstr = argstr.strip()
    if not argstr:
        return []
    # collapse generic argument lists so their commas do not count
    prev = None
    while prev != argstr:
        prev = argstr
        argstr = GENERIC.sub(r'\1', argstr)
    parts, depth, cur = [], 0, ''
    for c in argstr:
        if c in '([{':
            depth += 1
        elif c in ')]}':
            depth -= 1
        if c == ',' and depth == 0:
            parts.append(cur)
            cur = ''
        else:
            cur += c
    parts.append(cur)
    return parts

# declarations
decl = re.compile(r'\b(?:public|private|protected|internal)\s+(?:(?:static|virtual|override|abstract|sealed|readonly|new|unsafe|extern)\s+)*(?:([\w<>\[\],.? ]+?)\s+)?(\w+)\s*(?:<[^>()]*>)?\s*\(')
sigs = defaultdict(list)  # name -> list of (min, max, file)
classes = set()
for p, code in sources.items():
    for m in re.finditer(r'\b(class|struct)\s+(\w+)', code):
        classes.add(m.group(2))
    for m in decl.finditer(code):
        name = m.group(2)
        open_i = code.index('(', m.end() - 1)
        close_i = match_paren(code, open_i)
        params = split_args(code[open_i + 1:close_i])
        if params == ['']:
            params = []
        required = sum(1 for x in params if '=' not in x and not x.strip().startswith('params'))
        has_params = any(x.strip().startswith('params') for x in params)
        total = float('inf') if has_params else len(params)
        sigs[name].append((required, total, os.path.relpath(p, ROOT)))
    # interface members (no access modifier)
    for im in re.finditer(r'\binterface\s+\w+\s*\{', code):
        start = im.end(); depth = 1; i = start
        while depth and i < len(code):
            depth += code[i] == '{'; depth -= code[i] == '}'; i += 1
        body = code[start:i]
        for mm in re.finditer(r'\b(\w+)\s*\(([^()]*)\)\s*;', body):
            params = split_args(mm.group(2))
            if params == ['']:
                params = []
            sigs[mm.group(1)].append((len(params), len(params), os.path.relpath(p, ROOT)))

skip_receivers = ('Mathf.', 'Math.', 'GUILayout.', 'GUI.', 'string.', 'Assert.', 'CollectionAssert.', 'StringAssert.', 'Debug.',
                  'EditorSceneManager.', 'AssetDatabase.', 'Directory.', 'File.', 'Shader.', 'Sprite.', 'Quaternion.', 'Matrix4x4.',
                  'ColorUtility.', 'Input.', 'Enum.', 'Array.', 'Vector3.', 'Color.', 'GUILayoutUtility.')
bcl_names = {'Add', 'Clear', 'Contains', 'Remove', 'RemoveAt', 'Insert', 'ToArray', 'ToString', 'Equals', 'GetHashCode', 'Push', 'Pop',
             'Enqueue', 'Dequeue', 'Invoke', 'TryGetValue', 'Range', 'Min', 'Max', 'Clamp', 'Lerp', 'Next', 'Select', 'Where', 'Any', 'All',
             'Join', 'Format', 'AddRange', 'Label', 'Button', 'Space', 'Begin', 'End', 'Apply', 'Create', 'SetBase', 'Sqrt', 'Abs', 'Round'}
problems = 0
call = re.compile(r'(?<![\w])(new\s+)?((?:[\w]+\.)*)(\w+)\s*(?:<[\w\s,.\[\]]*>)?\s*\(')
keywords = {'if', 'for', 'foreach', 'while', 'switch', 'return', 'catch', 'using', 'lock', 'nameof', 'typeof', 'sizeof', 'default', 'checked', 'unchecked', 'base', 'this', 'throw', 'get', 'set', 'when'}
for p, code in sources.items():
    for m in call.finditer(code):
        is_new, recv, name = m.group(1), m.group(2), m.group(3)
        if name in keywords:
            continue
        # skip declarations: preceded by a type name
        before = code[max(0, m.start() - 60):m.start()]
        if re.search(r'(public|private|protected|internal|static|void|override|abstract|virtual)\s+[\w<>\[\],.? ]*$', before) and not is_new:
            continue
        if any(recv.endswith(r) or (recv + '.').endswith(r) for r in skip_receivers):
            continue
        if name not in sigs:
            continue
        if name in bcl_names and not is_new:
            continue
        open_i = code.index('(', m.end() - 1)
        close_i = match_paren(code, open_i)
        if close_i < 0:
            continue
        n = len(split_args(code[open_i + 1:close_i]))
        ok = any(lo <= n <= hi for lo, hi, _ in sigs[name])
        if not ok:
            line = code.count('\n', 0, m.start()) + 1
            print(f'[arity] {os.path.relpath(p, ROOT)}:{line} {name} called with {n} args; declared {sorted((a, b) for a, b, _ in sigs[name])}')
            problems += 1
print('arity findings:', problems)

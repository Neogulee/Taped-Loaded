import os, re, sys
ROOT = sys.argv[1]
sys.path.insert(0, os.path.dirname(__file__))
from cscheck_strip import strip  # noqa

rules = [
    ('System.Linq', r'\.(Select|Where|Any|All|Distinct|ToList|Concat|SelectMany|OrderBy|First|Last|Sum)\s*\('),
    ('System.Collections.Generic', r'\b(List|Dictionary|HashSet|Queue|Stack|IReadOnlyList|IReadOnlyDictionary|KeyValuePair|IEnumerable|IReadOnlyCollection)\s*<'),
    ('System', r'(?<![\w.])(Array\.|Math\.|ArgumentNullException|ArgumentException|ArgumentOutOfRangeException|InvalidOperationException|Action\b|Func\s*<|Enum\.|DateTime|IEquatable|MidpointRounding|StringComparison|Type\b)'),
    ('System.Globalization', r'\bCultureInfo\b'),
    ('NUnit.Framework', r'\[Test\]|\bAssert\.'),
]
unity_types = r'\b(MonoBehaviour|GameObject|Transform|Vector2|Vector3|Color|Color32|Mathf|Rect|GUI|GUILayout|GUIStyle|Camera|Sprite|SpriteRenderer|Texture2D|Material|Shader|Time|Screen|Font|Debug|Quaternion|Matrix4x4|ColorUtility|Input)\b'
problems = 0
for dirpath, dirnames, names in os.walk(ROOT):
    dirnames.sort()  # 컴퓨터마다 같은 순서로 읽는다(메시지·오탐 목록이 어디서나 같게)
    for name in sorted(names):
        if not name.endswith('.cs'):
            continue
        path = os.path.join(dirpath, name)
        raw = open(path, encoding='utf-8').read()
        code = strip(raw)
        usings = set(re.findall(r'^\s*using\s+([\w.]+)\s*;', code, re.M))
        body = re.sub(r'^\s*using\s+[\w.]+\s*;', '', code, flags=re.M)
        for ns, pattern in rules:
            m = re.search(pattern, body)
            if m and ns not in usings:
                line = body.count('\n', 0, m.start()) + 1
                print(f'[using] {os.path.relpath(path, ROOT)}:{line} uses {m.group(0)!r} without using {ns}')
                problems += 1
        if 'Domain' in path or 'Content' in path or ('App' in path and 'Presentation' not in path):
            m = re.search(r'\bUnityEngine\b', body)
            if m:
                print(f'[engine] {os.path.relpath(path, ROOT)} references UnityEngine'); problems += 1
        else:
            m = re.search(unity_types, body)
            if m and 'UnityEngine' not in usings and 'Tests' not in path:
                line = body.count('\n', 0, m.start()) + 1
                print(f'[using] {os.path.relpath(path, ROOT)}:{line} uses {m.group(0)} without using UnityEngine'); problems += 1
print('using findings:', problems)

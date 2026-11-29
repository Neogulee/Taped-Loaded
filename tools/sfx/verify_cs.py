#!/usr/bin/env python3
"""SoundBank.cs의 레시피와 크기 표가 recipes.py와 같은지 대조한다.

C# 레시피 메서드를 파이썬으로 옮겨 synth.py로 돌린 뒤, recipes.py의 같은 소리와 표본 하나하나를 비교한다.
Add(…)에 적은 크기·최소 간격·동시 개수도 recipes.SETTINGS와 비교한다. 모두 같으면 0, 다르면 1로 끝난다.

    python3 tools/sfx/verify_cs.py
    python3 tools/sfx/verify_cs.py 다른/경로/SoundBank.cs

옮기는 방식은 SoundBank.cs가 지금 쓰는 모양(이어 쓰는 .Tone/.Noise, float[] 배열, for 루프, var/float 지역 변수,
return)만 안다. 레시피를 새 모양으로 쓰면 여기도 같이 고친다.
"""
import pathlib
import re
import sys

import numpy as np

HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import recipes  # noqa: E402
from synth import Synth, SINE, SQUARE, TRIANGLE, SAW, NOISE  # noqa: E402

DEFAULT = HERE.parent.parent / "Assets" / "Scripts" / "Presentation" / "Audio" / "SoundBank.cs"
NOTES = ("C4", "Eb4", "G4", "C5", "D5", "E5", "F5", "G5", "C6", "E6", "G6", "C7")


def snake(name):
    return re.sub(r"(?<!^)(?=[A-Z])", "_", name).lower()


def translate(code):
    code = re.sub(r"(\d+(?:\.\d+)?)f\b", r"\1", code)
    code = code.replace("new SoundSynth(", "Synth(")
    for cs, py in (("Wave.Sine", "SINE"), ("Wave.Square", "SQUARE"), ("Wave.Triangle", "TRIANGLE"), ("Wave.Saw", "SAW")):
        code = code.replace(cs, py)
    code = code.replace(".Tone(", ".tone(").replace(".Noise(", ".noise(")
    code = re.sub(r"\b(\w+):\s", lambda m: snake(m.group(1)) + "=", code)
    return re.sub(r"(\w+)\.Length", r"len(\1)", code)


def to_python(name, text):
    lines = [l.strip() for l in text.strip().split("\n") if l.strip() and not l.strip().startswith("//")]
    joined = []
    for line in lines:
        if line.startswith(".") and joined:
            joined[-1] += line
        else:
            joined.append(line)

    out = [f"def {snake(name)}():"]
    if joined[0].startswith("=>"):
        out.append("    return " + translate(joined[0][2:].strip().rstrip(";")) + ".render()")
        return "\n".join(out)

    indent = 1
    for line in joined:
        if line == "{":
            continue
        if line == "}":
            indent -= 1
            continue
        pad = "    " * indent
        m = re.match(r"for \(int (\w+) = 0; \1 < (.+); \1\+\+\)", line)
        if m:
            out.append(f"{pad}for {m.group(1)} in range({translate(m.group(2))}):")
            indent += 1
            continue
        m = re.match(r"float\[\] (\w+) = \{(.*)\};", line)
        if m:
            out.append(f"{pad}{m.group(1)} = [{translate(m.group(2))}]")
            continue
        m = re.match(r"(?:var|float) (\w+) = (.*);", line)
        if m:
            out.append(f"{pad}{m.group(1)} = {translate(m.group(2))}")
            continue
        m = re.match(r"return (.*);", line)
        if m:
            out.append(f"{pad}return ({translate(m.group(1))}).render()")
            continue
        out.append(pad + translate(line.rstrip(";")))
    return "\n".join(out)


def main():
    path = pathlib.Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT
    source = path.read_text(encoding="utf-8")
    body = source[source.index("// ───────────────────────── 전투"):]

    translated = {}
    pattern = r"private static SoundSynth (\w+)\(\)(.*?)(?=\n        /// |\n        private static SoundSynth |\n    }\n}\s*$)"
    for match in re.finditer(pattern, body, re.S):
        code = to_python(match.group(1), match.group(2))
        env = {"Synth": Synth, "SINE": SINE, "SQUARE": SQUARE, "TRIANGLE": TRIANGLE, "SAW": SAW, "NOISE": NOISE}
        env.update({note: getattr(recipes, note) for note in NOTES})
        try:
            exec(code, env)
        except Exception as error:  # 옮긴 코드가 파이썬으로 안 돌면 그 코드를 보여 준다
            print(f"옮기지 못함 {match.group(1)}: {error}\n{code}")
            return 1
        translated[snake(match.group(1))] = env[snake(match.group(1))]

    problems = 0
    for name, recipe in recipes.ALL.items():
        if name not in translated:
            print("C#에 없음:", name)
            problems += 1
            continue
        a, b = recipe(), translated[name]()
        if len(a) != len(b) or np.max(np.abs(a - b)) > 1e-6:
            n = min(len(a), len(b))
            print(f"소리가 다름: {name} (길이 {len(a)} / {len(b)}, 최대 차 {np.max(np.abs(a[:n] - b[:n])):.4f})")
            problems += 1
    for name in translated:
        if name not in recipes.ALL:
            print("파이썬에 없음:", name)
            problems += 1

    seen = set()
    for match in re.finditer(r"Add\(Sfx\.(\w+), (\w+)\(\), ([\d.]+)f, ([\d.]+)f, (\d+)\);", source):
        name = snake(match.group(1))
        seen.add(name)
        if snake(match.group(2)) != name:
            print(f"레시피 짝이 다름: Sfx.{match.group(1)} ← {match.group(2)}()")
            problems += 1
        cs = (float(match.group(3)), float(match.group(4)), int(match.group(5)))
        py = recipes.SETTINGS.get(name)
        if py is None or any(abs(x - y) > 1e-9 for x, y in zip(cs, py)):
            print(f"크기 표가 다름: {name} C# {cs} / 파이썬 {py}")
            problems += 1
    for name in set(recipes.SETTINGS) - seen:
        print("Add가 없음:", name)
        problems += 1

    print(f"소리 {len(recipes.ALL)}개 대조, 문제 {problems}개.")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())

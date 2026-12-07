#!/usr/bin/env python3
"""부품 한 개를 시작 총에 붙였을 때의 변화를 표로 뽑는다(밸런스 메모용 어림).

    python3 tools/balance/part_audit.py            # 마크다운 표
    python3 tools/balance/part_audit.py --sort dps # DPS 배율 순

C# 컴파일러가 없어서 BuiltInParts.cs를 글자로 읽고 계산식을 파이썬으로 다시 쓴 것이다.
- 굴림 수치는 범위의 가운데 값.
- 스탯 = (기본 + 고정값 합) × (1 + 비율 합) × 배수 곱 (StatSheet.Evaluate와 같다). 범위 제한(StatLimits)은 안 한다.
- 예상 DPS는 R-28과 같이 한 마리 기준: 탄 피해 × 탄 수 × 연사 × 치명 기대값 × (1 + 폭발 비율) + 화상.
  연쇄 전기, 관통·튕김, 둔화·밀치기, 강해지는 탄(숯·압력솥·태엽), 멀티탭·고무 패킹 조건은 넣지 않는다.
  탄 수는 퍼짐과 상관없이 모두 맞는다고 친다(믹서기 칼날 300°도).
- "뜨거운 총"은 식힘 20에 초당 열 24(25초 뒤 과열)인 가상의 총이다. 부품의 열 변화를 비율로 옮겨 과열 시간을 본다.
게임의 실제 숫자와 다르면 게임 쪽(미리보기)이 맞다. 계산식이 바뀌면 이 파일도 고친다.
"""
import argparse
import os
import re

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
PARTS = os.path.join(ROOT, "Assets", "Scripts", "Content", "BuiltInParts.cs")

# BuiltInGuns.JunkGun
BASE = dict(Damage=18, FireRate=1.2, ProjectileCount=1, PatternSpread=0, ProjectileSpeed=18, Range=10,
            ProjectileRadius=0.125, HeatPerShot=14, HeatCapacity=100, CoolingRate=20, WeightCapacity=5,
            CritChance=0, CritMultiplier=2)
# BuiltInRarities: 이름, 값 배율
RARITY = dict(common=("흔함", 1.0), uncommon=("드묾", 1.3), rare=("희귀", 1.8), legendary=("전설", 2.6))
SHOP_RATIO, SELL_RATIO = 0.6, 1 / 3  # EconomyRules
# BuiltInParts.Flamethrower()
FLAME_MULTIPLY = dict(FireRate=8, Damage=1 / 7, ProjectileSpeed=0.5, ProjectileRadius=2.5, HeatPerShot=0.125)
FLAME_FLAT = dict(Pierce=3)
HOT_HEAT = 24.0
# GunStatInfo.DisplayStep: 보이는 한 칸(R-42). Points(stat, n)은 n × 칸이다.
STEP = dict(FireRate=0.1, ProjectileRadius=1 / 64, MalfunctionChance=0.01, CritChance=0.01, CritMultiplier=0.01,
            HeatDamageBonus=0.01, OverheatBurstBonus=0.01, BigShotBonus=0.01, OverheatRecover=0.01)
# 예상 DPS에 안 드는 고정값 스탯(메모 칸에 적는다)
UNCOUNTED_STATS = [("Pierce", "관통"), ("Bounce", "적 튕김"), ("WallBounce", "벽 튕김"), ("Homing", "유도"),
                   ("HeatDamageBonus", "뜨거울수록 피해"), ("OverheatBurstBonus", "과열 뒤 탄"), ("BigShotBonus", "4발마다 큰 탄"),
                   ("OverheatRecover", "과열 풀리는 열")]


def split_args(text):
    out, depth, cur, quoted = [], 0, "", False
    for ch in text:
        if ch == '"':
            quoted = not quoted
        if not quoted:
            if ch == "(":
                depth += 1
            elif ch == ")":
                depth -= 1
            elif ch == "," and depth == 0:
                out.append(cur.strip())
                cur = ""
                continue
        cur += ch
    out.append(cur.strip())
    return out


def part_calls(src):
    for m in re.finditer(r"(\w+) = Part\(", src):
        i = j = m.end()
        depth = 1
        while depth:
            depth += {"(": 1, ")": -1}.get(src[j], 0)
            j += 1
        yield split_args(src[i:j - 1])


def num(text):
    return float(text.rstrip("f"))


def mid(a, b=None):
    return num(a) if b is None else (num(a) + num(b)) / 2


class Part:
    def __init__(self, args):
        self.id = args[0].strip('"')
        self.name = args[1].strip('"')
        self.weight = num(args[3])
        self.base_price = int(args[4])
        self.tags = re.findall(r"PartTag\.(\w+)", args[5])
        self.benefits, self.drawbacks = args[6], args[7]
        self.rarity = args[8]
        self.flat, self.pct, self.mul = {}, {}, {}
        self.explode = self.burn = self.burn_duration = 0.0
        self.notes = []
        for text in (self.benefits, self.drawbacks):
            self._read(text)
        for stat, label in UNCOUNTED_STATS:
            value = self.flat.get(stat, 0) - (FLAME_FLAT.get(stat, 0) if "화염 방사" in self.notes else 0)
            if value:
                self.notes.append(f"{label} +{value:g}")

    def _read(self, text):
        for stat, a, b in re.findall(r"Points\(GunStat\.(\w+), (-?\d+)(?:, (-?\d+))?\)", text):
            step = STEP.get(stat, 1.0)
            v = (int(a) + int(b or a)) / 2 * step
            self.flat[stat] = self.flat.get(stat, 0) + v
        for op, stat, a, b in re.findall(r"(Percent|Flat|Times)\(GunStat\.(\w+), ([-\d.]+f)(?:, ([-\d.]+f))?\)", text):
            v = mid(a, b or None)
            if op == "Flat":
                self.flat[stat] = self.flat.get(stat, 0) + v
            elif op == "Percent":
                self.pct[stat] = self.pct.get(stat, 0) + v
            else:
                self.mul[stat] = self.mul.get(stat, 1) * v
        # 적중 효과는 모두 고정값이다(R-71): Explode(비율, 반경), Burn(비율, 시간), Chain(확률, 횟수, 거리, 비율), Slow(비율, 시간)
        for a, r in re.findall(r"Explode\(([\d.]+f), ([\d.]+f)\)", text):
            self.explode += num(a)
            self.notes.append(f"폭발 {num(a) * 100:.0f}%")
        for a, d in re.findall(r"Burn\(([\d.]+f), ([\d.]+f)\)", text):
            self.burn = max(self.burn, num(a))
            self.burn_duration = max(self.burn_duration, num(d))
            self.notes.append(f"화상 {num(a) * 100:.0f}%/초·{num(d):g}초")
        for a, jumps, _rng, ratio in re.findall(r"Chain\(([\d.]+f), (\d+), ([\d.]+f), ([\d.]+f)\)", text):
            self.notes.append(f"연쇄 {num(a) * 100:.0f}%·{jumps}번·{num(ratio) * 100:.0f}%")
        for a, d in re.findall(r"Slow\(([\d.]+f), ([\d.]+f)\)", text):
            self.notes.append(f"둔화 {num(a) * 100:.0f}%·{num(d):g}초")
        for a in re.findall(r"Knockback\(([\d.]+f)\)", text):
            self.notes.append(f"밀치기 {num(a):g}칸")
        if "PerOtherTag" in text:
            self.notes.append("다른 같은 태그마다(조건)")
        if "IfOthersAtMost" in text:
            self.notes.append("다른 부품 적을 때만(조건)")
        if "Flamethrower" in text:
            for stat, v in FLAME_MULTIPLY.items():
                self.mul[stat] = self.mul.get(stat, 1) * v
            for stat, v in FLAME_FLAT.items():
                self.flat[stat] = self.flat.get(stat, 0) + v
            self.notes.append("화염 방사")

    def stat(self, name):
        factor = max(0.0, 1 + self.pct.get(name, 0))
        return (BASE.get(name, 0) + self.flat.get(name, 0)) * factor * self.mul.get(name, 1)

    @staticmethod
    def dps(stat, explode=0.0, burn=0.0, burn_duration=0.0):
        hit = stat("Damage") * (1 + min(1.0, stat("CritChance")) * (stat("CritMultiplier") - 1))
        rate = stat("FireRate")
        bullets = hit * round(stat("ProjectileCount")) * rate
        return bullets * (1 + explode) + hit * burn * min(1.0, rate * burn_duration)

    def row(self):
        base = lambda s: BASE.get(s, 0)
        dps_ratio = self.dps(self.stat, self.explode, self.burn, self.burn_duration) / self.dps(base)
        heat0 = base("HeatPerShot") * base("FireRate")
        heat1 = self.stat("HeatPerShot") * self.stat("FireRate")
        balance = HOT_HEAT * heat1 / heat0 - self.stat("CoolingRate")
        hot = self.stat("HeatCapacity") / balance if balance > 0 else float("inf")
        value = round(self.base_price * RARITY[self.rarity][1])
        return dict(name=self.name, rarity=RARITY[self.rarity][0], tags="·".join(self.tags), weight=self.weight,
                    value=value, shop=round(value * SHOP_RATIO), dps=dps_ratio, heat=heat1 - heat0,
                    cooling=self.stat("CoolingRate") - base("CoolingRate"), hot=hot, notes=", ".join(self.notes))


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--sort", choices=["dps", "heat", "value"], help="이 열로 내림차순 정렬")
    args = parser.parse_args()

    with open(PARTS, encoding="utf-8") as f:
        rows = [Part(a).row() for a in part_calls(f.read())]
    if args.sort:
        rows.sort(key=lambda r: r[args.sort], reverse=True)

    heat = BASE["HeatPerShot"] * BASE["FireRate"]
    print(f"부품 {len(rows)}종, 시작 총(피해 {BASE['Damage']:g}, 공속 {BASE['FireRate'] * 10:g}, 발당 열기 {BASE['HeatPerShot']:g} → 초당 {heat:g}, 식힘 {BASE['CoolingRate']:g}) 기준.\n")
    print("| 부품 | 희귀도 | 태그 | 무게 | 값(상점) | DPS 배율 | 초당 열 | 식힘 | 뜨거운 총 25초 → | 계산에 안 든 것 |")
    print("|---|---|---|---|---|---|---|---|---|---|")
    for r in rows:
        hot = "과열 없음" if r["hot"] == float("inf") else f"{r['hot']:.0f}초"
        print(f"| {r['name']} | {r['rarity']} | {r['tags']} | {r['weight']:g} | {r['value']}({r['shop']}) | ×{r['dps']:.2f} "
              f"| {r['heat']:+.1f} | {r['cooling']:+.0f} | {hot} | {r['notes']} |")


if __name__ == "__main__":
    main()

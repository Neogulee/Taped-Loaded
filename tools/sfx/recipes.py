"""효과음 레시피의 파이썬 판. Assets/Scripts/Presentation/Audio/SoundBank.cs와 숫자 하나까지 같아야 한다.

소리를 바꿀 때: 여기서 고쳐 preview.py로 들어 보고 → 같은 숫자를 SoundBank.cs에 옮기고 → verify_cs.py로 대조한다.
함수 이름은 Sfx 이름을 snake_case로 쓴 것이다(ShotLight → shot_light).
"""
from synth import Synth, SINE, SQUARE, TRIANGLE, SAW, NOISE

C4, E4, G4 = 261.63, 329.63, 392.00
Eb4 = 311.13
C5, D5, E5, F5, G5, A5, B5 = 523.25, 587.33, 659.25, 698.46, 783.99, 880.0, 987.77
C6, E6, G6, C7 = 1046.5, 1318.5, 1568.0, 2093.0


def shot_light():
    s = Synth(11)
    s.tone(SQUARE, 0, 0.05, 1400, 600, 0.45, curve=2.5, lowpass=4000)
    s.noise(0, 0.022, 9000, 6000, 0.3, curve=2)
    s.tone(SINE, 0, 0.035, 420, 220, 0.25, curve=2)
    return s.render()


def shot():
    s = Synth(12)
    s.tone(SQUARE, 0, 0.085, 950, 260, 0.55, curve=2.2, lowpass=3500)
    s.noise(0, 0.045, 7000, 2500, 0.4, curve=2)
    s.tone(SINE, 0, 0.06, 240, 110, 0.35, curve=2)
    return s.render()


def shot_heavy():
    s = Synth(13)
    s.tone(SQUARE, 0, 0.17, 520, 110, 0.5, curve=2.0, lowpass=2500)
    s.noise(0, 0.14, 5000, 500, 0.55, curve=1.8)
    s.tone(SINE, 0, 0.16, 150, 48, 0.7, curve=1.6)
    return s.render()


def enemy_shot():
    s = Synth(14)
    s.tone(TRIANGLE, 0, 0.11, 560, 300, 0.7, curve=1.8)
    s.noise(0, 0.03, 4000, 2500, 0.2)
    return s.render()


def hit():
    s = Synth(15)
    s.noise(0, 0.028, 8000, 3500, 0.55, curve=2.5)
    s.tone(SINE, 0, 0.035, 1900, 1400, 0.4, curve=2.5)
    return s.render()


def crit():
    s = Synth(16)
    s.tone(SINE, 0, 0.14, 2650, 2600, 0.5, curve=3)
    s.tone(SINE, 0, 0.1, 3970, 3950, 0.3, curve=3)
    s.tone(TRIANGLE, 0, 0.05, 1320, 1300, 0.25, curve=2)
    s.noise(0, 0.015, 9000, 7000, 0.3)
    return s.render()


def kill():
    s = Synth(17)
    s.noise(0, 0.13, 4200, 700, 0.6, curve=1.6)
    s.tone(SQUARE, 0, 0.15, 420, 70, 0.35, curve=1.8, lowpass=3000)
    s.tone(SINE, 0.01, 0.06, 760, 740, 0.22, curve=2.5)
    s.tone(SINE, 0.03, 0.05, 1180, 1150, 0.18, curve=2.5)
    return s.render()


def kill_big():
    s = Synth(18)
    s.noise(0, 0.5, 3200, 140, 0.7, curve=1.5)
    s.tone(SQUARE, 0, 0.42, 300, 38, 0.35, curve=1.6, lowpass=2500)
    s.tone(SINE, 0, 0.45, 120, 34, 0.75, curve=1.4)
    s.tone(SINE, 0.05, 0.12, 820, 800, 0.2, curve=2.5)
    s.tone(SINE, 0.11, 0.1, 1240, 1210, 0.16, curve=2.5)
    return s.render()


def boom():
    s = Synth(19)
    s.noise(0, 0.42, 3600, 170, 0.8, curve=1.8)
    s.tone(SINE, 0, 0.36, 96, 38, 0.75, curve=1.5)
    s.noise(0, 0.05, 9000, 5000, 0.25)
    return s.render()


def zap():
    s = Synth(20)
    s.tone(SAW, 0, 0.13, 950, 620, 0.5, curve=1.4, jitter_hz=190, jitter_depth=0.55)
    s.tone(SQUARE, 0, 0.1, 1900, 1240, 0.18, curve=1.6, jitter_hz=230, jitter_depth=0.6)
    s.noise(0, 0.07, 10000, 8000, 0.18)
    return s.render()


def bounce():
    s = Synth(21)
    s.tone(SINE, 0, 0.1, 250, 520, 0.7, curve=1.5, vibrato_hz=38, vibrato_depth=0.12)
    s.tone(TRIANGLE, 0, 0.06, 500, 1040, 0.15, curve=2)
    return s.render()


def hurt():
    s = Synth(22)
    s.tone(SINE, 0, 0.24, 190, 55, 0.45, curve=1.6)
    s.tone(SQUARE, 0, 0.2, 240, 110, 0.4, curve=1.5, lowpass=2500)
    s.noise(0, 0.12, 3000, 500, 0.5, curve=1.6)
    return s.render()


def overheat():
    s = Synth(23)
    s.noise(0, 0.6, 9500, 5200, 0.55, attack=0.02, curve=1.3)
    s.tone(SINE, 0, 0.32, 760, 300, 0.25, curve=1.5)
    s.noise(0.02, 0.4, 3000, 1200, 0.2, curve=1.5, lowpass=2500)
    return s.render()


def jam():
    s = Synth(24)
    s.tone(SQUARE, 0, 0.045, 170, 120, 0.5, curve=2, lowpass=1500)
    s.noise(0, 0.02, 5000, 3000, 0.4)
    s.tone(SQUARE, 0.08, 0.05, 140, 100, 0.5, curve=2, lowpass=1500)
    s.noise(0.08, 0.02, 4500, 2500, 0.4)
    return s.render()


def pickup():
    s = Synth(25)
    s.tone(TRIANGLE, 0, 0.045, C6, C6, 0.5, curve=1.3)
    s.tone(SINE, 0.035, 0.07, G6, G6, 0.5, curve=1.8)
    s.tone(SINE, 0.035, 0.05, G6 * 2, G6 * 2, 0.08, curve=2.5)
    return s.render()


def alarm():
    s = Synth(26)
    for k in range(3):
        s.tone(SQUARE, k * 0.2, 0.1, 620, 640, 0.45, attack=0.005, curve=0.6, lowpass=2500)
        s.tone(SQUARE, k * 0.2 + 0.1, 0.1, 830, 850, 0.45, attack=0.005, curve=0.6, lowpass=2500)
    return s.render()


def confirm():
    s = Synth(27)
    s.tone(SINE, 0, 0.05, 880, 880, 0.5, curve=1.8)
    s.tone(SINE, 0.04, 0.07, 1320, 1320, 0.5, curve=2.2)
    s.tone(TRIANGLE, 0, 0.04, 1760, 1760, 0.12, curve=2)
    return s.render()


def denied():
    s = Synth(28)
    s.tone(SQUARE, 0, 0.075, 150, 145, 0.5, attack=0.004, curve=0.8, lowpass=1600)
    s.tone(SQUARE, 0.095, 0.1, 118, 112, 0.5, attack=0.004, curve=1.0, lowpass=1600)
    return s.render()


def attach():
    s = Synth(29)
    # 테이프 찢는 소리: 거친 잡음을 무작위로 끊어 낸다
    s.noise(0, 0.24, 7000, 2600, 0.75, attack=0.01, curve=0.9, grain_hz=75, grain_depth=0.85, lowpass=7000)
    s.noise(0, 0.2, 2200, 1200, 0.25, attack=0.01, curve=1.0, grain_hz=40, grain_depth=0.6)
    # 탁 붙는 소리
    s.tone(SQUARE, 0.23, 0.025, 1800, 900, 0.3, curve=2)
    s.tone(SINE, 0.23, 0.06, 320, 170, 0.45, curve=1.8)
    return s.render()


def bag():
    s = Synth(30)
    s.noise(0, 0.13, 1800, 700, 0.6, attack=0.006, curve=1.5, lowpass=2200)
    s.tone(SINE, 0, 0.09, 230, 150, 0.35, curve=1.8)
    return s.render()


def coin():
    s = Synth(31)
    s.noise(0, 0.05, 3200, 1200, 0.3, curve=2)
    s.tone(SINE, 0.02, 0.07, G6, G6, 0.45, curve=2)
    s.tone(SINE, 0.08, 0.28, C7, C7, 0.5, curve=2.5)
    s.tone(TRIANGLE, 0.08, 0.2, C7 * 2, C7 * 2, 0.08, curve=3)
    return s.render()


def buy():
    s = Synth(32)
    s.tone(SINE, 0, 0.06, E6, E6, 0.45, curve=2)
    s.tone(SINE, 0.05, 0.07, G6, G6, 0.45, curve=2)
    s.tone(SINE, 0.1, 0.3, C7, C7, 0.5, curve=2.5)
    s.tone(TRIANGLE, 0.1, 0.22, C6, C6, 0.18, curve=2)
    s.noise(0, 0.03, 6000, 4000, 0.15)
    return s.render()


def reroll():
    s = Synth(33)
    for k, f in enumerate((2400, 3300, 4400)):
        s.noise(k * 0.05, 0.03, f, f * 0.7, 0.45, curve=2)
    s.tone(TRIANGLE, 0, 0.16, 420, 1250, 0.3, curve=1.2)
    return s.render()


def reinforce():
    s = Synth(34)
    for k, m in enumerate((1.0, 1.12)):
        t = k * 0.13
        s.noise(t, 0.012, 7000, 5000, 0.35)
        s.tone(SINE, t, 0.26, 523 * m, 520 * m, 0.45, curve=3)
        s.tone(SINE, t, 0.18, 1307 * m, 1300 * m, 0.3, curve=3)
        s.tone(SINE, t, 0.12, 2271 * m, 2260 * m, 0.2, curve=3)
    return s.render()


def reward():
    s = Synth(35)
    for k, f in enumerate((C6, E6, G6)):
        s.tone(TRIANGLE, k * 0.075, 0.14, f, f, 0.45, curve=1.6)
    s.tone(TRIANGLE, 0.225, 0.32, C7, C7, 0.45, curve=2)
    s.tone(SINE, 0.225, 0.32, C6, C6, 0.2, curve=2)
    return s.render()


def clear():
    s = Synth(36)
    for k, f in enumerate((C5, E5, G5)):
        s.tone(TRIANGLE, k * 0.1, 0.12, f, f, 0.4, curve=1.2)
        s.tone(SQUARE, k * 0.1, 0.12, f, f, 0.15, curve=1.2, lowpass=3000)
    s.tone(TRIANGLE, 0.3, 0.42, C6, C6, 0.4, curve=1.5)
    s.tone(SQUARE, 0.3, 0.42, C6, C6, 0.15, curve=1.5, lowpass=3000)
    s.tone(TRIANGLE, 0.3, 0.42, C5, C5, 0.35, curve=1.5)
    s.tone(TRIANGLE, 0, 0.3, C4, C4, 0.3, curve=1.0)
    return s.render()


def victory():
    s = Synth(37)
    notes = [(0.0, G5, 0.12), (0.12, G5, 0.12), (0.24, G5, 0.12), (0.36, E5, 0.36),
             (0.72, F5, 0.12), (0.84, F5, 0.12), (0.96, F5, 0.12), (1.08, D5, 0.36),
             (1.44, C6, 0.7)]
    for t, f, d in notes:
        s.tone(TRIANGLE, t, d, f, f, 0.38, curve=1.0, attack=0.005)
        s.tone(SQUARE, t, d, f, f, 0.14, curve=1.0, attack=0.005, lowpass=3000)
        s.tone(TRIANGLE, t, d, f / 2, f / 2, 0.3, curve=1.0, attack=0.005)
    s.tone(TRIANGLE, 1.44, 0.7, E5, E5, 0.2, curve=1.4)
    s.tone(TRIANGLE, 1.44, 0.7, G5, G5, 0.2, curve=1.4)
    return s.render()


def defeat():
    s = Synth(38)
    for t, f, d in ((0.0, G4, 0.28), (0.28, Eb4, 0.28), (0.56, C4, 0.75)):
        s.tone(TRIANGLE, t, d, f, f * 0.995, 0.5, attack=0.01, curve=1.2, vibrato_hz=5.5, vibrato_depth=0.012)
        s.tone(SQUARE, t, d, f / 2, f / 2 * 0.99, 0.18, attack=0.01, curve=1.2, lowpass=900)
    return s.render()


ALL = {
    "shot_light": shot_light, "shot": shot, "shot_heavy": shot_heavy, "enemy_shot": enemy_shot,
    "hit": hit, "crit": crit, "kill": kill, "kill_big": kill_big, "boom": boom, "zap": zap,
    "bounce": bounce, "hurt": hurt, "overheat": overheat, "jam": jam, "pickup": pickup,
    "alarm": alarm, "confirm": confirm, "denied": denied, "attach": attach, "bag": bag,
    "coin": coin, "buy": buy, "reroll": reroll, "reinforce": reinforce, "reward": reward,
    "clear": clear, "victory": victory, "defeat": defeat,
}


# SoundBank.Add(이름, 레시피, 크기, 최소 간격(초), 동시 개수)와 같은 표.
SETTINGS = {
    "shot_light": (0.15, 0.045, 6), "shot": (0.17, 0.045, 6), "shot_heavy": (0.44, 0.06, 4),
    "enemy_shot": (0.2, 0.06, 4), "hit": (0.11, 0.035, 3), "crit": (0.24, 0.06, 3),
    "kill": (0.28, 0.045, 4), "kill_big": (0.61, 0.1, 2), "boom": (0.56, 0.07, 4),
    "zap": (0.2, 0.06, 3), "bounce": (0.24, 0.06, 3), "hurt": (0.8, 0.1, 1),
    "overheat": (0.2, 0.15, 2), "jam": (0.75, 0.15, 2), "pickup": (0.12, 0.03, 4),
    "alarm": (0.18, 0.5, 1),
    "confirm": (0.28, 0.03, 2), "denied": (0.49, 0.05, 2), "attach": (0.47, 0.05, 2),
    "bag": (0.54, 0.05, 2), "coin": (0.26, 0.05, 3), "buy": (0.29, 0.05, 2),
    "reroll": (0.59, 0.05, 2), "reinforce": (0.53, 0.05, 2), "reward": (0.48, 0.1, 1),
    "clear": (0.8, 0.2, 1), "victory": (0.8, 0.2, 1), "defeat": (0.8, 0.2, 1),
}

# SfxPlayer.MasterVolume
MASTER_VOLUME = 0.8

# 크기를 맞출 때 쓴 목표(사람 귀 기준 A 가중 크기, 앞 200ms, dBFS). 자주 나는 소리일수록 작게.
# preview.py가 이 목표에 맞는 크기를 제안한다(SETTINGS의 크기는 이 제안을 0.8 이하로 자른 값).
TARGET_LOUDNESS = {
    "shot_light": -31, "shot": -30, "shot_heavy": -27, "enemy_shot": -30,
    "hit": -33, "crit": -28, "kill": -27, "kill_big": -21, "boom": -23, "zap": -28,
    "bounce": -30, "hurt": -18, "overheat": -25, "jam": -24, "pickup": -29, "alarm": -21,
    "confirm": -23, "denied": -22, "attach": -20, "bag": -23, "coin": -21, "buy": -20,
    "reroll": -22, "reinforce": -21, "reward": -19, "clear": -18, "victory": -18, "defeat": -18,
}

# 미리듣기 목록에 쓰는 한국어 이름.
LABELS = {
    "shot_light": "총(약한 탄)", "shot": "총(보통)", "shot_heavy": "총(센 탄)", "enemy_shot": "적 탄",
    "hit": "맞음", "crit": "치명타", "kill": "로봇 부서짐", "kill_big": "엘리트·보스 부서짐", "boom": "폭발",
    "zap": "전기 연쇄", "bounce": "벽 튕김", "hurt": "플레이어 다침", "overheat": "과열", "jam": "총 걸림",
    "pickup": "잡동사니 줍기", "alarm": "엘리트 경보", "confirm": "확인", "denied": "거절(고철 부족)",
    "attach": "부품 붙이기(테이프)", "bag": "가방에 넣기", "coin": "고철 얻기", "buy": "사기", "reroll": "리롤",
    "reinforce": "보강", "reward": "보상 뜸", "clear": "스테이지 클리어", "victory": "승리", "defeat": "패배",
}

assert set(SETTINGS) == set(ALL) == set(TARGET_LOUDNESS) == set(LABELS)

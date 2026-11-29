"""Assets/Scripts/Presentation/Audio/SoundSynth.cs와 같은 계산의 파이썬 판.

소리를 Unity 없이 미리 들어 보고 다듬는 데 쓴다. 한쪽 계산을 바꾸면 다른 쪽도 똑같이 바꾼다
(파형, 지수 음높이, attack + 거듭제곱 포락선, 한 극 저역 필터, 잡음·jitter·grain의 xorshift32 씨앗, 0.9로 맞추기).
필요한 것: numpy, scipy.
"""
import numpy as np
from scipy.signal import lfilter

SR = 44100
SINE, SQUARE, TRIANGLE, SAW, NOISE = range(5)
TARGET_PEAK = 0.9


class XorShift:
    def __init__(self, seed):
        self.x = seed & 0xFFFFFFFF or 1

    def next_signed(self):
        x = self.x
        x ^= (x << 13) & 0xFFFFFFFF
        x ^= x >> 17
        x ^= (x << 5) & 0xFFFFFFFF
        self.x = x
        return ((x >> 8) * (1.0 / 16777216.0)) * 2.0 - 1.0

    def draws(self, n):
        return np.array([self.next_signed() for _ in range(n)], dtype=np.float64)


class Synth:
    def __init__(self, seed=1):
        self.seed = seed
        self.layers = []

    def tone(self, wave, start, duration, f_from, f_to, volume, attack=0.002, curve=2.0, duty=0.5,
             vibrato_hz=0.0, vibrato_depth=0.0, jitter_hz=0.0, jitter_depth=0.0,
             lowpass=0.0, grain_hz=0.0, grain_depth=0.0):
        self.layers.append(dict(wave=wave, start=start, duration=duration, f_from=f_from, f_to=f_to,
                                volume=volume, attack=attack, curve=curve, duty=duty,
                                vibrato_hz=vibrato_hz, vibrato_depth=vibrato_depth,
                                jitter_hz=jitter_hz, jitter_depth=jitter_depth,
                                lowpass=lowpass, grain_hz=grain_hz, grain_depth=grain_depth))
        return self

    def noise(self, start, duration, f_from, f_to, volume, **kw):
        return self.tone(NOISE, start, duration, f_from, f_to, volume, **kw)

    def _seed_for(self, index):
        s = (self.seed * 2654435761 + (index + 1) * 40503) & 0xFFFFFFFF
        return s or 1

    def render(self):
        total = 0
        for L in self.layers:
            total = max(total, int(round(L["start"] * SR)) + int(round(L["duration"] * SR)))
        out = np.zeros(total, dtype=np.float64)
        for index, L in enumerate(self.layers):
            begin = int(round(L["start"] * SR))
            count = int(round(L["duration"] * SR))
            if count <= 0:
                continue
            s = self._seed_for(index)
            noise_rng = XorShift(s)
            jitter_rng = XorShift(s ^ 0x9E3779B9)
            grain_rng = XorShift(s ^ 0x85EBCA6B)
            i = np.arange(count, dtype=np.float64)
            t01 = i / count
            freq = L["f_from"] * np.power(L["f_to"] / L["f_from"], t01)
            if L["vibrato_depth"] > 0:
                freq = freq * (1.0 + L["vibrato_depth"] * np.sin(2 * np.pi * L["vibrato_hz"] * i / SR))
            if L["jitter_depth"] > 0 and L["jitter_hz"] > 0:
                jphase = np.cumsum(np.full(count, L["jitter_hz"] / SR))
                jidx = np.floor(jphase).astype(int)
                jvals = jitter_rng.draws(jidx.max() + 1)
                freq = freq * (1.0 + L["jitter_depth"] * jvals[jidx])
            phase = np.cumsum(freq / SR)
            frac = phase - np.floor(phase)
            w = L["wave"]
            if w == SINE:
                x = np.sin(2 * np.pi * frac)
            elif w == SQUARE:
                x = np.where(frac < L["duty"], 1.0, -1.0) + (1.0 - 2.0 * L["duty"])  # 평균 0
            elif w == TRIANGLE:
                x = 1.0 - 4.0 * np.abs(frac - 0.5)
            elif w == SAW:
                x = 2.0 * frac - 1.0
            else:
                idx = np.floor(phase).astype(int)
                vals = noise_rng.draws(idx.max() + 1)
                x = vals[idx]
            if L["lowpass"] > 0:
                a = 1.0 - np.exp(-2 * np.pi * L["lowpass"] / SR)
                x = lfilter([a], [1.0, -(1.0 - a)], x)
            tsec = i / SR
            dur = L["duration"]
            att = min(L["attack"], dur * 0.5)
            env = np.where(tsec < att, tsec / max(att, 1e-6),
                           np.power(np.clip(1.0 - (tsec - att) / max(dur - att, 1e-6), 0.0, 1.0), L["curve"]))
            if L["grain_depth"] > 0 and L["grain_hz"] > 0:
                gphase = np.cumsum(np.full(count, L["grain_hz"] / SR))
                gidx = np.floor(gphase).astype(int)
                gvals = grain_rng.draws(gidx.max() + 1)
                env = env * (1.0 - L["grain_depth"] * (0.5 + 0.5 * gvals[gidx]))
            out[begin:begin + count] += x * env * L["volume"]
        peak = np.max(np.abs(out)) if len(out) else 0
        if peak > 0:
            out *= TARGET_PEAK / peak
        return out.astype(np.float32)

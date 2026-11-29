#!/usr/bin/env python3
"""효과음 미리듣기. Unity 없이 SoundBank와 같은 소리를 만들어 파일로 쓴다.

    python3 tools/sfx/preview.py              # 전부: 소리별 wav, 전체 미리듣기, 바쁜 전투 흉내, 스펙트로그램, 크기 표
    python3 tools/sfx/preview.py shot hit     # 몇 개만: 그 소리의 wav와 크기

결과는 tools/sfx/out/에 쓴다(git에 올라가지 않는다). ffmpeg가 있으면 mp3도 만들고, matplotlib이 있으면
스펙트로그램 그림도 그린다. 크기 표는 귀 기준(A 가중) 크기와, recipes.TARGET_LOUDNESS에 맞추려면 SoundBank에
얼마를 넣어야 하는지(제안 크기)를 보여 준다. 전체 미리듣기와 전투 흉내는 게임 안의 크기 비율 그대로다.
필요한 것: numpy, scipy (+ 있으면 matplotlib, ffmpeg).
"""
import argparse
import pathlib
import shutil
import subprocess
import sys
import wave

import numpy as np
from scipy.signal import bilinear, lfilter

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from recipes import ALL, LABELS, MASTER_VOLUME, SETTINGS, TARGET_LOUDNESS  # noqa: E402
from synth import SR  # noqa: E402

OUT = pathlib.Path(__file__).resolve().parent / "out"

# CombatAudio.PickupSteps: 잡동사니를 연달아 주우면 장음계로 오른다.
PICKUP_STEPS = (0, 2, 4, 5, 7, 9, 11, 12)


def write_wav(path, samples):
    data = (np.clip(samples, -1.0, 1.0) * 32767).astype("<i2").tobytes()
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data)


def to_mp3(wav_path):
    if shutil.which("ffmpeg") is None:
        return None
    mp3 = wav_path.with_suffix(".mp3")
    subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", str(wav_path),
                    "-codec:a", "libmp3lame", "-b:a", "160k", str(mp3)], check=False)
    return mp3 if mp3.exists() else None


def a_weight(x):
    """IEC 61672 A 가중 필터. 사람 귀가 덜 듣는 낮은 소리와 아주 높은 소리를 깎는다."""
    f1, f2, f3, f4 = 20.598997, 107.65265, 737.86223, 12194.217
    gain_1k = 1.9997
    numerator = [(2 * np.pi * f4) ** 2 * (10 ** (gain_1k / 20)), 0, 0, 0, 0]
    denominator = np.polymul([1, 4 * np.pi * f4, (2 * np.pi * f4) ** 2], [1, 4 * np.pi * f1, (2 * np.pi * f1) ** 2])
    denominator = np.polymul(np.polymul(denominator, [1, 2 * np.pi * f3]), [1, 2 * np.pi * f2])
    b, a = bilinear(numerator, denominator, SR)
    return lfilter(b, a, x)


def loudness(samples):
    """앞 200ms의 A 가중 RMS(dBFS). 0.9로 맞춘 원래 소리 기준이다."""
    segment = samples[: int(0.2 * SR)].astype(np.float64)
    return 20 * np.log10(np.sqrt(np.mean(a_weight(segment) ** 2)) + 1e-12)


def pitched(samples, pitch):
    index = np.arange(0, len(samples) - 1, pitch)
    return np.interp(index, np.arange(len(samples)), samples)


def reel(clips, gap=0.45):
    """모든 소리를 차례로 이은 미리듣기. 게임 안의 크기 비율 그대로 두고 전체만 0.9로 맞춘다."""
    parts = [np.zeros(int(0.6 * SR))]
    rows = []
    t = 0.6
    for name, clip in clips.items():
        x = clip * SETTINGS[name][0]
        if name == "pickup":  # 연달아 주울 때 음이 오르는 것까지 들려 준다
            seq = np.zeros(0)
            for k, step in enumerate(PICKUP_STEPS):
                y = pitched(x, 2 ** (step / 12))
                begin = int(k * 0.1 * SR)
                if begin + len(y) > len(seq):
                    seq = np.concatenate([seq, np.zeros(begin + len(y) - len(seq))])
                seq[begin:begin + len(y)] += y
            x = seq
        rows.append((t, LABELS[name]))
        parts += [x, np.zeros(int(gap * SR))]
        t += len(x) / SR + gap
    out = np.concatenate(parts)
    return out * (0.9 / np.max(np.abs(out))), rows


def busy_combat(clips, seconds=6.0, seed=3):
    """전투가 바쁠 때를 흉내 낸다. SfxPlayer처럼 최소 간격과 동시 개수를 지키고 음높이를 ±5% 흔든다."""
    rng = np.random.default_rng(seed)
    rates = {"shot": 18, "hit": 30, "kill": 6, "pickup": 10, "crit": 3, "boom": 2, "enemy_shot": 2,
             "zap": 3, "hurt": 0.5, "shot_heavy": 1.5, "bounce": 2, "overheat": 0.3}
    events = [(1.0, "alarm")]
    for name, rate in rates.items():
        t = 0.0
        while True:
            t += rng.exponential(1 / rate)
            if t >= seconds:
                break
            events.append((t, name))
    events.sort()

    mix = np.zeros(int((seconds + 1) * SR))
    last = {name: -9.0 for name in clips}
    voices = {name: [] for name in clips}
    for t, name in events:
        volume, min_interval, max_voices = SETTINGS[name]
        if t - last[name] < min_interval:
            continue
        voices[name] = [end for end in voices[name] if end > t]
        if len(voices[name]) >= max_voices:
            voices[name].pop(0)
        y = pitched(clips[name], 1 + rng.uniform(-0.05, 0.05)) * volume * MASTER_VOLUME
        begin = int(t * SR)
        mix[begin:begin + len(y)] += y[: len(mix) - begin]
        voices[name].append(t + len(y) / SR)
        last[name] = t
    return mix


def spectrograms(clips, path):
    try:
        import matplotlib
        matplotlib.use("Agg")
        import matplotlib.pyplot as plt
        from scipy.signal import spectrogram
    except ImportError:
        return None
    cols = 4
    rows = (len(clips) + cols - 1) // cols
    fig, axes = plt.subplots(rows, cols, figsize=(16, rows * 2.2), squeeze=False)
    for ax, (name, x) in zip(axes.flat, clips.items()):
        f, t, s = spectrogram(x, SR, nperseg=512, noverlap=448)
        ax.pcolormesh(t * 1000, f / 1000, 10 * np.log10(s + 1e-12), shading="auto", vmin=-110, vmax=-30, cmap="magma")
        ax.set_ylim(0, 12)
        ax.set_title(name, fontsize=9)
        ax.tick_params(labelsize=7)
    for ax in list(axes.flat)[len(clips):]:
        ax.axis("off")
    fig.tight_layout()
    fig.savefig(path, dpi=70)
    plt.close(fig)
    return path


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("names", nargs="*", help="만들 소리 이름(recipes.py의 함수 이름). 비우면 전부")
    parser.add_argument("--out", type=pathlib.Path, default=OUT, help="결과를 쓸 폴더")
    parser.add_argument("--no-mp3", action="store_true", help="mp3를 만들지 않는다")
    args = parser.parse_args()

    unknown = [n for n in args.names if n not in ALL]
    if unknown:
        print("없는 소리:", ", ".join(unknown), "\n있는 소리:", ", ".join(ALL))
        return 1
    names = args.names or list(ALL)
    clips = {name: ALL[name]() for name in names}

    (args.out / "wav").mkdir(parents=True, exist_ok=True)
    for name, clip in clips.items():
        write_wav(args.out / "wav" / f"{name}.wav", clip)

    print(f"{'소리':<12} {'길이':>6} {'A 크기':>7} {'목표':>5} {'지금 크기':>8} {'제안 크기':>8}")
    for name, clip in clips.items():
        measured = loudness(clip)
        suggested = min(0.8, 10 ** ((TARGET_LOUDNESS[name] - measured) / 20))
        current = SETTINGS[name][0]
        mark = "" if abs(suggested - current) < 0.015 else "  ←"
        print(f"{name:<12} {len(clip) / SR * 1000:5.0f}ms {measured:6.1f}dB {TARGET_LOUDNESS[name]:4d} "
              f"{current:8.2f} {suggested:8.2f}{mark}")

    if not args.names:
        all_audio, rows = reel(clips)
        reel_path = args.out / "전체_미리듣기.wav"
        write_wav(reel_path, all_audio)
        (args.out / "전체_미리듣기_순서.txt").write_text(
            "".join(f"{int(t // 60)}:{t % 60:05.2f}  {label}\n" for t, label in rows), encoding="utf-8")
        combat = busy_combat(clips)
        combat_path = args.out / "전투_6초_예시.wav"
        write_wav(combat_path, combat)
        print(f"\n바쁜 전투 흉내: 최댓값 {np.max(np.abs(combat)):.2f} (1을 넘으면 SoftClipper가 눌러 준다)")
        if not args.no_mp3:
            for path in (reel_path, combat_path):
                to_mp3(path)

    picture = spectrograms(clips, args.out / "spectrograms.png")
    print(f"\n결과: {args.out}" + ("" if picture else " (matplotlib이 없어 스펙트로그램은 건너뜀)"))
    return 0


if __name__ == "__main__":
    sys.exit(main())

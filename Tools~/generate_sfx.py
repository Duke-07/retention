import math
import os
import struct
import wave

SAMPLE_RATE = 44100


def write_wav(path: str, samples: list[float]) -> None:
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SAMPLE_RATE)
        frames = bytearray()
        for s in samples:
            clamped = max(-0.98, min(0.98, s))
            frames.extend(struct.pack("<h", int(clamped * 32767)))
        wf.writeframes(bytes(frames))


def env_ad(t: float, attack: float, duration: float) -> float:
    if t < attack and attack > 0:
        return t / attack
    rem = max(0.0, 1.0 - (t - attack) / max(1e-5, duration - attack))
    return rem * rem


def synth_sweep(duration: float, f0: float, f1: float, amp: float = 0.5, harm2: float = 0.15) -> list[float]:
    n = int(SAMPLE_RATE * duration)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / SAMPLE_RATE
        frac = t / duration
        freq = f0 + (f1 - f0) * frac
        phase += 2.0 * math.pi * freq / SAMPLE_RATE
        val = math.sin(phase) + harm2 * math.sin(phase * 2.0)
        out.append(val * env_ad(t, 0.005, duration) * amp)
    return out


def synth_notes(notes: list[tuple[float, float, float]], amp: float = 0.45) -> list[float]:
    total_dur = sum(d for _, d, _ in notes)
    out = [0.0] * int(SAMPLE_RATE * total_dur)
    cursor = 0
    for freq, dur, gap in notes:
        n = int(SAMPLE_RATE * dur)
        for i in range(n):
            if cursor + i >= len(out):
                break
            t = i / SAMPLE_RATE
            s = math.sin(2.0 * math.pi * freq * t) + 0.25 * math.sin(4.0 * math.pi * freq * t)
            out[cursor + i] += s * env_ad(t, 0.01, dur) * amp
        cursor += int(SAMPLE_RATE * (dur - gap))
    return out


def synth_horn(duration: float = 0.26) -> list[float]:
    # Playful two-pulse car horn + low thump
    n = int(SAMPLE_RATE * duration)
    out = []
    for i in range(n):
        t = i / SAMPLE_RATE
        pulse = 1.0 if (t < 0.09 or (0.12 <= t < 0.24)) else 0.15
        # Softened double-note chord (F#3 + A#3) + low thud
        tone = 0.55 * math.sin(2 * math.pi * 185.0 * t) + 0.45 * math.sin(2 * math.pi * 233.0 * t)
        tone += 0.25 * math.sin(2 * math.pi * 370.0 * t)
        fade = env_ad(t, 0.006, duration)
        out.append(tone * pulse * fade * 0.45)
    return out


def main() -> None:
    out_dir = os.path.join("Assets", "_Game", "Audio")
    write_wav(os.path.join(out_dir, "tap.wav"), synth_sweep(0.075, 680.0, 420.0, amp=0.55, harm2=0.1))
    write_wav(os.path.join(out_dir, "button.wav"), synth_sweep(0.055, 840.0, 620.0, amp=0.45, harm2=0.05))
    write_wav(os.path.join(out_dir, "exit.wav"), synth_sweep(0.22, 440.0, 880.0, amp=0.5, harm2=0.2))
    write_wav(os.path.join(out_dir, "bump.wav"), synth_horn(0.26))
    write_wav(
        os.path.join(out_dir, "win.wav"),
        synth_notes([(523.25, 0.15, 0.04), (659.25, 0.15, 0.04), (783.99, 0.15, 0.04), (1046.5, 0.34, 0.0)]),
    )
    write_wav(
        os.path.join(out_dir, "lose.wav"),
        synth_notes([(392.0, 0.22, 0.03), (293.66, 0.32, 0.0)]),
    )
    print(f"Generated 6 SFX WAV files in {out_dir}")


if __name__ == "__main__":
    main()

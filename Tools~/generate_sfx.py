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
            clamped = max(-0.96, min(0.96, s))
            frames.extend(struct.pack("<h", int(clamped * 32767)))
        wf.writeframes(bytes(frames))


def env_ad(t: float, attack: float, duration: float, power: float = 2.0) -> float:
    if t < 0.0 or t >= duration:
        return 0.0
    if attack > 0.0 and t < attack:
        return t / attack
    rem = max(0.0, 1.0 - (t - attack) / max(1e-5, duration - attack))
    return rem ** power


def marimba_sample(freq: float, t: float, dur: float, amp: float = 0.45) -> float:
    # Warm woody fundamental + octave + soft 4x toy xylophone ping on transient
    w = 2.0 * math.pi * freq * t
    env = env_ad(t, 0.004, dur, power=2.4)
    ping = env_ad(t, 0.002, min(0.06, dur), power=3.0)
    tone = (
        0.72 * math.sin(w)
        + 0.22 * math.sin(w * 2.0)
        + 0.10 * math.sin(w * 4.0) * ping
    )
    return tone * env * amp


def synth_sweep(duration: float, f0: float, f1: float, amp: float = 0.52, harm2: float = 0.18, harm3: float = 0.06) -> list[float]:
    n = int(SAMPLE_RATE * duration)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / SAMPLE_RATE
        frac = min(1.0, t / max(1e-5, duration))
        freq = f0 + (f1 - f0) * (frac * (2.0 - frac))
        phase += 2.0 * math.pi * freq / SAMPLE_RATE
        val = math.sin(phase) + harm2 * math.sin(phase * 2.0) + harm3 * math.sin(phase * 3.0)
        out.append(val * env_ad(t, 0.004, duration, power=1.8) * amp)
    return out


def synth_sequence(notes: list[tuple[float, float, float]], amp: float = 0.46, shimmer: bool = False) -> list[float]:
    # Each note: (freq, start_sec, dur_sec)
    total_dur = max(s + d for _, s, d in notes) + 0.02
    out = [0.0] * int(SAMPLE_RATE * total_dur)
    for freq, start_s, dur_s in notes:
        i0 = int(start_s * SAMPLE_RATE)
        n = int(dur_s * SAMPLE_RATE)
        for i in range(n):
            idx = i0 + i
            if idx >= len(out):
                break
            t = i / SAMPLE_RATE
            val = marimba_sample(freq, t, dur_s, amp)
            if shimmer:
                val += 0.12 * math.sin(2.0 * math.pi * freq * 3.0 * t) * env_ad(t, 0.01, dur_s, 1.5) * amp
            out[idx] += val
    # Soft limiting
    return [math.tanh(x * 1.15) * 0.85 for x in out]


def synth_tap() -> list[float]:
    # Bubbly woodblock + rising bubble pop
    dur = 0.085
    n = int(SAMPLE_RATE * dur)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / SAMPLE_RATE
        frac = t / dur
        freq = 500.0 + 480.0 * math.sqrt(frac)
        phase += 2.0 * math.pi * freq / SAMPLE_RATE
        pop = (0.75 * math.sin(phase) + 0.25 * math.sin(phase * 2.0)) * env_ad(t, 0.003, dur, 2.2)
        click = math.sin(2.0 * math.pi * 1350.0 * t) * env_ad(t, 0.001, 0.018, 3.0) * 0.35
        out.append((pop + click) * 0.56)
    return out


def synth_button() -> list[float]:
    # Glossy bubble pop-ding
    dur = 0.070
    n = int(SAMPLE_RATE * dur)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / SAMPLE_RATE
        frac = t / dur
        freq = 740.0 + 540.0 * frac
        phase += 2.0 * math.pi * freq / SAMPLE_RATE
        val = (0.8 * math.sin(phase) + 0.2 * math.sin(phase * 2.0)) * env_ad(t, 0.002, dur, 2.4)
        out.append(val * 0.52)
    return out


def synth_exit() -> list[float]:
    # Cute turbo chirp followed by playful rising "wheee-zoom!"
    dur = 0.26
    n = int(SAMPLE_RATE * dur)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / SAMPLE_RATE
        frac = t / dur
        wobble = 28.0 * math.sin(2.0 * math.pi * 24.0 * t) if t < 0.06 else 0.0
        freq = 440.0 + 760.0 * (frac ** 1.25) + wobble
        phase += 2.0 * math.pi * freq / SAMPLE_RATE
        tone = 0.72 * math.sin(phase) + 0.22 * math.sin(phase * 2.0) + 0.08 * math.sin(phase * 3.0)
        out.append(tone * env_ad(t, 0.006, dur, 1.55) * 0.50)
    return out


def synth_bump() -> list[float]:
    # Playful cartoon spring boing + cheerful double "beep-beep!" horn (non-harsh)
    dur = 0.30
    n = int(SAMPLE_RATE * dur)
    out = []
    boing_phase = 0.0
    for i in range(n):
        t = i / SAMPLE_RATE
        # Spring boing for first 0.14s
        boing_freq = 210.0 + 130.0 * math.sin(2.0 * math.pi * 16.0 * t)
        boing_phase += 2.0 * math.pi * boing_freq / SAMPLE_RATE
        boing = math.sin(boing_phase) * env_ad(t, 0.005, 0.15, 2.0) * 0.45

        # Cute two-pulse clown horn "beep-beep!"
        pulse1 = env_ad(t, 0.005, 0.085, 1.5) if t < 0.09 else 0.0
        pulse2 = env_ad(t - 0.11, 0.005, 0.15, 1.5) if 0.11 <= t < 0.27 else 0.0
        pulse = max(pulse1, pulse2)
        horn = (
            0.55 * math.sin(2.0 * math.pi * 392.0 * t)
            + 0.45 * math.sin(2.0 * math.pi * 493.88 * t)
            + 0.20 * math.sin(2.0 * math.pi * 784.0 * t)
        ) * pulse * 0.42

        out.append(math.tanh(boing + horn) * 0.85)
    return out


def synth_undo() -> list[float]:
    # Cartoon rewind zip: high -> dip -> pop back up
    dur = 0.17
    n = int(SAMPLE_RATE * dur)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / SAMPLE_RATE
        frac = t / dur
        freq = 920.0 - 480.0 * math.sin(math.pi * frac) + 120.0 * frac
        phase += 2.0 * math.pi * freq / SAMPLE_RATE
        val = (0.78 * math.sin(phase) + 0.22 * math.sin(phase * 2.0)) * env_ad(t, 0.004, dur, 1.8)
        out.append(val * 0.48)
    return out


def synth_lose() -> list[float]:
    # Sympathetic bouncy cartoon descending trio
    return synth_sequence(
        [
            (392.00, 0.00, 0.20),
            (349.23, 0.17, 0.20),
            (293.66, 0.34, 0.36),
        ],
        amp=0.46,
    )


def synth_bgm_loop() -> list[float]:
    # Seamless 8-second (16 quarter beats @ 120 BPM) playful xylophone + warm bass loop
    beat = 0.5  # 120 BPM
    total_dur = 16 * beat  # 8.0s exact
    out = [0.0] * int(SAMPLE_RATE * total_dur)

    # C major pentatonic upbeat kids puzzle melody: C5 D5 E5 G5 A5 C6
    melody = [
        (523.25, 0.0, 0.35), (659.25, 0.5, 0.35), (783.99, 1.0, 0.35), (659.25, 1.5, 0.35),
        (880.00, 2.0, 0.38), (783.99, 2.5, 0.35), (659.25, 3.0, 0.42), (587.33, 3.5, 0.35),
        (523.25, 4.0, 0.35), (587.33, 4.5, 0.35), (659.25, 5.0, 0.35), (783.99, 5.5, 0.35),
        (1046.5, 6.0, 0.40), (880.00, 6.5, 0.35), (783.99, 7.0, 0.42), (659.25, 7.5, 0.35),
    ]
    # Gentle bouncy bass root notes: C3 -> G2 -> A2 -> F2
    bass = [
        (130.81, 0.0, 0.45), (196.00, 1.0, 0.40),
        (98.00, 2.0, 0.45), (146.83, 3.0, 0.40),
        (110.00, 4.0, 0.45), (164.81, 5.0, 0.40),
        (87.31, 6.0, 0.45), (196.00, 7.0, 0.42),
    ]

    for freq, start_s, dur_s in melody:
        i0 = int(start_s * SAMPLE_RATE)
        n = int(dur_s * SAMPLE_RATE)
        for i in range(n):
            idx = i0 + i
            if idx < len(out):
                t = i / SAMPLE_RATE
                out[idx] += marimba_sample(freq, t, dur_s, 0.22)

    for freq, start_s, dur_s in bass:
        i0 = int(start_s * SAMPLE_RATE)
        n = int(dur_s * SAMPLE_RATE)
        for i in range(n):
            idx = i0 + i
            if idx < len(out):
                t = i / SAMPLE_RATE
                env = env_ad(t, 0.015, dur_s, 1.8)
                out[idx] += math.sin(2.0 * math.pi * freq * t) * env * 0.20

    return [math.tanh(x) * 0.72 for x in out]


def main() -> None:
    out_dir = os.path.join("Assets", "_Game", "Audio")
    write_wav(os.path.join(out_dir, "tap.wav"), synth_tap())
    write_wav(os.path.join(out_dir, "button.wav"), synth_button())
    write_wav(os.path.join(out_dir, "exit.wav"), synth_exit())
    write_wav(os.path.join(out_dir, "bump.wav"), synth_bump())
    write_wav(os.path.join(out_dir, "undo.wav"), synth_undo())
    write_wav(
        os.path.join(out_dir, "combo.wav"),
        synth_sequence(
            [
                (659.25, 0.00, 0.14),
                (830.61, 0.06, 0.16),
                (987.77, 0.12, 0.22),
                (1318.51, 0.18, 0.30),
            ],
            amp=0.40,
            shimmer=True,
        ),
    )
    write_wav(
        os.path.join(out_dir, "coin.wav"),
        synth_sequence(
            [
                (987.77, 0.00, 0.12),
                (1318.51, 0.08, 0.28),
            ],
            amp=0.46,
            shimmer=True,
        ),
    )
    write_wav(
        os.path.join(out_dir, "startup.wav"),
        synth_sequence(
            [
                (523.25, 0.00, 0.22),
                (659.25, 0.10, 0.22),
                (783.99, 0.20, 0.25),
                (987.77, 0.30, 0.28),
                (1046.50, 0.40, 0.55),
                (523.25, 0.40, 0.55),
                (783.99, 0.40, 0.55),
            ],
            amp=0.40,
            shimmer=True,
        ),
    )
    write_wav(
        os.path.join(out_dir, "win.wav"),
        synth_sequence(
            [
                (523.25, 0.00, 0.16),
                (659.25, 0.09, 0.16),
                (783.99, 0.18, 0.18),
                (1046.50, 0.27, 0.48),
                (523.25, 0.27, 0.48),
                (659.25, 0.27, 0.48),
                (783.99, 0.27, 0.48),
            ],
            amp=0.42,
            shimmer=True,
        ),
    )
    write_wav(
        os.path.join(out_dir, "star.wav"),
        synth_sequence(
            [
                (1046.50, 0.00, 0.14),
                (1318.51, 0.04, 0.24),
                (1567.98, 0.08, 0.30),
            ],
            amp=0.42,
            shimmer=True,
        ),
    )
    write_wav(
        os.path.join(out_dir, "unlock.wav"),
        synth_sequence(
            [
                (783.99, 0.00, 0.12),
                (987.77, 0.06, 0.14),
                (1174.66, 0.12, 0.16),
                (1567.98, 0.18, 0.38),
            ],
            amp=0.40,
            shimmer=True,
        ),
    )
    write_wav(os.path.join(out_dir, "lose.wav"), synth_lose())
    write_wav(os.path.join(out_dir, "bgm.wav"), synth_bgm_loop())
    print(f"Generated 13 fun arcade SFX + BGM WAV files in {out_dir}")


if __name__ == "__main__":
    main()

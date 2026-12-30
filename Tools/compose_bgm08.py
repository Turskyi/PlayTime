#!/usr/bin/env python3
"""Compose BGM_08.wav — 'Cosmic Aurora Citadel (Grand Finale)', an epic celestial boss/victory chiptune.

Pure-Python synthesis (no numpy): shimmering FM star-bell chimes, soaring dual-pulse
heroic lead melody, Ukrainian bandura/kobza sixteenth-note celestial arpeggios,
lush cosmic aurora fifth pads, punchy octave bass, and driving finale percussion.
Key: C# minor -> E Major triumphant finale lift, 144 BPM, 36 bars (A-B-C-D-A') ≈ 60.0 s seamless loop.
"""
import math
import random
import struct
import wave

SR = 44100
BPM = 144.0
BEAT = 60.0 / BPM
SIX = BEAT / 4.0

NOTE_NAMES = {
    'C': 0, 'C#': 1, 'Db': 1, 'D': 2, 'D#': 3, 'Eb': 3, 'E': 4, 'F': 5,
    'F#': 6, 'Gb': 6, 'G': 7, 'G#': 8, 'Ab': 8, 'A': 9, 'A#': 10, 'Bb': 10, 'B': 11,
}


def midi(name):
    if name[1] in ('#', 'b'):
        n, octv = name[:2], int(name[2:])
    else:
        n, octv = name[0], int(name[1:])
    return 12 * (octv + 1) + NOTE_NAMES[n]


def hz(m):
    return 440.0 * (2.0 ** ((m - 69) / 12.0))


def envelope(total, attack, decay, sustain_level, release, sustain_time):
    a = int(attack * SR)
    d = int(decay * SR)
    r = int(release * SR)
    s = int(sustain_time * SR)
    env = [0.0] * total
    for i in range(total):
        if i < a:
            env[i] = i / a if a else 1.0
        elif i < a + d:
            t = (i - a) / d if d else 1.0
            env[i] = 1.0 + (sustain_level - 1.0) * t
        elif i < a + d + s:
            env[i] = sustain_level
        elif i < a + d + s + r:
            t = (i - a - d - s) / r if r else 1.0
            env[i] = sustain_level * (1.0 - t)
    return env


def star_bell(freq, dur, vol=0.14):
    """Shimmering FM aurora bell chime."""
    n = int(dur * SR)
    out = [0.0] * n
    for i in range(n):
        t = i / SR
        mod = math.sin(2.0 * math.pi * freq * 3.0 * t) * 1.4 * math.exp(-t * 6.5)
        car = math.sin(2.0 * math.pi * freq * t + mod) * math.exp(-t * 3.8)
        over = 0.28 * math.sin(2.0 * math.pi * freq * 2.0 * t) * math.exp(-t * 7.2)
        out[i] = (car + over) * vol
    return out


def heroic_lead(freq, dur, duty=0.25, vol=0.20, vibrato=0.005):
    """Soaring dual-detuned chiptune lead for the finale melody."""
    n = int(dur * SR)
    out = [0.0] * n
    p1 = 0.0
    p2 = 0.0
    for i in range(n):
        t = i / SR
        vib = 1.0 + (vibrato * math.sin(2.0 * math.pi * 6.2 * t) if t > 0.07 else 0.0)
        p1 += (freq * vib) / SR
        p2 += (freq * 1.004 * vib) / SR
        s1 = 1.0 if (p1 - int(p1)) < duty else -1.0
        s2 = 1.0 if (p2 - int(p2)) < 0.5 else -1.0
        out[i] = 0.65 * s1 + 0.35 * s2
    env = envelope(n, 0.008, 0.045, 0.80, 0.055, max(0.0, dur - 0.108))
    return [out[i] * env[i] * vol for i in range(n)]


def cosmic_arp(freq, dur, vol=0.11):
    """Bandura-inspired crystalline sixteenth-note starlight pluck."""
    n = int(dur * SR)
    out = [0.0] * n
    for i in range(n):
        t = i / SR
        val = (
            0.60 * math.sin(2.0 * math.pi * freq * t) * math.exp(-t * 9.0)
            + 0.26 * math.sin(2.0 * math.pi * freq * 2.0 * t) * math.exp(-t * 14.0)
            + 0.14 * math.sin(2.0 * math.pi * freq * 3.0 * t) * math.exp(-t * 18.0)
        )
        out[i] = val * vol
    return out


def bass_drive(freq, dur, vol=0.30):
    """Driving finale triangle+saw octave bass."""
    n = int(dur * SR)
    out = [0.0] * n
    ph = 0.0
    for i in range(n):
        ph += freq / SR
        p = ph - int(ph)
        tri = 4.0 * abs(p - 0.5) - 1.0
        saw = 0.28 * (2.0 * p - 1.0)
        out[i] = 0.78 * tri + saw
    env = envelope(n, 0.003, 0.03, 0.82, 0.04, max(0.0, dur - 0.073))
    return [out[i] * env[i] * vol for i in range(n)]


def aurora_pad(freqs, dur, vol=0.055):
    """Lush wide cosmic fifth choir pad."""
    n = int(dur * SR)
    out = [0.0] * n
    for f in freqs:
        for i in range(n):
            t = i / SR
            shimmer = 1.0 + 0.002 * math.sin(2.0 * math.pi * 0.6 * t)
            out[i] += 0.65 * math.sin(2.0 * math.pi * f * shimmer * t) + 0.35 * math.sin(2.0 * math.pi * f * 1.5 * t)
    norm = max(1, len(freqs))
    env = envelope(n, 0.18, 0.2, 0.86, 0.25, max(0.0, dur - 0.63))
    return [(out[i] / norm) * env[i] * vol for i in range(n)]


def kick_drum(vol=0.36):
    dur = 0.16
    n = int(dur * SR)
    out = [0.0] * n
    ph = 0.0
    for i in range(n):
        t = i / SR
        f = 165.0 * math.exp(-t * 28.0) + 42.0
        ph += f / SR
        out[i] = math.sin(2.0 * math.pi * ph) * math.exp(-t * 19.0) * vol
    return out


def snare_drum(rng, vol=0.22):
    dur = 0.13
    n = int(dur * SR)
    out = [0.0] * n
    for i in range(n):
        t = i / SR
        noise = rng.uniform(-1.0, 1.0)
        body = 0.45 * math.sin(2.0 * math.pi * 210.0 * t)
        out[i] = (0.72 * noise + body) * math.exp(-t * 26.0) * vol
    return out


def hihat(rng, open_hat=False, vol=0.075):
    dur = 0.11 if open_hat else 0.045
    decay = 22.0 if open_hat else 65.0
    n = int(dur * SR)
    out = [0.0] * n
    prev = 0.0
    for i in range(n):
        t = i / SR
        x = rng.uniform(-1.0, 1.0)
        hp = x - prev * 0.85
        prev = x
        out[i] = hp * math.exp(-t * decay) * vol
    return out


def mix_at(buf, samples, start_idx):
    total = len(buf)
    for i, s in enumerate(samples):
        idx = (start_idx + i) % total
        buf[idx] += s


def main():
    bars = 36
    total_dur = bars * 4.0 * BEAT
    total_samples = int(round(total_dur * SR))
    buf = [0.0] * total_samples
    rng = random.Random(8082026)

    # Chord progression (root bass, chord arpeggio notes)
    sec_a = [  # Epic C# minor ascent (8 bars)
        ("C#2", ["C#4", "E4", "G#4", "B4"]),
        ("C#2", ["C#4", "E4", "G#4", "C#5"]),
        ("A1",  ["A3",  "C#4", "E4", "G#4"]),
        ("B1",  ["B3",  "D#4", "F#4", "B4"]),
        ("C#2", ["C#4", "E4", "G#4", "C#5"]),
        ("F#1", ["F#3", "A3", "C#4", "E4"]),
        ("A1",  ["A3",  "C#4", "E4", "A4"]),
        ("G#1", ["G#3", "B3", "D#4", "G#4"]),
    ]
    sec_b = [  # Triumphant E Major Aurora Lift (8 bars)
        ("E2",  ["E4",  "G#4", "B4", "E5"]),
        ("B1",  ["B3",  "D#4", "F#4", "B4"]),
        ("C#2", ["C#4", "E4", "G#4", "C#5"]),
        ("A1",  ["A3",  "C#4", "E4", "A4"]),
        ("E2",  ["E4",  "G#4", "B4", "D#5"]),
        ("F#1", ["F#3", "A#3", "C#4", "F#4"]),
        ("A1",  ["A3",  "C#4", "E4", "B4"]),
        ("B1",  ["B3",  "D#4", "F#4", "A4"]),
    ]
    sec_c = [  # Cosmic Boss Tension Bridge (8 bars)
        ("F#1", ["F#3", "A3", "C#4", "F#4"]),
        ("D#1", ["D#3", "F#3", "A3", "C#4"]),
        ("G#1", ["G#3", "B3", "D#4", "G#4"]),
        ("C#2", ["C#4", "E4", "G#4", "B4"]),
        ("A1",  ["A3",  "C#4", "E4", "G#4"]),
        ("F#1", ["F#3", "A3", "C#4", "E4"]),
        ("G#1", ["G#3", "C4", "D#4", "G#4"]),
        ("G#1", ["G#3", "B3", "D#4", "F#4"]),
    ]
    sec_d = [  # Hero Crown Fanfare (8 bars, bright E Major)
        ("E2",  ["E4",  "G#4", "B4", "E5"]),
        ("A1",  ["A3",  "C#4", "E4", "A4"]),
        ("B1",  ["B3",  "D#4", "F#4", "B4"]),
        ("C#2", ["C#4", "E4", "G#4", "E5"]),
        ("A1",  ["A3",  "C#4", "E4", "B4"]),
        ("E2",  ["E4",  "G#4", "B4", "E5"]),
        ("F#1", ["F#3", "A3", "C#4", "F#4"]),
        ("B1",  ["B3",  "D#4", "F#4", "B4"]),
    ]
    coda = [  # Seamless turnaround (4 bars)
        ("A1",  ["A3", "C#4", "E4", "A4"]),
        ("B1",  ["B3", "D#4", "F#4", "B4"]),
        ("G#1", ["G#3", "B3", "D#4", "G#4"]),
        ("G#1", ["G#3", "C4", "D#4", "F#4"]),
    ]
    chords = sec_a + sec_b + sec_c + sec_d + coda

    # Melodies (list of (note_name, start_sixteenth_in_section, len_sixteenths))
    mel_a = [
        ("C#5", 0, 4), ("E5", 4, 2), ("G#5", 6, 4), ("F#5", 10, 2), ("E5", 12, 4),
        ("D#5", 16, 4), ("E5", 20, 4), ("C#5", 24, 6), ("B4", 30, 2),
        ("A4", 32, 4), ("C#5", 36, 4), ("E5", 40, 4), ("G#5", 44, 4),
        ("F#5", 48, 8), ("D#5", 56, 4), ("B4", 60, 4),
        ("E5", 64, 4), ("G#5", 68, 4), ("B5", 72, 6), ("A5", 78, 2),
        ("F#5", 80, 6), ("A5", 86, 2), ("C#6", 88, 8),
        ("B5", 96, 4), ("A5", 100, 4), ("G#5", 104, 4), ("E5", 108, 4),
        ("G#5", 112, 12), ("D#5", 124, 4),
    ]
    mel_b = [
        ("E5", 0, 6), ("G#5", 6, 2), ("B5", 8, 8),
        ("F#5", 16, 4), ("A5", 20, 4), ("D#5", 24, 8),
        ("E5", 32, 4), ("G#5", 36, 4), ("C#6", 40, 6), ("B5", 46, 2),
        ("A5", 48, 8), ("E5", 56, 4), ("A5", 60, 4),
        ("B5", 64, 6), ("G#5", 70, 2), ("E5", 72, 8),
        ("F#5", 80, 6), ("A#5", 86, 2), ("C#6", 88, 8),
        ("A5", 96, 4), ("B5", 100, 4), ("C#6", 104, 4), ("E6", 108, 4),
        ("D#6", 112, 10), ("B5", 122, 6),
    ]
    mel_c = [
        ("F#5", 0, 2), ("A5", 2, 2), ("C#6", 4, 4), ("B5", 8, 2), ("A5", 10, 2), ("F#5", 12, 4),
        ("D#5", 16, 4), ("F#5", 20, 4), ("A5", 24, 8),
        ("G#5", 32, 3), ("B5", 35, 3), ("D#6", 38, 6), ("C#6", 44, 4),
        ("E6", 48, 6), ("D#6", 54, 2), ("C#6", 56, 8),
        ("A5", 64, 4), ("C#6", 68, 4), ("E6", 72, 4), ("C#6", 76, 4),
        ("A5", 80, 4), ("F#5", 84, 4), ("C#5", 88, 8),
        ("D#5", 96, 4), ("G#5", 100, 4), ("C6", 104, 4), ("D#6", 108, 4),
        ("G#5", 112, 8), ("B5", 120, 4), ("D#6", 124, 4),
    ]
    mel_d = [
        ("E6", 0, 6), ("B5", 6, 2), ("G#5", 8, 4), ("B5", 12, 4),
        ("C#6", 16, 6), ("A5", 22, 2), ("E5", 24, 8),
        ("F#5", 32, 4), ("B5", 36, 4), ("D#6", 40, 8),
        ("E6", 48, 4), ("C#6", 52, 4), ("G#5", 56, 8),
        ("A5", 64, 4), ("B5", 68, 4), ("C#6", 72, 4), ("E6", 76, 4),
        ("G#6", 80, 6), ("E6", 86, 2), ("B5", 88, 8),
        ("A5", 96, 4), ("C#6", 100, 4), ("F#6", 104, 8),
        ("D#6", 112, 12), ("B5", 124, 4),
    ]
    mel_coda = [
        ("C#6", 0, 4), ("A5", 4, 4), ("E5", 8, 8),
        ("D#6", 16, 4), ("B5", 20, 4), ("F#5", 24, 8),
        ("G#5", 32, 8), ("B5", 40, 8),
        ("C6", 48, 8), ("D#6", 56, 8),
    ]

    kick = kick_drum()
    hat_c = hihat(rng, False)
    hat_o = hihat(rng, True)

    for b, (root, arp_notes) in enumerate(chords):
        bar_start = int(b * 4.0 * BEAT * SR)
        # Wide aurora pad
        pad_freqs = [hz(midi(arp_notes[0]) - 12), hz(midi(arp_notes[2]) - 12)]
        mix_at(buf, aurora_pad(pad_freqs, 4.0 * BEAT), bar_start)

        # Shimmering star bell on downbeat
        mix_at(buf, star_bell(hz(midi(arp_notes[-1]) + 12), BEAT * 2.4, vol=0.09), bar_start)

        # Sixteenth-note bandura/kobza celestial arpeggios
        for s in range(16):
            idx = s % 4
            if s >= 8:
                idx = (3 - (s % 4))
            note = arp_notes[idx]
            freq = hz(midi(note) + (12 if s % 8 == 6 else 0))
            pos = bar_start + int(s * SIX * SR)
            mix_at(buf, cosmic_arp(freq, SIX * 1.6, vol=0.095), pos)

        # Driving octave bass on 8th notes
        root_m = midi(root)
        for e in range(8):
            m = root_m + (12 if e % 2 == 1 else 0)
            pos = bar_start + int(e * BEAT * 0.5 * SR)
            mix_at(buf, bass_drive(hz(m), BEAT * 0.45), pos)

        # Energetic finale drums
        for beat in range(4):
            bp = bar_start + int(beat * BEAT * SR)
            if beat in (0, 2):
                mix_at(buf, kick, bp)
            else:
                mix_at(buf, snare_drum(rng), bp)
            # Extra heroic syncopated kick on beat 2.5
            if beat == 2 and b % 2 == 1:
                mix_at(buf, kick, bp + int(BEAT * 0.5 * SR))
            mix_at(buf, hat_c, bp)
            mix_at(buf, hat_o if beat == 3 else hat_c, bp + int(BEAT * 0.5 * SR))
        # Snare fill every 8th bar
        if b % 8 == 7 or b == bars - 1:
            for s in (12, 13, 14, 15):
                mix_at(buf, snare_drum(rng, vol=0.14 + 0.03 * (s - 12)), bar_start + int(s * SIX * SR))

    # Layer melodies with subtle harmony octave on Section D
    sections = [(0, mel_a, 0.25), (8, mel_b, 0.50), (16, mel_c, 0.25), (24, mel_d, 0.25), (32, mel_coda, 0.50)]
    for start_bar, mel, duty in sections:
        base_pos = start_bar * 16
        for note, offset, length in mel:
            f = hz(midi(note))
            pos = int((base_pos + offset) * SIX * SR)
            dur = length * SIX * 0.94
            mix_at(buf, heroic_lead(f, dur, duty=duty, vol=0.19), pos)
            if start_bar == 24:
                mix_at(buf, star_bell(f, dur * 1.1, vol=0.07), pos)

    # Soft limiter & normalize cleanly to -1 dBFS
    peak = max(1e-6, max(abs(x) for x in buf))
    gain = 0.89 / peak
    pcm = bytearray()
    for x in buf:
        y = math.tanh(x * gain * 1.05) * 0.95
        v = int(max(-32767, min(32767, round(y * 32767))))
        pcm.extend(struct.pack("<h", v))

    out_path = "Assets/CasualGameBGM05/BGM_08.wav"
    with wave.open(out_path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(bytes(pcm))
    print(f"Wrote {out_path} ({total_dur:.2f}s, {total_samples} samples)")


if __name__ == "__main__":
    main()

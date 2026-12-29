#!/usr/bin/env python3
"""Compose BGM_05.wav — 'Trypillian Sun Temple', a catchy looping chiptune.

Pure-Python synthesis (no numpy): square/pulse leads, triangle bass, sine bell
arpeggios, filtered noise percussion. Seamless loop: the last bar leads back into
the first (chord sequence resolves V -> i) and all notes ring out before the loop
point so the join is click-free.
"""
import math
import struct
import wave

SR = 44100
BPM = 142.0
BEAT = 60.0 / BPM
# 4/4, 16th-note grid
SIX = BEAT / 4.0

# ----------------------------------------------------------------------------
# Note helpers
# ----------------------------------------------------------------------------
NOTE_NAMES = {'C': 0, 'C#': 1, 'D': 2, 'Eb': 3, 'E': 4, 'F': 5, 'F#': 6,
              'G': 7, 'Ab': 8, 'A': 9, 'Bb': 10, 'B': 11}


def midi(name):
    """'D4' -> MIDI number."""
    if name[1] in ('#', 'b'):
        n, octv = name[:2], int(name[2:])
    else:
        n, octv = name[0], int(name[1:])
    return 12 * (octv + 1) + NOTE_NAMES[n]


def hz(m):
    return 440.0 * (2.0 ** ((m - 69) / 12.0))


# ----------------------------------------------------------------------------
# Voices (each returns a list of float samples, mono)
# ----------------------------------------------------------------------------
def envelope(total, attack, decay, sustain_level, release, sustain_time):
    """Simple ADSR-ish envelope over `total` samples."""
    a = int(attack * SR)
    d = int(decay * SR)
    r = int(release * SR)
    s = int(sustain_time * SR)
    env = []
    for i in range(total):
        if i < a:
            env.append(i / a if a else 1.0)
        elif i < a + d:
            t = (i - a) / d if d else 1.0
            env.append(1.0 + (sustain_level - 1.0) * t)
        elif i < a + d + s:
            env.append(sustain_level)
        elif i < a + d + s + r:
            t = (i - a - d - s) / r if r else 1.0
            env.append(sustain_level * (1.0 - t))
        else:
            env.append(0.0)
    return env


def pulse(freq, dur, duty=0.25, vol=0.3, detune=0.0):
    """Chiptune pulse/square lead with a soft attack and tail."""
    n = int(dur * SR)
    f = freq * (2.0 ** (detune / 1200.0))
    out = [0.0] * n
    phase = 0.0
    for i in range(n):
        phase += f / SR
        p = phase - int(phase)
        val = 1.0 if p < duty else -1.0
        out[i] = val
    env = envelope(n, 0.008, 0.05, 0.75, 0.06, max(0.0, dur - 0.12))
    return [out[i] * env[i] * vol for i in range(n)]


def triangle(freq, dur, vol=0.34):
    n = int(dur * SR)
    out = [0.0] * n
    phase = 0.0
    for i in range(n):
        phase += freq / SR
        p = phase - int(phase)
        # triangle wave
        val = 4.0 * abs(p - 0.5) - 1.0
        out[i] = val
    env = envelope(n, 0.004, 0.04, 0.85, 0.05, max(0.0, dur - 0.09))
    return [out[i] * env[i] * vol for i in range(n)]


def bell(freq, dur, vol=0.22):
    """Sine + detuned harmonic 'tempelbelle' arpeggio voice."""
    n = int(dur * SR)
    out = [0.0] * n
    w1 = 2.0 * math.pi * freq / SR
    w2 = 2.0 * math.pi * freq * 2.0 / SR
    w3 = 2.0 * math.pi * freq * 3.0 / SR
    for i in range(n):
        t = i / SR
        v = 0.60 * math.sin(w1 * i) + 0.22 * math.sin(w2 * i) + 0.10 * math.sin(w3 * i)
        decay = math.exp(-t * 5.5)
        out[i] = v * decay
    env = envelope(n, 0.002, 0.01, 1.0, 0.04, max(0.0, dur - 0.06))
    return [out[i] * env[i] * vol for i in range(n)]


def pad(freq, dur, vol=0.10):
    """Warm sustained pad (two detuned saws, low-passed)."""
    n = int(dur * SR)
    out = [0.0] * n
    ph1 = ph2 = 0.0
    f1 = freq * 0.997
    f2 = freq * 1.003
    lp = 0.0
    for i in range(n):
        ph1 += f1 / SR
        ph2 += f2 / SR
        s1 = 2.0 * (ph1 - int(ph1)) - 1.0
        s2 = 2.0 * (ph2 - int(ph2)) - 1.0
        raw = 0.5 * (s1 + s2)
        lp += 0.10 * (raw - lp)
        out[i] = lp
    env = envelope(n, 0.35, 0.15, 0.8, 0.5, max(0.0, dur - 1.0))
    return [out[i] * env[i] * vol for i in range(n)]


def kick(vol=0.42):
    n = int(0.16 * SR)
    out = [0.0] * n
    for i in range(n):
        t = i / SR
        f = 120.0 * math.exp(-t * 28.0) + 40.0
        out[i] = math.sin(2.0 * math.pi * f * t) * math.exp(-t * 22.0)
    return [v * vol for v in out]


def snare(vol=0.22):
    n = int(0.13 * SR)
    out = [0.0] * n
    seed = 12345
    for i in range(n):
        seed = (1103515245 * seed + 12345) & 0x7fffffff
        noise = (seed / 0x3fffffff) - 1.0
        t = i / SR
        out[i] = (noise * 0.7 + math.sin(2.0 * math.pi * 180.0 * t) * 0.5) * math.exp(-t * 26.0)
    return [v * vol for v in out]


def hat(vol=0.13, length=0.045):
    n = int(length * SR)
    out = [0.0] * n
    seed = 77777
    for i in range(n):
        seed = (1103515245 * seed + 12345) & 0x7fffffff
        noise = (seed / 0x3fffffff) - 1.0
        t = i / SR
        out[i] = noise * math.exp(-t * 70.0)
    return [v * vol for v in out]


# ----------------------------------------------------------------------------
# Track composition
# ----------------------------------------------------------------------------
class Track:
    def __init__(self, seconds):
        self.n = int(seconds * SR)
        self.buf = [0.0] * self.n

    def add(self, samples, at_sec, gain=1.0):
        start = int(at_sec * SR)
        for i, v in enumerate(samples):
            idx = start + i
            if 0 <= idx < self.n:
                self.buf[idx] += v * gain


# Key: D Dorian with a Phrygian-flavored bII (Eb) for "mystic ancient" colour.
# Chord loop (8 bars, repeated): Dm - Bb - F - C | Dm - Bb - Eb - A (V) -> loops to Dm
CHORDS = [
    ('Dm', ['D4', 'F4', 'A4'], 'D2'),
    ('Bb', ['Bb3', 'D4', 'F4'], 'Bb1'),
    ('F',  ['F3', 'A3', 'C4'], 'F2'),
    ('C',  ['C4', 'E4', 'G4'], 'C2'),
    ('Dm', ['D4', 'F4', 'A4'], 'D2'),
    ('Bb', ['Bb3', 'D4', 'F4'], 'Bb1'),
    ('Eb', ['Eb4', 'G4', 'Bb4'], 'Eb2'),
    ('A',  ['A3', 'C#4', 'E4'], 'A1'),
]

# Catchy lead hook (8 bars, 16 sixteenths each): (note_or_None, length_in_16ths)
# Crafted to be singable: D-F-A motif -> G-F-E-D phrase, repeated with a lift.
HOOK_A = [
    # bar 0 (Dm)
    [('D5', 2), ('F5', 2), ('A5', 3), ('G5', 1), ('F5', 2), ('E5', 2), ('D5', 4)],
    # bar 1 (Bb)
    [('D5', 2), ('F5', 2), ('Bb5', 3), ('A5', 1), ('G5', 2), ('F5', 2), ('D5', 4)],
    # bar 2 (F)
    [('C5', 2), ('F5', 2), ('A5', 3), ('G5', 1), ('F5', 2), ('E5', 2), ('C5', 4)],
    # bar 3 (C)
    [('E5', 2), ('G5', 2), ('C6', 3), ('B5', 1), ('A5', 2), ('G5', 2), ('E5', 4)],
    # bar 4 (Dm) — restated with ornament
    [('D5', 2), ('F5', 2), ('A5', 2), ('C6', 2), ('Bb5', 2), ('A5', 2), ('G5', 2), ('F5', 2)],
    # bar 5 (Bb)
    [('F5', 2), ('D5', 2), ('F5', 2), ('G5', 2), ('A5', 4), ('Bb5', 4)],
    # bar 6 (Eb) — the mystic lift (bII)
    [('Bb5', 2), ('G5', 2), ('Eb5', 2), ('G5', 2), ('Bb5', 2), ('C6', 2), ('G5', 4)],
    # bar 7 (A, V) — turnaround that pulls back to D
    [('A5', 2), ('C#6', 2), ('E6', 3), ('D6', 1), ('C#6', 2), ('A5', 2), ('E5', 4)],
]

# B-section: steadier quarter-note arpeggio melody (4 bars, then 4-bar variation)
HOOK_B = [
    # bar 0 (Dm)
    [('A5', 4), ('F5', 4), ('D5', 4), ('F5', 4)],
    # bar 1 (Bb)
    [('Bb5', 4), ('F5', 4), ('D5', 4), ('F5', 4)],
    # bar 2 (F)
    [('C6', 4), ('A5', 4), ('F5', 4), ('A5', 4)],
    # bar 3 (C)
    [('G5', 4), ('E5', 4), ('C5', 4), ('E5', 4)],
    # bar 4 (Dm)
    [('D5', 2), ('E5', 2), ('F5', 2), ('G5', 2), ('A5', 4), ('F5', 4)],
    # bar 5 (Bb)
    [('Bb5', 2), ('A5', 2), ('G5', 2), ('F5', 2), ('D5', 4), ('F5', 4)],
    # bar 6 (Eb)
    [('Eb5', 2), ('G5', 2), ('Bb5', 4), ('G5', 2), ('Eb5', 2), ('G5', 4)],
    # bar 7 (A, V)
    [('C#5', 2), ('E5', 2), ('A5', 4), ('E5', 2), ('C#5', 2), ('A4', 4)],
]


def build_section(track, start_bar, bars, hook, bass_pat, lead_vol=0.26):
    """Add melody, bass, chord pad, bells and drums for `bars` bars."""
    bar_len = 4 * BEAT
    sixteenth = SIX
    for bi, bar in enumerate(hook):
        bar_start = (start_bar + bi) * bar_len
        chord_name, chord_notes, bass_note = CHORDS[(start_bar + bi) % len(CHORDS)]

        # --- Lead melody (pulse, duty 0.25) ---
        pos = 0  # in sixteenths
        for note, length in bar:
            if note is not None:
                f = hz(midi(note))
                dur = length * sixteenth * 0.92
                track.add(pulse(f, dur, duty=0.25, vol=lead_vol), bar_start + pos * sixteenth)
                # subtle octave harmonic for chiptune sparkle
                track.add(pulse(f * 2.0, dur * 0.5, duty=0.125, vol=lead_vol * 0.18),
                          bar_start + pos * sixteenth)
            pos += length

        # --- Bassline (triangle), syncopated 8th-note groove ---
        bf = hz(midi(bass_note))
        bass_positions = bass_pat[bi % len(bass_pat)]
        for p, length in bass_positions:
            dur = length * sixteenth * 0.88
            track.add(triangle(bf, dur, vol=0.34), bar_start + p * sixteenth)

        # --- Chord pad (slow, warm) ---
        for idx, cnote in enumerate(chord_notes):
            track.add(pad(hz(midi(cnote)), bar_len * 0.98, vol=0.085),
                      bar_start + idx * (bar_len / (len(chord_notes) + 1)))

        # --- Bell arpeggio (sparkles through the bar) ---
        for step, (p, note) in enumerate([
            (0, chord_notes[0]), (3, chord_notes[1]), (6, chord_notes[2]),
            (10, chord_notes[1])
        ]):
            track.add(bell(hz(midi(note)) * 2.0, 0.35, vol=0.11),
                      bar_start + p * sixteenth)

        # --- Drums ---
        # kick on 1 & 3 (+ pickup), snare on 2 & 4, hats on 8ths
        track.add(kick(0.40), bar_start + 0 * sixteenth)
        track.add(kick(0.36), bar_start + 8 * sixteenth)
        if bi % 2 == 1:
            track.add(kick(0.28), bar_start + 14 * sixteenth)
        track.add(snare(0.20), bar_start + 4 * sixteenth)
        track.add(snare(0.22), bar_start + 12 * sixteenth)
        for h in range(8):
            track.add(hat(0.10 if h % 2 == 0 else 0.065), bar_start + h * 2 * sixteenth)


def main():
    bar_len = 4 * BEAT
    # 24 bars: A (8) + B (8) + A (8) = 3 * 8 * bar_len ≈ 40.6 s
    total_bars = 24
    total_secs = total_bars * bar_len + 0.6  # tail so the loop joins smoothly
    track = Track(total_secs)

    # Bass pattern variants: 8th-note bounce with a fifth on the offbeat
    bass_a = [
        [(0, 2), (2, 2), (3, 2), (5, 2), (6, 2), (7, 2), (9, 2), (11, 2), (12, 2), (14, 2)],
        [(0, 2), (2, 2), (3, 2), (5, 2), (6, 2), (7, 2), (9, 2), (11, 2), (12, 2), (14, 2)],
        [(0, 2), (2, 2), (4, 2), (6, 2), (8, 2), (10, 2), (12, 2), (14, 2)],
        [(0, 2), (2, 2), (4, 2), (6, 2), (8, 2), (10, 2), (12, 2), (14, 2)],
    ]
    bass_b = [
        [(0, 4), (4, 4), (8, 4), (12, 4)],
        [(0, 4), (4, 4), (8, 4), (12, 4)],
        [(0, 3), (3, 3), (6, 3), (9, 3), (12, 4)],
        [(0, 4), (4, 4), (8, 4), (12, 4)],
    ]

    build_section(track, 0, 8, HOOK_A, bass_a, lead_vol=0.27)
    build_section(track, 8, 8, HOOK_B, bass_b, lead_vol=0.24)
    build_section(track, 16, 8, HOOK_A, bass_a, lead_vol=0.27)

    # Gentle fade at the very end so the loop seam is clean
    tail = int(0.25 * SR)
    for i in range(tail):
        idx = track.n - 1 - i
        if idx >= 0:
            track.buf[idx] *= (i / tail)
    # Fade in first 8 ms
    fi = int(0.008 * SR)
    for i in range(fi):
        track.buf[i] *= i / fi

    # DC-blocking one-pole high-pass (removes the pulse-wave offset that would
    # otherwise cause a DC thump and eat headroom). Cutoff ~25 Hz.
    rc = 1.0 / (2.0 * math.pi * 25.0)
    dt = 1.0 / SR
    alpha = rc / (rc + dt)
    prev_x = 0.0
    prev_y = 0.0
    hp = [0.0] * track.n
    for i, x in enumerate(track.buf):
        y = alpha * (prev_y + x - prev_x)
        prev_x = x
        prev_y = y
        hp[i] = y
    track.buf = hp

    # Soft-clip / normalize to -1 dBFS
    peak = max(abs(v) for v in track.buf) or 1.0
    target = 0.89
    scale = target / peak
    clipped = 0
    for i, v in enumerate(track.buf):
        v *= scale
        # soft saturation
        if v > 1.0:
            v = 0.98
            clipped += 1
        elif v < -1.0:
            v = -0.98
            clipped += 1
        track.buf[i] = v

    # Write 16-bit stereo WAV (slight widening via short delay on right channel)
    delay = int(0.012 * SR)
    frames = bytearray()
    for i in range(track.n):
        l = track.buf[i]
        r = track.buf[i - delay] if i >= delay else 0.0
        li = max(-32768, min(32767, int(l * 32767)))
        ri = max(-32768, min(32767, int(r * 32767)))
        frames += struct.pack('<hh', li, ri)

    out_path = 'Assets/CasualGameBGM05/BGM_05.wav'
    with wave.open(out_path, 'wb') as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(bytes(frames))

    dur = track.n / SR
    print(f'wrote {out_path}: {dur:.2f}s, peak={peak:.3f}, soft-clipped={clipped}')


if __name__ == '__main__':
    main()
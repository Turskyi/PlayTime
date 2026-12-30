#!/usr/bin/env python3
"""Compose BGM_06.wav — 'Dnipro Glacial Abysses', a crystalline looping frost chiptune.

Pure-Python synthesis (no numpy): shimmering ice-celesta FM bells, crisp 12.5%/25%
pulse leads, glassy frost arpeggio cascades, arctic wind pad, tight triangle bass,
and punchy chiptune percussion. Key: E minor (with bright Dorian/C# frost accents),
150 BPM, 32 bars (A-B-C-A) ≈ 51.2 s seamless loop.
"""
import math
import struct
import wave

SR = 44100
BPM = 150.0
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


def pulse(freq, dur, duty=0.125, vol=0.24, vibrato=0.0):
    n = int(dur * SR)
    out = [0.0] * n
    phase = 0.0
    for i in range(n):
        t = i / SR
        vib = 1.0 + (vibrato * math.sin(2.0 * math.pi * 6.0 * t) if vibrato and t > 0.08 else 0.0)
        phase += (freq * vib) / SR
        p = phase - int(phase)
        out[i] = 1.0 if p < duty else -1.0
    env = envelope(n, 0.005, 0.045, 0.72, 0.055, max(0.0, dur - 0.105))
    return [out[i] * env[i] * vol for i in range(n)]


def ice_celesta(freq, dur, vol=0.22):
    """Glassy FM ice chime: sharp crystalline transient and shimmering decay."""
    n = int(dur * SR)
    out = [0.0] * n
    mod_ratio = 3.0
    for i in range(n):
        t = i / SR
        mod_idx = 2.2 * math.exp(-t * 14.0)
        mod = mod_idx * math.sin(2.0 * math.pi * freq * mod_ratio * t)
        carrier = (
            0.70 * math.sin(2.0 * math.pi * freq * t + mod)
            + 0.22 * math.sin(2.0 * math.pi * freq * 2.0 * t)
            + 0.10 * math.sin(2.0 * math.pi * freq * 4.0 * t)
        )
        decay = math.exp(-t * 5.2)
        out[i] = carrier * decay
    env = envelope(n, 0.002, 0.015, 0.95, 0.05, max(0.0, dur - 0.067))
    return [out[i] * env[i] * vol for i in range(n)]


def triangle(freq, dur, vol=0.34):
    n = int(dur * SR)
    out = [0.0] * n
    phase = 0.0
    for i in range(n):
        phase += freq / SR
        p = phase - int(phase)
        out[i] = 4.0 * abs(p - 0.5) - 1.0
    env = envelope(n, 0.004, 0.035, 0.85, 0.045, max(0.0, dur - 0.084))
    return [out[i] * env[i] * vol for i in range(n)]


def frost_pad(freq, dur, vol=0.075):
    """Cool airy aurora pad: detuned pure sines + soft fifth shimmer."""
    n = int(dur * SR)
    out = [0.0] * n
    f1 = freq * 0.9985
    f2 = freq * 1.0015
    f3 = freq * 1.5
    for i in range(n):
        t = i / SR
        out[i] = (
            0.46 * math.sin(2.0 * math.pi * f1 * t)
            + 0.46 * math.sin(2.0 * math.pi * f2 * t)
            + 0.18 * math.sin(2.0 * math.pi * f3 * t) * (0.5 + 0.5 * math.sin(2.0 * math.pi * 0.35 * t))
        )
    env = envelope(n, 0.28, 0.12, 0.82, 0.38, max(0.0, dur - 0.78))
    return [out[i] * env[i] * vol for i in range(n)]


def wind_swell(dur, vol=0.055):
    """Gentle high-passed arctic breeze noise burst for glacial atmosphere."""
    n = int(dur * SR)
    out = [0.0] * n
    seed = 202606
    lp = 0.0
    hp = 0.0
    prev = 0.0
    for i in range(n):
        seed = (1103515245 * seed + 12345) & 0x7FFFFFFF
        noise = (seed / 0x3FFFFFFF) - 1.0
        lp += 0.08 * (noise - lp)
        hp = 0.92 * (hp + lp - prev)
        prev = lp
        t = i / n
        swell = math.sin(math.pi * t) ** 1.4
        out[i] = hp * swell * vol
    return out


def kick(vol=0.38):
    n = int(0.14 * SR)
    out = [0.0] * n
    for i in range(n):
        t = i / SR
        f = 135.0 * math.exp(-t * 32.0) + 42.0
        out[i] = math.sin(2.0 * math.pi * f * t) * math.exp(-t * 24.0) * vol
    return out


def crisp_snare(vol=0.19):
    n = int(0.11 * SR)
    out = [0.0] * n
    seed = 98765
    for i in range(n):
        seed = (1103515245 * seed + 12345) & 0x7FFFFFFF
        noise = (seed / 0x3FFFFFFF) - 1.0
        t = i / SR
        out[i] = (noise * 0.80 + math.sin(2.0 * math.pi * 220.0 * t) * 0.35) * math.exp(-t * 32.0) * vol
    return out


def ice_hat(vol=0.09, length=0.038):
    n = int(length * SR)
    out = [0.0] * n
    seed = 424242
    prev = 0.0
    for i in range(n):
        seed = (1103515245 * seed + 12345) & 0x7FFFFFFF
        noise = (seed / 0x3FFFFFFF) - 1.0
        hp = noise - prev
        prev = noise
        t = i / SR
        out[i] = hp * 0.55 * math.exp(-t * 85.0) * vol
    return out


class Track:
    def __init__(self, secs):
        self.n = int(secs * SR)
        self.buf = [0.0] * self.n

    def add(self, samples, start_sec):
        s0 = int(start_sec * SR)
        end = min(self.n, s0 + len(samples))
        for i in range(max(0, s0), end):
            self.buf[i] += samples[i - s0]


# ----------------------------------------------------------------------------
# Composition: E minor glacial motifs (16 sixteenth notes per bar)
# ----------------------------------------------------------------------------
HOOK_A = [
    [('E5', 2), ('G5', 2), ('B5', 2), ('F#5', 2), ('G5', 2), ('E5', 2), ('D5', 2), ('B4', 2)],
    [('C5', 2), ('E5', 2), ('G5', 3), ('F#5', 1), ('E5', 2), ('D5', 2), ('B4', 4)],
    [('A4', 2), ('C5', 2), ('E5', 2), ('G5', 2), ('F#5', 2), ('D5', 2), ('C5', 2), ('A4', 2)],
    [('B4', 2), ('D#5', 2), ('F#5', 2), ('A5', 2), ('G5', 2), ('F#5', 2), ('D#5', 2), ('B4', 2)],
    [('E5', 2), ('B5', 2), ('A5', 2), ('G5', 2), ('F#5', 2), ('G5', 2), ('E5', 2), (None, 2)],
    [('G5', 2), ('F#5', 2), ('E5', 2), ('D5', 2), ('C5', 2), ('E5', 2), ('G5', 4)],
    [('A5', 2), ('G5', 2), ('F#5', 2), ('E5', 2), ('D5', 2), ('F#5', 2), ('A5', 2), ('G5', 2)],
    [('F#5', 4), ('D#5', 2), ('F#5', 2), ('B5', 4), (None, 2), ('B4', 2)],
]

HOOK_B = [
    [('C5', 3), ('E5', 1), ('G5', 2), ('B5', 2), ('A5', 4), ('G5', 4)],
    [('D5', 3), ('F#5', 1), ('A5', 2), ('C6', 2), ('B5', 4), ('A5', 4)],
    [('E5', 2), ('G5', 2), ('B5', 2), ('E6', 2), ('D6', 2), ('B5', 2), ('G5', 4)],
    [('A5', 2), ('G5', 2), ('F#5', 2), ('E5', 2), ('D#5', 4), ('B4', 4)],
    [('C5', 2), ('G5', 2), ('E5', 2), ('B5', 2), ('A5', 4), ('E5', 4)],
    [('D5', 2), ('A5', 2), ('F#5', 2), ('D6', 2), ('C6', 4), ('A5', 4)],
    [('B4', 2), ('E5', 2), ('G5', 2), ('B5', 2), ('D6', 4), ('B5', 4)],
    [('C6', 2), ('B5', 2), ('A5', 2), ('F#5', 2), ('B5', 4), (None, 4)],
]

# Crystalline bridge: sparse icy celesta interplay over aurora wind swells
HOOK_C = [
    [(None, 4), ('B5', 2), ('G5', 2), ('E5', 4), ('F#5', 4)],
    [(None, 4), ('A5', 2), ('F#5', 2), ('D5', 4), ('E5', 4)],
    [(None, 4), ('G5', 2), ('E5', 2), ('C5', 4), ('D5', 4)],
    [('D#5', 4), ('F#5', 4), ('B5', 4), ('A5', 2), ('F#5', 2)],
    [('E6', 2), ('D6', 2), ('B5', 2), ('G5', 2), ('F#5', 4), ('E5', 4)],
    [('D6', 2), ('C6', 2), ('A5', 2), ('F#5', 2), ('E5', 4), ('D5', 4)],
    [('C6', 2), ('B5', 2), ('G5', 2), ('E5', 2), ('D#5', 4), ('F#5', 4)],
    [('B5', 4), ('A5', 4), ('F#5', 4), ('D#5', 4)],
]

CHORDS_A = [
    ('E2', ['E3', 'G3', 'B3']),
    ('C2', ['C3', 'E3', 'G3']),
    ('A2', ['A3', 'C4', 'E4']),
    ('B2', ['B3', 'D#4', 'F#4']),
    ('E2', ['E3', 'G3', 'B3']),
    ('G2', ['G3', 'B3', 'D4']),
    ('A2', ['A3', 'C4', 'E4']),
    ('B2', ['B3', 'D#4', 'F#4']),
]

CHORDS_B = [
    ('C2', ['C3', 'E3', 'G3', 'B3']),
    ('D2', ['D3', 'F#3', 'A3', 'C4']),
    ('E2', ['E3', 'G3', 'B3']),
    ('B2', ['B3', 'D#4', 'F#4']),
    ('C2', ['C3', 'E3', 'G3']),
    ('D2', ['D3', 'F#3', 'A3']),
    ('E2', ['E3', 'G3', 'B3']),
    ('B2', ['B3', 'D#4', 'F#4']),
]

CHORDS_C = [
    ('E2', ['E3', 'B3', 'G4']),
    ('D2', ['D3', 'A3', 'F#4']),
    ('C2', ['C3', 'G3', 'E4']),
    ('B2', ['B3', 'D#4', 'F#4']),
    ('E2', ['E3', 'B3', 'G4']),
    ('D2', ['D3', 'A3', 'F#4']),
    ('C2', ['C3', 'G3', 'E4']),
    ('B2', ['B3', 'D#4', 'F#4']),
]


def build_section(track, start_bar, bars, chords, bass_pat, lead_vol=0.22, celesta_vol=0.14, drums=True, duty=0.125):
    bar_len = 4 * BEAT
    for bi in range(len(bars)):
        bar = bars[bi]
        bar_start = (start_bar + bi) * bar_len
        bass_note, chord_notes = chords[bi % len(chords)]

        # Lead (crisp 12.5%/25% pulse) + gentle ice-celesta double
        pos = 0
        for note, length in bar:
            if note is not None:
                f = hz(midi(note))
                dur = length * SIX * 0.90
                track.add(pulse(f, dur, duty=duty, vol=lead_vol, vibrato=0.004), bar_start + pos * SIX)
                track.add(ice_celesta(f, dur * 1.15, vol=celesta_vol * 0.6), bar_start + pos * SIX)
            pos += length

        # Fast shimmering ice-celesta 16th-note arpeggios
        arp_notes = [chord_notes[0], chord_notes[1], chord_notes[2], chord_notes[1]]
        for step in (0, 2, 4, 6, 8, 10, 12, 14):
            an = arp_notes[(step // 2) % len(arp_notes)]
            track.add(ice_celesta(hz(midi(an)) * 2.0, 0.24, vol=celesta_vol * 0.55), bar_start + step * SIX)

        # Bassline (triangle wave)
        bf = hz(midi(bass_note))
        for p, length in bass_pat[bi % len(bass_pat)]:
            freq = bf if (p % 8 != 6) else bf * 1.5
            track.add(triangle(freq, length * SIX * 0.85, vol=0.33), bar_start + p * SIX)

        # Airy aurora pad
        for cnote in chord_notes[:3]:
            track.add(frost_pad(hz(midi(cnote)), bar_len * 0.98, vol=0.06), bar_start)

        # Percussion
        if drums:
            track.add(kick(0.36), bar_start + 0 * SIX)
            track.add(kick(0.32), bar_start + 8 * SIX)
            if bi % 2 == 1:
                track.add(kick(0.24), bar_start + 13 * SIX)
            track.add(crisp_snare(0.18), bar_start + 4 * SIX)
            track.add(crisp_snare(0.20), bar_start + 12 * SIX)
            for h in range(16):
                if h % 2 == 0 or (h == 15 and bi % 2 == 1):
                    track.add(ice_hat(0.11 if h % 4 == 0 else 0.065), bar_start + h * SIX)
        else:
            # Sparse crystalline pulse during bridge
            track.add(kick(0.22), bar_start)
            for h in (4, 8, 12):
                track.add(ice_hat(0.055), bar_start + h * SIX)


def main():
    bar_len = 4 * BEAT
    total_bars = 32
    total_secs = total_bars * bar_len
    track = Track(total_secs + 0.5)

    bass_fast = [
        [(0, 2), (2, 2), (4, 2), (6, 2), (8, 2), (10, 2), (12, 2), (14, 2)],
        [(0, 2), (2, 2), (3, 1), (4, 2), (6, 2), (8, 2), (10, 2), (12, 2), (14, 2)],
    ]
    bass_glide = [
        [(0, 4), (4, 4), (8, 4), (12, 4)],
        [(0, 4), (4, 2), (6, 2), (8, 4), (12, 4)],
    ]

    build_section(track, 0, HOOK_A, CHORDS_A, bass_fast, lead_vol=0.21, celesta_vol=0.14, drums=True, duty=0.125)
    build_section(track, 8, HOOK_B, CHORDS_B, bass_fast, lead_vol=0.22, celesta_vol=0.15, drums=True, duty=0.25)
    build_section(track, 16, HOOK_C, CHORDS_C, bass_glide, lead_vol=0.14, celesta_vol=0.18, drums=False, duty=0.125)
    build_section(track, 24, HOOK_A, CHORDS_A, bass_fast, lead_vol=0.22, celesta_vol=0.15, drums=True, duty=0.125)

    # Atmospheric arctic wind sweeps entering B, C, and looping back into A
    for bar_idx in (7, 15, 23, 31):
        track.add(wind_swell(bar_len * 1.15, vol=0.075), bar_idx * bar_len)

    # Clean loop-point fade (tiny tail wrapped seamlessly to start? Simple smooth taper + 6 ms fade-in)
    tail = int(0.18 * SR)
    for i in range(tail):
        idx = track.n - 1 - i
        if idx >= 0:
            track.buf[idx] *= (i / tail)
    fi = int(0.008 * SR)
    for i in range(fi):
        track.buf[i] *= (i / fi)

    # DC blocker (25 Hz high-pass)
    rc = 1.0 / (2.0 * math.pi * 25.0)
    dt = 1.0 / SR
    alpha = rc / (rc + dt)
    prev_x = prev_y = 0.0
    hp = [0.0] * track.n
    for i, x in enumerate(track.buf):
        y = alpha * (prev_y + x - prev_x)
        prev_x = x
        prev_y = y
        hp[i] = y
    track.buf = hp

    # Normalize to -1 dBFS
    peak = max(abs(v) for v in track.buf) or 1.0
    scale = 0.89 / peak
    delay = int(0.014 * SR)  # subtle stereo ice-canyon width
    frames = bytearray()
    for i in range(track.n):
        l = max(-0.98, min(0.98, track.buf[i] * scale))
        r = max(-0.98, min(0.98, (track.buf[i - delay] if i >= delay else 0.0) * scale))
        frames += struct.pack('<hh', int(l * 32767), int(r * 32767))

    out_path = 'Assets/CasualGameBGM05/BGM_06.wav'
    with wave.open(out_path, 'wb') as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(bytes(frames))

    print(f'wrote {out_path}: {track.n / SR:.2f}s, peak={peak:.3f}')


if __name__ == '__main__':
    main()

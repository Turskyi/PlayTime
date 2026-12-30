#!/usr/bin/env python3
"""Compose BGM_07.wav — 'Prairie Shield Citadel', a heroic fortress march chiptune.

Pure-Python synthesis (no numpy): brassy 25%/50% pulse fanfare leads, bandura-inspired
plucked folk fifth arpeggios, warm prairie drone pad, punchy marching snare rolls,
booming timpani kicks, and driving octave bass. Key: D Dorian -> D Major heroic lift,
132 BPM marching cadence, 32 bars (A-B-C-A) ≈ 58.18 s seamless loop.
"""
import math
import random
import struct
import wave

SR = 44100
BPM = 132.0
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


def brass_pulse(freq, dur, duty=0.25, vol=0.22, vibrato=0.0045):
    """Heroic fortress horn/trumpet pulse wave with slight swell and vibrato."""
    n = int(dur * SR)
    out = [0.0] * n
    phase = 0.0
    phase2 = 0.0
    detune = 1.003
    for i in range(n):
        t = i / SR
        vib = 1.0 + (vibrato * math.sin(2.0 * math.pi * 5.6 * t) if t > 0.09 else 0.0)
        phase += (freq * vib) / SR
        phase2 += (freq * detune * vib) / SR
        p1 = 1.0 if (phase - int(phase)) < duty else -1.0
        p2 = 1.0 if (phase2 - int(phase2)) < 0.5 else -1.0
        out[i] = 0.68 * p1 + 0.32 * p2
    env = envelope(n, 0.012, 0.055, 0.78, 0.06, max(0.0, dur - 0.127))
    return [out[i] * env[i] * vol for i in range(n)]


def bandura_pluck(freq, dur, vol=0.16):
    """Ukrainian bandura-inspired crisp folk pluck with harmonic shimmer."""
    n = int(dur * SR)
    out = [0.0] * n
    for i in range(n):
        t = i / SR
        body = (
            0.62 * math.sin(2.0 * math.pi * freq * t) * math.exp(-t * 6.5)
            + 0.28 * math.sin(2.0 * math.pi * freq * 2.0 * t) * math.exp(-t * 9.5)
            + 0.14 * math.sin(2.0 * math.pi * freq * 3.0 * t) * math.exp(-t * 14.0)
            + 0.08 * math.sin(2.0 * math.pi * freq * 4.0 * t) * math.exp(-t * 20.0)
        )
        out[i] = body
    env = envelope(n, 0.002, 0.02, 0.9, 0.04, max(0.0, dur - 0.062))
    return [out[i] * env[i] * vol for i in range(n)]


def bass_march(freq, dur, vol=0.33):
    """Tight fortress triangle+square octave march bass."""
    n = int(dur * SR)
    out = [0.0] * n
    phase = 0.0
    for i in range(n):
        phase += freq / SR
        p = phase - int(phase)
        tri = 4.0 * abs(p - 0.5) - 1.0
        sq = 0.25 if p < 0.5 else -0.25
        out[i] = 0.80 * tri + sq
    env = envelope(n, 0.004, 0.035, 0.82, 0.045, max(0.0, dur - 0.084))
    return [out[i] * env[i] * vol for i in range(n)]


def prairie_pad(freqs, dur, vol=0.055):
    """Warm open-fifth prairie horizon drone pad."""
    n = int(dur * SR)
    out = [0.0] * n
    for f in freqs:
        for i in range(n):
            t = i / SR
            out[i] += 0.65 * math.sin(2.0 * math.pi * f * t) + 0.35 * math.sin(2.0 * math.pi * f * 1.5 * t)
    norm = max(1, len(freqs))
    env = envelope(n, 0.14, 0.2, 0.85, 0.22, max(0.0, dur - 0.56))
    return [(out[i] / norm) * env[i] * vol for i in range(n)]


def timpani_kick(vol=0.38):
    n = int(0.16 * SR)
    out = [0.0] * n
    phase = 0.0
    for i in range(n):
        t = i / SR
        freq = 128.0 * math.exp(-t * 24.0) + 46.0
        phase += freq / SR
        out[i] = math.sin(2.0 * math.pi * phase) * math.exp(-t * 14.0) * vol
    return out


def march_snare(rng, vol=0.22, dur=0.085):
    n = int(dur * SR)
    out = [0.0] * n
    prev = 0.0
    for i in range(n):
        t = i / SR
        white = rng.uniform(-1.0, 1.0)
        hp = white - 0.5 * prev
        prev = white
        body = math.sin(2.0 * math.pi * 195.0 * t) * math.exp(-t * 48.0) * 0.45
        out[i] = (hp * math.exp(-t * 28.0) + body) * vol
    return out


def clash_cymbal(rng, vol=0.14, dur=0.28):
    n = int(dur * SR)
    out = [0.0] * n
    prev = 0.0
    for i in range(n):
        t = i / SR
        white = rng.uniform(-1.0, 1.0)
        hp = white - 0.72 * prev
        prev = white
        out[i] = hp * math.exp(-t * 9.0) * vol
    return out


def mix_at(buf, start_sec, samples):
    total = len(buf)
    idx0 = int(round(start_sec * SR))
    for i, s in enumerate(samples):
        buf[(idx0 + i) % total] += s


def main():
    bars = 32
    bar_sec = BEAT * 4.0
    total_sec = bars * bar_sec
    total_samples = int(round(total_sec * SR))
    buf = [0.0] * total_samples
    rng = random.Random(707)

    # Chord progression: 8-bar sections (A: March, B: Watchtower, C: Tryzub Triumph, A': Reprise)
    chords_A = [
        ('D3', 'A3', 'D4', 'F4'),   # Dm
        ('C3', 'G3', 'C4', 'E4'),   # C
        ('A#2', 'F3', 'A#3', 'D4'), # Bb
        ('A2', 'E3', 'A3', 'C#4'),  # A
        ('D3', 'A3', 'D4', 'F4'),   # Dm
        ('G2', 'D3', 'G3', 'B3'),   # G (Dorian lift!)
        ('A#2', 'F3', 'A#3', 'D4'), # Bb
        ('A2', 'E3', 'A3', 'C#4'),  # A
    ]
    chords_B = [
        ('F2', 'C3', 'F3', 'A3'),   # F
        ('C3', 'G3', 'C4', 'E4'),   # C
        ('G2', 'D3', 'G3', 'A#3'),  # Gm
        ('D3', 'A3', 'D4', 'F4'),   # Dm
        ('A#2', 'F3', 'A#3', 'D4'), # Bb
        ('F2', 'C3', 'F3', 'A3'),   # F
        ('G2', 'D3', 'G3', 'A#3'),  # Gm
        ('A2', 'E3', 'A3', 'C#4'),  # A7 drive
    ]
    chords_C = [
        ('D3', 'A3', 'D4', 'F#4'),  # D major triumph!
        ('G2', 'D3', 'G3', 'B3'),   # G
        ('A2', 'E3', 'A3', 'C#4'),  # A
        ('D3', 'A3', 'D4', 'F#4'),  # D
        ('B2', 'F#3', 'B3', 'D4'),  # Bm
        ('G2', 'D3', 'G3', 'B3'),   # G
        ('A2', 'E3', 'A3', 'C#4'),  # A
        ('A2', 'E3', 'A3', 'G4'),   # A7 turnaround
    ]
    progression = chords_A + chords_B + chords_C + chords_A

    # Heroic fortress fanfare melodies: list of (beat_offset, duration_beats, note_name) per bar
    mel_A = [
        [(0.0, 0.75, 'D5'), (0.75, 0.25, 'D5'), (1.0, 0.5, 'F5'), (1.5, 0.5, 'G5'), (2.0, 1.0, 'A5'), (3.0, 1.0, 'G5')],
        [(0.0, 1.0, 'E5'), (1.0, 0.5, 'C5'), (1.5, 0.5, 'E5'), (2.0, 1.0, 'G5'), (3.0, 0.5, 'F5'), (3.5, 0.5, 'E5')],
        [(0.0, 1.0, 'D5'), (1.0, 0.5, 'F5'), (1.5, 0.5, 'D5'), (2.0, 1.5, 'A#4'), (3.5, 0.5, 'C5')],
        [(0.0, 0.75, 'C#5'), (0.75, 0.25, 'D5'), (1.0, 1.0, 'E5'), (2.0, 1.0, 'A4'), (3.0, 0.5, 'C#5'), (3.5, 0.5, 'E5')],
        [(0.0, 0.75, 'F5'), (0.75, 0.25, 'G5'), (1.0, 1.0, 'A5'), (2.0, 0.5, 'D6'), (2.5, 0.5, 'C6'), (3.0, 1.0, 'A5')],
        [(0.0, 1.0, 'B5'), (1.0, 0.5, 'G5'), (1.5, 0.5, 'A5'), (2.0, 1.0, 'B5'), (3.0, 1.0, 'G5')],
        [(0.0, 1.0, 'A5'), (1.0, 0.5, 'F5'), (1.5, 0.5, 'D5'), (2.0, 1.0, 'F5'), (3.0, 1.0, 'G5')],
        [(0.0, 1.5, 'E5'), (1.5, 0.5, 'D5'), (2.0, 1.0, 'C#5'), (3.0, 0.5, 'E5'), (3.5, 0.5, 'A5')],
    ]
    mel_B = [
        [(0.0, 1.0, 'A5'), (1.0, 0.5, 'F5'), (1.5, 0.5, 'A5'), (2.0, 1.5, 'C6'), (3.5, 0.5, 'A#5')],
        [(0.0, 1.0, 'G5'), (1.0, 1.0, 'E5'), (2.0, 0.5, 'G5'), (2.5, 0.5, 'A5'), (3.0, 1.0, 'G5')],
        [(0.0, 0.75, 'G5'), (0.75, 0.25, 'A5'), (1.0, 1.0, 'A#5'), (2.0, 1.0, 'D5'), (3.0, 1.0, 'G5')],
        [(0.0, 1.5, 'F5'), (1.5, 0.5, 'E5'), (2.0, 1.0, 'D5'), (3.0, 0.5, 'F5'), (3.5, 0.5, 'A5')],
        [(0.0, 1.0, 'A#5'), (1.0, 0.5, 'A5'), (1.5, 0.5, 'G5'), (2.0, 1.0, 'F5'), (3.0, 1.0, 'D5')],
        [(0.0, 0.75, 'C5'), (0.75, 0.25, 'F5'), (1.0, 1.0, 'A5'), (2.0, 1.5, 'C6'), (3.5, 0.5, 'A5')],
        [(0.0, 1.0, 'A#5'), (1.0, 0.5, 'A5'), (1.5, 0.5, 'A#5'), (2.0, 1.0, 'G5'), (3.0, 1.0, 'D5')],
        [(0.0, 0.5, 'E5'), (0.5, 0.5, 'F5'), (1.0, 0.5, 'G5'), (1.5, 0.5, 'A5'), (2.0, 1.0, 'A5'), (3.0, 0.5, 'C#5'), (3.5, 0.5, 'E5')],
    ]
    mel_C = [
        [(0.0, 0.75, 'F#5'), (0.75, 0.25, 'G5'), (1.0, 1.0, 'A5'), (2.0, 1.0, 'D6'), (3.0, 1.0, 'A5')],
        [(0.0, 1.0, 'B5'), (1.0, 0.5, 'G5'), (1.5, 0.5, 'B5'), (2.0, 1.5, 'D6'), (3.5, 0.5, 'B5')],
        [(0.0, 1.0, 'C#6'), (1.0, 0.5, 'A5'), (1.5, 0.5, 'C#6'), (2.0, 1.0, 'E6'), (3.0, 1.0, 'C#6')],
        [(0.0, 2.0, 'D6'), (2.0, 0.5, 'A5'), (2.5, 0.5, 'F#5'), (3.0, 1.0, 'A5')],
        [(0.0, 1.0, 'D6'), (1.0, 0.5, 'B5'), (1.5, 0.5, 'F#5'), (2.0, 1.5, 'B5'), (3.5, 0.5, 'A5')],
        [(0.0, 1.0, 'G5'), (1.0, 0.5, 'B5'), (1.5, 0.5, 'D6'), (2.0, 1.0, 'B5'), (3.0, 1.0, 'G5')],
        [(0.0, 0.75, 'A5'), (0.75, 0.25, 'B5'), (1.0, 1.0, 'C#6'), (2.0, 1.0, 'A5'), (3.0, 1.0, 'E5')],
        [(0.0, 0.5, 'A5'), (0.5, 0.5, 'G5'), (1.0, 0.5, 'F#5'), (1.5, 0.5, 'E5'), (2.0, 1.0, 'C#5'), (3.0, 1.0, 'E5')],
    ]
    melody = mel_A + mel_B + mel_C + mel_A

    # Harmonize melody with royal brass fifths/thirds during C section and reprise
    for b in range(bars):
        t0 = b * bar_sec
        chord = progression[b]
        root_m = midi(chord[0])
        third_m = midi(chord[3]) - 12
        fifth_m = midi(chord[1])

        # Prairie horizon drone pad (whole bar)
        mix_at(buf, t0, prairie_pad([hz(root_m), hz(fifth_m)], bar_sec, vol=0.055 if b < 16 or b >= 24 else 0.07))

        # Driving marching octave bass
        bass_pat = [
            (0.0, 0.75, root_m - 12),
            (0.75, 0.25, root_m),
            (1.0, 0.75, root_m - 12),
            (1.75, 0.25, fifth_m - 12),
            (2.0, 0.75, root_m - 12),
            (2.75, 0.25, third_m - 12 if third_m - 12 >= 36 else root_m),
            (3.0, 0.5, fifth_m - 12),
            (3.5, 0.5, root_m - 12 if b % 2 == 0 else root_m),
        ]
        for off, d, mn in bass_pat:
            mix_at(buf, t0 + off * BEAT, bass_march(hz(mn), d * BEAT * 0.9, vol=0.30))

        # Bandura-inspired folk arpeggio plucks (16th-note pulse every half beat)
        arp_notes = [midi(chord[0]) + 12, midi(chord[1]) + 12, midi(chord[2]) + 12, midi(chord[3]) + 12]
        arp_idx = [0, 1, 2, 3, 2, 1, 3, 2]
        for step in range(8):
            note_m = arp_notes[arp_idx[step]]
            mix_at(buf, t0 + step * 0.5 * BEAT, bandura_pluck(hz(note_m), 0.28, vol=0.14 if b >= 8 else 0.11))

        # Brass fanfare lead melody
        for off, d, nname in melody[b]:
            mn = midi(nname)
            duty = 0.25 if b < 16 else 0.375
            vol = 0.20 if b < 24 else 0.22
            mix_at(buf, t0 + off * BEAT, brass_pulse(hz(mn), d * BEAT * 0.92, duty=duty, vol=vol))
            # Counter-harmony brass a fifth/third down in triumphant section C & reprise
            if 16 <= b < 24:
                mix_at(buf, t0 + off * BEAT, brass_pulse(hz(mn - 5), d * BEAT * 0.90, duty=0.125, vol=0.09, vibrato=0.002))
            elif b >= 24 and d >= 0.75:
                mix_at(buf, t0 + off * BEAT, brass_pulse(hz(mn - 7), d * BEAT * 0.88, duty=0.5, vol=0.075, vibrato=0.002))

        # Marching percussion: timpani kicks + crisp military snare + section crash cymbals
        mix_at(buf, t0 + 0.0 * BEAT, timpani_kick(vol=0.36))
        mix_at(buf, t0 + 2.0 * BEAT, timpani_kick(vol=0.33))
        if b % 4 == 3:
            mix_at(buf, t0 + 3.5 * BEAT, timpani_kick(vol=0.28))

        mix_at(buf, t0 + 1.0 * BEAT, march_snare(rng, vol=0.21))
        mix_at(buf, t0 + 3.0 * BEAT, march_snare(rng, vol=0.22))
        # Snare pickup roll on every 4th bar (classic fortress march feel!)
        if b % 4 == 3:
            for s_off, s_vol in [(3.25, 0.11), (3.5, 0.14), (3.625, 0.15), (3.75, 0.17), (3.875, 0.19)]:
                mix_at(buf, t0 + s_off * BEAT, march_snare(rng, vol=s_vol, dur=0.055))
        elif b % 2 == 1:
            mix_at(buf, t0 + 2.75 * BEAT, march_snare(rng, vol=0.11, dur=0.055))

        if b in (0, 8, 16, 24):
            mix_at(buf, t0, clash_cymbal(rng, vol=0.15, dur=0.45))

    # Peak normalize cleanly to -1.5 dBFS
    peak = max(abs(x) for x in buf) or 1.0
    gain = 0.84 / peak
    pcm = bytearray()
    for s in buf:
        val = max(-1.0, min(1.0, s * gain))
        pcm += struct.pack('<h', int(round(val * 32767.0)))

    out_path = "Assets/CasualGameBGM05/BGM_07.wav"
    with wave.open(out_path, 'wb') as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm)
    print(f"Wrote {out_path}: {total_sec:.2f}s ({total_samples} samples, peak_in={peak:.3f})")


if __name__ == '__main__':
    main()

"""Original synthesized score and Foley. No external recordings or dependencies."""
from array import array
from pathlib import Path
import math
import random
import struct
import wave

RATE = 32000
OUT = Path(__file__).resolve().parents[2] / 'Unity_30Upgrade_Tasks/Assets/Resources/Audio'
OUT.mkdir(parents=True, exist_ok=True)

def write(name, samples, peak):
    maximum = max(abs(v) for v in samples) or 1
    pcm = array('h', (round(v / maximum * peak * 32767) for v in samples))
    with wave.open(str(OUT / (name + '.wav')), 'wb') as wav:
        wav.setparams((1, 2, RATE, 0, 'NONE', 'not compressed'))
        wav.writeframes(pcm.tobytes())

beat = .6
length = 64 * beat
score = array('f', [0]) * round(length * RATE)
chords = [(50, 57, 65), (46, 53, 62), (48, 57, 65), (48, 55, 64)]
motif = [74, 77, 81, 77, 72, 74, 69, 72, 74, 77, 79, 77, 76, 72, 69, 72]

def note(start, midi, duration, gain, pad=False):
    freq = 440 * 2 ** ((midi - 69) / 12)
    for j in range(round(duration * RATE)):
        t = j / RATE
        if pad:
            env = math.sin(math.pi * t / duration) ** 2
            signal = math.sin(2 * math.pi * freq * t) + .16 * math.sin(2 * math.pi * freq * 2 * t)
        else:
            env = (1 - math.exp(-t * 110)) * math.exp(-t * 3.5) * (1 - t / duration) ** 2
            signal = math.sin(2 * math.pi * freq * t) + .23 * math.sin(2 * math.pi * freq * 2 * t) + .07 * math.sin(2 * math.pi * freq * 3 * t)
        score[(round(start * RATE) + j) % len(score)] += gain * env * signal

for bar in range(16):
    chord = chords[bar % 4]
    for midi in chord:
        note(bar * 4 * beat, midi, beat * 4.4, .07, True)
    for step in range(8):
        note((bar * 4 + step * .5) * beat, chord[step % 3] + 12, 1.5, .11)
    for step in range(2):
        midi = motif[(bar * 2 + step) % len(motif)]
        note((bar * 4 + step * 2 + .5) * beat, midi, 2.1, .13)
write('CrossroadsTheme', score, .30)

def foley(name, duration, freq, end, noise_gain, gain=.45):
    rng = random.Random(name)
    samples = []
    filtered = phase = 0
    for i in range(round(duration * RATE)):
        t = i / RATE
        u = t / duration
        filtered += .12 * (rng.uniform(-1, 1) - filtered)
        phase += 2 * math.pi * (freq + (end - freq) * u) / RATE
        env = min(1, t / .012) * (1 - u) ** 2
        samples.append((math.sin(phase) * (1 - noise_gain) + filtered * noise_gain * 3) * env)
    write(name, samples, gain)

foley('Footstep', .12, 115, 62, .82, .32)
foley('Roll', .30, 120, 45, .95, .35)
foley('WolfBite', .20, 190, 80, .70)
foley('BowShot', .23, 510, 180, .65)
foley('BoarCharge', .35, 100, 48, .65)
foley('RootThorns', .32, 230, 62, .86)
foley('StoneAttack', .45, 90, 35, .60)
foley('LordSlash', .30, 320, 85, .90)
foley('DarkBlast', .48, 100, 32, .78)
print('Generated original 38.4s seamless theme and 9 soft Foley clips:', OUT)

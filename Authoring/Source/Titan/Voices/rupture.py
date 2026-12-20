"""Rebuild the two original wet shell contact layers with stock Python."""
from array import array
from math import exp, sin, tau, tanh, log10
from pathlib import Path
from random import Random
import sys
import wave

out = Path(__file__).resolve().parents[4] / 'Assets/ChudSelect/Resources/Titan'
rate = 32000


def render(name, length, heavy):
    rng = Random(8913 + heavy)
    rand = rng.uniform
    count = round(rate * length)
    left, right = [0.] * count, [0.] * count

    def pulse(at, life, gain, pitch, sweep, grit, pan=0):
        # A sliding liquid formant mixed with a band of pressure noise.
        start = round(at * rate)
        phase = low = high = 0.
        for i in range(min(count - start, round(life * rate))):
            t = i / rate
            u = t / life
            phase += tau * (pitch + sweep * exp(-6 * u)) / rate
            high += min(.96, pitch / 1300) * (rand(-1, 1) - high)
            low += .13 * (high - low)
            body = sin(phase) + .26 * sin(phase * 2.03)
            x = (1 - grit) * body + grit * (high - low) * 2
            x *= gain * min(1, t * 1800) * exp(-4 * u) * (1 - u)
            left[start+i] += x * (1 - pan)
            right[start+i] += x * (1 + pan)

    if heavy:
        # Two failures under tension, then the weight lands.
        pulse(0, .21, .88, 1970, 960, .95)
        pulse(.045, .34, 1.2, 242, 600, .48)
        pulse(.067, .95, 1.05, 52, 75, .02)
        pulse(.14, .55, .68, 123, 277, .26)
        pulse(.22, 1., .46, 521, 120, .99)
    else:
        pulse(0, .15, .78, 1150, 1000, .89)
        pulse(.005, .24, .96, 106, 294, .13)

    # Fibres pull apart, followed by a spray of increasingly sparse droplets.
    for _ in range(44 if heavy else 15):
        pulse(rand(.002, .2 if heavy else .061), rand(.018, .072),
              rand(.22, .51), rand(480, 2900), 860, .8, rand(-.33, .33))
    for _ in range(104 if heavy else 39):
        delay = rng.random() ** 2
        pitch = rand(290, 1690)
        pulse(.019 + delay * length * .75, rand(.031, .15),
              rand(.09, .29) * (1 - .82 * delay), pitch, -.72 * pitch,
              rand(.14, .47), rand(-.62, .62))

    samples = [tanh(.79 * v) * min(1, (count-1-i)/480)
               for i, pair in enumerate(zip(left, right)) for v in pair]
    gain = (.76 if heavy else .62) / max(map(abs, samples))
    pcm = array('h', (round(s * gain * 32767) for s in samples))
    peak = max(map(abs, pcm)) / 32768
    rms = (sum(x*x for x in pcm) / len(pcm)) ** .5 / 32768
    assert .04 < rms < .26 and peak < .8 and not any(pcm[:2] + pcm[-2:])
    print(name, length, 's peak %.2f dBFS RMS %.2f dBFS' %
          (20 * log10(peak), 20 * log10(rms)))
    if sys.byteorder != 'little':
        pcm.byteswap()
    with wave.open(str(out / (name + '.wav')), 'wb') as wav:
        wav.setparams((2, 2, rate, count, 'NONE', 'PCM'))
        wav.writeframes(pcm.tobytes())


if __name__ == '__main__':
    render('Wound', .34, False)
    render('Sever', 1.24, True)

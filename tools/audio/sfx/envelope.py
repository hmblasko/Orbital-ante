"""The prize envelope's own sounds (Ralph loop pass 16).

Every run shows a sealed envelope, and one that has been earned is opened on the envelope screen (Items/EnvelopeScene:
its cues say when each sound plays). Until this pass the envelope had no sounds of its own: the run's envelope played
the discovery phrase, the stars the point tick, the seal menu clicks, and the shake, the flap and the card nothing.

Two families, never mixed:
  - the paper, the wax and the card are dry foley, with no note in them, so they are never taken for a reward or a
    warning: the stars and the reveal are what is in tune;
  - the stars and the reveals are musical, in D, on the theme's notes, like every reward. The nine stars climb the D
    major pentatonic (the game pitches one star sound up the ladder the point ticks use), and the reveal grows with the
    prize's rarity, from a music box's two notes to a choir. Each reveal has a palette no other reward uses (the music
    box and glass of the envelope), so a prize is never taken for a kill, a cleared ante or the target.
After the reveal, a short sound of the kind of thing won (Part B section 14: distinct reward sounds for art and
cosmetics): cloth and a clip for something to wear, a gun case's latches for a skin, a part locking home for an
upgrade, a spray can for paint, a canvas set on its hook for a painting. They are foley too, and never wood (the ante
clock's timbre).
"""
from __future__ import annotations

import numpy as np

from oa_audio import dsp, sampler, synth
from oa_audio.dsp import SR, secs
from oa_audio.sampler import GM
from oa_audio.seq import line

from .common import finish, metal_hit, sfx

UI = dict(bus="UI", spatial=0.0, vacuum="ui")
BPM = 120.0


def _sampled(notes, program: int, seconds: float, gain: float = 0.8) -> np.ndarray:
    return sampler.render(notes, BPM, seconds * BPM / 60.0, program, tail=0.0, gain=gain)


def _synth(notes, voice, seconds: float, rng, **kw) -> np.ndarray:
    return synth.play(notes, BPM, secs(seconds), voice, rng, **kw)


# ----------------------------------------------------------------------------- paper, wax and card

def _crinkle(n: int, rng, rate: float, lo: float = 1800.0, hi: float = 9000.0, shape: np.ndarray | None = None) -> np.ndarray:
    """Paper's crackle: tiny random clicks (a fold giving, a fibre snapping), `rate` a second, through a band."""
    x = np.zeros(n)
    count = int(rate * n / SR)
    at = rng.integers(0, max(1, n - 8), count)
    x[at] = rng.uniform(-1.0, 1.0, count) * rng.uniform(0.2, 1.0, count) ** 2
    x = dsp.bandpass(x, lo, hi)
    if shape is not None:
        x *= shape
    return x


def _rub(n: int, rng, lo: float, hi: float, flutter: float = 0.0) -> np.ndarray:
    """Paper rubbing on paper: a band of noise that never sits still."""
    x = dsp.bandpass(dsp.white(n, rng), lo, hi)
    grain = 1.0 + 0.5 * dsp.smooth_noise(n, 60.0, rng)
    if flutter > 0:
        grain *= 1.0 + 0.6 * dsp.smooth_noise(n, flutter, rng)
    return x * grain


def _tap(rng, f: float = 260.0, length: float = 0.09) -> np.ndarray:
    """A soft paper-on-felt tap: a dull bump with a little crush of fibres on top."""
    n = secs(length)
    t = np.arange(n) / SR
    body = dsp.sine(f, n) * np.exp(-t / 0.018) + dsp.sine(f * 1.9, n) * np.exp(-t / 0.01) * 0.4
    crush = dsp.bandpass(dsp.white(n, rng), 900, 5000) * np.exp(-t / 0.006) * 0.35
    return (body + crush) * np.minimum(t / 0.0015, 1.0)


def _snap(rng, length: float, bright: float, tau: float) -> np.ndarray:
    """A brittle break: a burst of crackle through a band, gone in a few milliseconds, never a click's square edge."""
    n = secs(length)
    t = np.arange(n) / SR
    burst = dsp.bandpass(dsp.white(n, rng), 500.0 * bright, 6000.0 * bright) * np.exp(-t / tau)
    burst *= np.minimum(t / 0.0007, 1.0)
    return burst


def _foil(n: int, rng, start: float, dur: float, level: float) -> np.ndarray:
    """Light catching on the gold foil: a bright shimmer that falls away, stereo."""
    out = np.zeros((n, 2))
    m = secs(dur)
    k = np.linspace(0, 1, m)
    for side in (0, 1):
        x = dsp.svf(dsp.white(m, rng), 9000.0 * (0.45 ** k), 3.0, "bp")
        out_side = x * np.sin(np.pi * np.minimum(k * 2.2, 1.0) / 2) * (1 - k) ** 1.5
        dsp.place(out[:, side], out_side, secs(start), level)
    return out


@sfx("envelope.present", "envelope", volumeDb=-14, cooldownMs=1500, maxVoices=1, priority=90, **UI,
     note="The run's sealed envelope comes onto the screen: it slides in on paper, settles with a soft tap, and the foil "
          "catches the light with two quiet glass notes (A, then D). A promise, not a prize, so it is small.")
def present(rng, v):
    L = 1.5
    n = secs(L)
    t = np.arange(n) / SR
    x = np.zeros(n)
    slide = _rub(n, rng, 900, 6000) * np.clip(t / 0.22, 0, 1) ** 1.5 * np.clip((0.34 - t) / 0.06, 0, 1)
    x += slide * 0.35
    x += _crinkle(n, rng, 70, shape=np.exp(-np.maximum(t - 0.30, 0) / 0.05) * (t > 0.05)) * 0.6
    dsp.place(x, _tap(rng, 240.0), secs(0.33), 0.9)
    out = dsp.stereo(x)
    out += _foil(n, rng, 0.42, 0.7, 0.08)
    glint = _synth(line("r:.95 A6:.4 D7:1", vel=70), synth.v_bell, L, rng, decay=0.5, bright=0.6) * 0.32
    out += glint
    out = dsp.reverb(out, 0.9, 0.12, 0.45, seed=60)
    return finish(out, -4, 0.3)


@sfx("envelope.star", "envelope", volumeDb=-16, cooldownMs=40, maxVoices=3, priority=110, **UI,
     note="One of the nine stars round the wax seal lighting up, on D. The envelope screen plays it nine times up the D "
          "major pentatonic (D E F# A B D E F# A, the point ticks' ladder), so the stars climb in the soundtrack's key.")
def star(rng, v):
    L = 0.45
    n = secs(L)
    t = np.arange(n) / SR
    f = 1174.66  # D6
    tone = np.sin(dsp.TAU * f * t) * np.exp(-t / 0.11) + 0.35 * np.sin(dsp.TAU * f * 2.0 * t) * np.exp(-t / 0.05)
    tone += 0.12 * np.sin(dsp.TAU * f * 4.0 * t + 0.3) * np.exp(-t / 0.02)
    tone *= np.minimum(t / 0.002, 1.0)
    glint = dsp.highpass(dsp.white(n, rng), 6000) * np.exp(-t / 0.004) * 0.15
    out = dsp.stereo(tone + glint)
    out = dsp.reverb(out, 0.6, 0.15, 0.4, seed=61)
    return finish(out, -6, 0.08)


@sfx("envelope.rattle", "envelope", variants=3, volumeDb=-15, pitchVar=0.6, cooldownMs=120, maxVoices=2, priority=120, **UI,
     note="The envelope straining in the hands: its paper fluttering and the card knocking about inside. Played again "
          "and again, louder each time, while the seal holds.")
def rattle(rng, v):
    L = 0.55
    n = secs(L)
    t = np.arange(n) / SR
    shake = 0.5 + 0.5 * np.sin(dsp.TAU * rng.uniform(9.0, 12.0) * t + rng.uniform(0, dsp.TAU)) ** 2
    swell = np.sin(np.pi * np.clip(t / (L * 0.92), 0, 1)) ** 0.7
    x = _rub(n, rng, 1400, 7000, flutter=14.0) * shake * swell * 0.45
    x += _crinkle(n, rng, 160, shape=swell) * 0.8
    # The card inside: a few soft knocks, never on a beat. A tap's second partial is 1.9 times its first, so both stay
    # clear of the clock's wood: 400 to 440 Hz, and 760 to 836 Hz, are far from its 640 Hz knock and 979 Hz tick.
    for _ in range(int(rng.integers(3, 6))):
        at = rng.uniform(0.04, L - 0.12)
        dsp.place(x, _tap(rng, rng.uniform(400.0, 440.0), 0.06), secs(at), rng.uniform(0.35, 0.7))
    out = dsp.pan(x, rng.uniform(-0.2, 0.2))
    return finish(out, -6, 0.05)


@sfx("envelope.seal_crack", "envelope", variants=2, volumeDb=-11, pitchVar=0.3, cooldownMs=200, maxVoices=1, priority=80, **UI,
     note="The wax seal gives: a brittle crack and a couple of smaller ones running after it, with a dull knock of the "
          "wax under them.")
def seal_crack(rng, v):
    L = 0.4
    n = secs(L)
    t = np.arange(n) / SR
    x = np.zeros(n)
    dsp.place(x, _snap(rng, 0.08, 1.0, 0.006), 0, 1.0)
    for at in sorted(rng.uniform(0.03, 0.16, 3)):
        dsp.place(x, _snap(rng, 0.05, rng.uniform(1.1, 1.5), 0.003), secs(at), rng.uniform(0.25, 0.5))
    knock = dsp.sine(190.0, n) * np.exp(-t / 0.025) + dsp.sine(410.0, n) * np.exp(-t / 0.012) * 0.5
    x += knock * 0.55 * np.minimum(t / 0.001, 1.0)
    out = dsp.stereo(x)
    out = dsp.reverb(out, 0.5, 0.08, 0.5, seed=62)
    return finish(out, -5, 0.08)


@sfx("envelope.seal_break", "envelope", volumeDb=-11, cooldownMs=200, maxVoices=1, priority=80, **UI,
     note="The seal splits and its halves come away: a duller snap, a soft pop as they part, and crumbs of wax.")
def seal_break(rng, v):
    L = 0.7
    n = secs(L)
    t = np.arange(n) / SR
    x = np.zeros(n)
    dsp.place(x, _snap(rng, 0.1, 0.7, 0.012), 0, 0.9)
    m = secs(0.12)
    tt = np.arange(m) / SR
    pop = dsp.sine(320.0 * np.exp(-tt / 0.05) + 140.0, m) * np.exp(-tt / 0.03) * np.minimum(tt / 0.002, 1.0)
    dsp.place(x, pop, secs(0.03), 0.6)
    crumbs = _crinkle(n, rng, 55, 2500, 8000, shape=np.exp(-np.maximum(t - 0.06, 0) / 0.2) * (t > 0.06))
    x += crumbs * 0.7
    out = dsp.stereo(x)
    out[:, 0] += dsp.pan(crumbs, -0.6)[:, 0] * 0.15
    out = dsp.reverb(out, 0.6, 0.1, 0.5, seed=63)
    return finish(out, -5, 0.12)


@sfx("envelope.flap", "envelope", volumeDb=-14, cooldownMs=300, maxVoices=1, priority=100, **UI,
     note="The flap swings open: a sweep of paper through the air and the fold settling at the end.")
def flap(rng, v):
    L = 0.72
    n = secs(L)
    t = np.arange(n) / SR
    k = np.clip(t / 0.55, 0, 1)
    sweep = dsp.svf(dsp.white(n, rng), 500.0 * 6.0 ** k, 1.4, "bp") * np.sin(np.pi * k) ** 1.2
    x = sweep * 0.55
    x += _crinkle(n, rng, 110, shape=np.exp(-((t - 0.56) / 0.07) ** 2)) * 0.9
    out = dsp.pan(x, 0.15)
    return finish(out, -6, 0.1)


@sfx("envelope.card_slide", "envelope", volumeDb=-15, cooldownMs=300, maxVoices=1, priority=100, **UI,
     note="The card slides out of its pocket: card on paper, catching a little as it goes, and a soft flick as it leaves.")
def card_slide(rng, v):
    L = 1.15
    n = secs(L)
    t = np.arange(n) / SR
    k = np.clip(t / 1.0, 0, 1)
    rub = dsp.svf(dsp.white(n, rng), 2200.0 + 2600.0 * k, 1.1, "bp")
    catch = 1.0 + 0.7 * np.maximum(dsp.smooth_noise(n, 18.0, rng), 0.0)
    x = rub * catch * np.sin(np.pi * np.clip(t / 1.0, 0, 1)) ** 0.8 * 0.5
    x += _crinkle(n, rng, 40, 2000, 7000, shape=(t < 1.0).astype(float)) * 0.5
    dsp.place(x, _tap(rng, 410.0, 0.05), secs(0.99), 0.35)  # (its partials, 410 and 779 Hz, clear of the clock's wood)
    out = dsp.pan(x, -0.1)
    return finish(out, -6, 0.06)


# ----------------------------------------------------------------------------- the reveals

def _glass_run(notes: str, seconds: float, rng, gain: float = 1.0) -> np.ndarray:
    """The envelope's own voice: a music box (celesta) doubled by glass, a palette no other reward uses."""
    mel = line(notes, vel=100)
    x = _sampled(mel, GM["celesta"], seconds, 0.9)
    x += _synth(mel, synth.v_glass, seconds, rng, attack=0.01, release=0.9, shimmer=0.6) * 0.45
    return x * gain


def _orbit(n: int, rng, start: float, dur: float, density: float, level: float, turns: float = 1.5) -> np.ndarray:
    """Points of light circling the card: high grains on the D pentatonic, panned round and round."""
    out = np.zeros((n, 2))
    scale = [1174.66, 1318.51, 1479.98, 1760.0, 1975.53, 2349.32, 2637.02, 2959.96]
    count = int(dur * density)
    for i in range(count):
        at = start + dur * i / max(1, count)
        m = secs(0.14)
        tt = np.arange(m) / SR
        f = scale[int(rng.integers(0, len(scale)))]
        g = np.sin(dsp.TAU * f * tt) * np.exp(-tt / 0.03) * np.minimum(tt / 0.002, 1.0)
        dsp.place(out, dsp.pan(g, float(np.sin(dsp.TAU * turns * i / max(1, count)))), secs(at), level * rng.uniform(0.5, 1.0))
    return out


@sfx("envelope.reveal.common", "envelope", volumeDb=-12, cooldownMs=1500, maxVoices=1, priority=40, **UI,
     note="A common prize: the music box's two notes (A, D) over glass, and the foil's glint.")
def reveal_common(rng, v):
    L = 1.4
    n = secs(L)
    x = _glass_run("A5:.25 D6:2", L, rng)
    x += _foil(n, rng, 0.0, 0.5, 0.06)
    x = dsp.reverb(x, 1.0, 0.18, 0.45, seed=64)
    return finish(x, -4, 0.35)


@sfx("envelope.reveal.uncommon", "envelope", volumeDb=-14, cooldownMs=1500, maxVoices=1, priority=40, **UI,
     note="An uncommon prize: the ante cell (A, B, D) high on the music box and glass, answered by a glass fifth (D, A) "
          "and the foil's glint. Kept high and bright, well apart from the reward tiers' vibraphone.")
def reveal_uncommon(rng, v):
    L = 1.8
    n = secs(L)
    x = _glass_run("A6:.25 B6:.25 D7:2.5", L, rng)
    x += _synth(line("r:.5 [D6 A6]:2", vel=64), synth.v_glass, L, rng, attack=0.05, release=0.9, shimmer=0.8) * 0.45
    x += _foil(n, rng, 0.0, 0.7, 0.09)
    x = dsp.reverb(x, 1.3, 0.2, 0.45, seed=65)
    return finish(x, -4, 0.45)


@sfx("envelope.reveal.rare", "envelope", volumeDb=-10, cooldownMs=1500, maxVoices=1, priority=35, **UI,
     note="A rare prize: a harp runs up the D pentatonic into the ante cell's top on the music box, over a glass chord "
          "(D, F#, A, E), with points of light.")
def reveal_rare(rng, v):
    L = 2.4
    n = secs(L)
    run = line("D5:.125 E5:.125 F#5:.125 A5:.125 B5:.125 D6:.25 A6:2.5", vel=96)
    x = _sampled(run, GM["harp"], L, 0.9) * 0.6
    x += _glass_run("r:.75 B5:.25 D6:2.5", L, rng, 0.9)
    x += _synth(line("r:.6 [D4 F#4 A4 E5]:3.2", vel=66), synth.v_glass, L, rng, attack=0.3, release=1.0) * 0.6
    x += _orbit(n, rng, 0.5, 1.2, 14, 0.035, 1.0)
    x += _foil(n, rng, 0.35, 0.7, 0.07)
    x = dsp.reverb(x, 1.7, 0.24, 0.42, seed=66)
    return finish(x, -3, 0.6)


@sfx("envelope.reveal.exotic", "envelope", volumeDb=-9, cooldownMs=1500, maxVoices=1, priority=30, **UI,
     note="An exotic prize: the harp's run, then the music box turning over the top (A, F#, B, A) doubled an octave down "
          "on the harp, a low D under it and a choir's breath, with points of light circling. Its own figure on the "
          "envelope's own instruments: the theme's leap up and step back on vibraphone is the gun ladder's new gun "
          "(reward.tier3), and the two must never be taken for each other.")
def reveal_exotic(rng, v):
    L = 3.0
    n = secs(L)
    run = line("D5:.125 E5:.125 F#5:.125 A5:.125 B5:.125 D6:.125 E6:.125 F#6:2.5", vel=96)
    x = _sampled(run, GM["harp"], L, 0.9) * 0.55
    mel = "r:1 A6:.25 F#6:.25 B6:.5 A6:3"
    x += _glass_run(mel, L, rng, 0.85)
    x += _sampled(line("r:1 A5:.25 F#5:.25 B5:.5 A5:3", vel=92), GM["harp"], L, 0.9) * 0.45
    x += _sampled(line("r:1 D3:4", vel=88), GM["finger_bass"], L, 0.9) * 0.55
    x += _sampled(line("r:1 [D4 A4 F#5]:4", vel=58), GM["choir"], L, 0.9) * 0.35
    x += _orbit(n, rng, 0.9, 1.6, 18, 0.04, 1.5)
    x += _foil(n, rng, 0.9, 0.8, 0.07)
    x = dsp.reverb(x, 2.0, 0.26, 0.42, seed=67)
    return finish(x, -3, 0.8, limit=True)


@sfx("envelope.reveal.legendary", "envelope", volumeDb=-7, cooldownMs=2500, maxVoices=1, priority=25, **UI,
     note="A legendary prize: a swell of brass under a struck low drum, the harp's run, the theme's first phrase on the "
          "music box, harp and glockenspiel over a D major ninth, a choir, a cymbal and points of light. No vibraphone: "
          "that is the reward tiers' voice.")
def reveal_legendary(rng, v):
    L = 3.8
    n = secs(L)
    t = np.arange(n) / SR
    x = np.zeros((n, 2))
    # A low drum struck as the card arrives, with a part above 200 Hz so the Deck's speakers keep it.
    drum = synth.tom(1.0, 72.0, 0.5, rng)
    dsp.place(x, dsp.stereo(drum), 0, 0.55)
    run = line("D5:.125 E5:.125 F#5:.125 A5:.125 B5:.125 D6:.125 E6:.125 F#6:.125", vel=96)
    x += _sampled(run, GM["harp"], L, 0.9) * 0.5
    mel = "r:1 A5:.25 B5:.25 D6:.5 F#6:.375 E6:.375 D6:3"
    x += _glass_run(mel, L, rng, 0.8)
    x += _sampled(line(mel, vel=100), GM["harp"], L, 0.9) * 0.4 + _sampled(line(mel, vel=90), GM["glock"], L, 0.9) * 0.3
    swell = line("[D4 F#4 A4 E5]:5", vel=92)
    brass = _sampled(swell, GM["brass"], L, 0.9) * 0.45
    brass *= np.clip(t / 0.9, 0, 1)[:, None] ** 1.5
    x += brass
    x += _sampled(line("r:1 [D4 A4 F#5 E5]:5", vel=62), GM["choir"], L, 0.9) * 0.4
    x += _sampled(line("D2:1 r:1 D2:4", vel=100), GM["finger_bass"], L, 0.9) * 0.5
    dsp.place(x, dsp.stereo(synth.cymbal(1.0, 1.6, 0.9, rng)), secs(0.5), 0.4)
    x += _orbit(n, rng, 0.9, 2.2, 20, 0.045, 2.0)
    x = dsp.reverb(x, 2.3, 0.26, 0.42, seed=68)
    x = dsp.compress(x, -16, 2.5, 0.01, 0.2, makeup_db=2)
    return finish(x, -2, 1.0, limit=True)


@sfx("envelope.reveal.celestial", "envelope", volumeDb=-7, cooldownMs=4000, maxVoices=1, priority=20, **UI,
     note="A celestial prize, one envelope in two hundred: a glass chord struck high with the flash, then the air draws "
          "in (a reversed shimmer), a choir opens on D with the theme's sharpened fourth leaning up and resolving, the "
          "music box and glass ring the ante cell high over it, a low D swells, and a ring of light circles twice before "
          "it fades.")
def reveal_celestial(rng, v):
    L = 4.8
    n = secs(L)
    t = np.arange(n) / SR
    x = np.zeros((n, 2))
    # The draw-in: a shimmer played backward into the moment, so the reveal lands on a breath, not a bang.
    m = secs(0.55)
    k = np.linspace(0, 1, m)
    draw = dsp.svf(dsp.white(m, rng), 2500.0 * 3.0 ** k, 2.0, "bp") * k ** 2.5
    dsp.place(x, dsp.stereo(draw), 0, 0.35)
    # The flash is heard: a glass chord struck high as the card arrives (Ralph loop pass 16's design review: it was all
    # breath for its first 0.15 s, and the flash had no sound).
    x += _synth(line("[D6 A6 D7]:.25", vel=92), synth.v_glass, L, rng, attack=0.004, release=0.3, shimmer=0.9) * 0.4
    choir = line("r:1 [D4 A4 D5 F#5]:1.5 [D4 A4 D5 G#5]:1 [D4 A4 D5 A5]:5", vel=70)
    x += _sampled(choir, GM["choir"], L, 0.9) * 0.55
    x += _synth(choir, synth.v_glass, L, rng, attack=0.4, release=1.4, shimmer=1.2) * 0.35
    x += _glass_run("r:1.25 A6:.25 B6:.25 D7:3", L, rng, 0.7)
    x += _sampled(line("r:1 D2:7", vel=90), GM["fretless_bass"], L, 0.9) * 0.45 * np.clip((t - 0.5) / 1.2, 0, 1)[:, None]
    x += _orbit(n, rng, 0.6, 3.4, 26, 0.045, 2.0)
    x = dsp.reverb(x, 3.0, 0.3, 0.4, seed=69)
    return finish(x, -2, 1.3, limit=True)


# ----------------------------------------------------------------------------- what kind of thing it is

@sfx("envelope.kind.cosmetic", "envelope", volumeDb=-13, cooldownMs=500, maxVoices=1, priority=60, **UI,
     note="A prize to wear: a shake of cloth and two clicks of a clip fastening.")
def kind_cosmetic(rng, v):
    L = 0.5
    n = secs(L)
    t = np.arange(n) / SR
    cloth = dsp.bandpass(dsp.white(n, rng), 500, 4500) * (1 + 0.8 * np.sin(dsp.TAU * 16.0 * t) ** 2) * np.sin(np.pi * np.clip(t / 0.28, 0, 1))
    x = cloth * 0.5
    for at, f in ((0.3, 2400.0), (0.37, 2900.0)):
        clip = metal_hit(rng, 0.04, [f, f * 1.6, f * 2.3], decays=[0.006, 0.004, 0.003], gains=[1, 0.5, 0.3], hardness=0.6)
        dsp.place(x, clip, secs(at), 0.5)
    return finish(dsp.stereo(x), -6, 0.05)


@sfx("envelope.kind.skin", "envelope", volumeDb=-4, cooldownMs=500, maxVoices=1, priority=60, **UI,
     note="A gun's skin: the two latches of a gun case snapping open, and the lid lifting on its hinge.")
def kind_skin(rng, v):
    L = 0.55
    n = secs(L)
    t = np.arange(n) / SR
    x = np.zeros(n)
    for at in (0.0, 0.09):
        # (Its ring is kept off the clock's tick, 979 and 1629 Hz.)
        latch = metal_hit(rng, 0.07, [1330.0, 2450.0, 3900.0], decays=[0.012, 0.008, 0.005], gains=[1, 0.6, 0.35], hardness=0.9)
        dsp.place(x, latch, secs(at), 0.7)
    hinge = dsp.svf(dsp.saw(np.full(n, 95.0) + 30.0 * np.clip((t - 0.2) / 0.25, 0, 1), n), 1300.0, 4.0, "bp")
    x += hinge * np.sin(np.pi * np.clip((t - 0.2) / 0.3, 0, 1)) * 0.25
    return finish(dsp.stereo(x), -6, 0.05)


@sfx("envelope.kind.upgrade", "envelope", volumeDb=-6, cooldownMs=500, maxVoices=1, priority=60, **UI,
     note="An upgrade: a small motor whirring up and a part locking home with a solid clunk.")
def kind_upgrade(rng, v):
    L = 0.6
    n = secs(L)
    t = np.arange(n) / SR
    k = np.clip(t / 0.3, 0, 1)
    # The motor is a buzz of noise beating faster as it spins up, with no steady note in it: a saw's harmonics would
    # sweep through the clock's 640, 979 and 1629 Hz on the way.
    rate = 40.0 + 120.0 * k ** 0.8
    buzz = (0.5 + 0.5 * np.cos(dsp.TAU * np.cumsum(rate) / SR)) ** 3
    whirr = dsp.svf(dsp.white(n, rng), 1800.0 + 1400.0 * k, 0.9, "bp") * buzz * np.sin(np.pi * np.clip(t / 0.31, 0, 1)) * 0.45
    x = whirr
    clunk = metal_hit(rng, 0.2, [330.0, 760.0, 1240.0, 1980.0], decays=[0.05, 0.03, 0.018, 0.01], gains=[1, 0.7, 0.4, 0.25], hardness=0.8)
    dsp.place(x, clunk, secs(0.32), 0.9)
    m = secs(0.1)
    tt = np.arange(m) / SR
    dsp.place(x, dsp.sine(140.0, m) * np.exp(-tt / 0.025), secs(0.32), 0.4)
    return finish(dsp.stereo(x), -6, 0.06)


@sfx("envelope.kind.paint", "envelope", volumeDb=-13, cooldownMs=500, maxVoices=1, priority=60, **UI,
     note="Paint for the lander: the bead in a spray can rattling three times, then a short hiss of spray.")
def kind_paint(rng, v):
    L = 0.62
    n = secs(L)
    t = np.arange(n) / SR
    x = np.zeros(n)
    for at in (0.0, 0.075, 0.15):
        bead = metal_hit(rng, 0.05, [3100.0, 4700.0, 6300.0], decays=[0.006, 0.004, 0.003], gains=[1, 0.5, 0.3], hardness=0.7)
        dsp.place(x, bead, secs(at + rng.uniform(-0.006, 0.006)), 0.55)
    spray = dsp.bandpass(dsp.white(n, rng), 2500, 11000) * np.clip((t - 0.24) / 0.02, 0, 1) * np.clip((0.56 - t) / 0.05, 0, 1)
    x += spray * 0.35
    return finish(dsp.stereo(x), -6, 0.05)


@sfx("envelope.kind.art", "envelope", volumeDb=-5, cooldownMs=500, maxVoices=1, priority=60, **UI,
     note="A painting: a stretched canvas set down on its hook, a soft drum-skin thump with a tiny ring of the wire.")
def kind_art(rng, v):
    L = 0.55
    n = secs(L)
    t = np.arange(n) / SR
    # A small canvas sounds higher than a drum: most of it above 250 Hz, so the Deck's speakers keep it.
    skin = (dsp.sine(290.0, n) * np.exp(-t / 0.035) + dsp.sine(455.0, n) * np.exp(-t / 0.022) * 0.7
            + dsp.bandpass(dsp.white(n, rng), 400, 3000) * np.exp(-t / 0.014) * 0.7)
    x = skin * np.minimum(t / 0.002, 1.0)
    wire = metal_hit(rng, 0.3, [3600.0, 5200.0, 7400.0], decays=[0.08, 0.05, 0.03], gains=[1, 0.6, 0.35], hardness=0.3)
    dsp.place(x, wire, secs(0.012), 0.12)
    out = dsp.reverb(dsp.stereo(x), 0.7, 0.12, 0.5, seed=70)
    return finish(out, -6, 0.08)

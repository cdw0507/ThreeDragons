"""Render the original ThreeDragons score and machine Foley with Python + NumPy."""
from pathlib import Path
import wave
import numpy as np

OUT = Path(__file__).resolve().parents[1] / "Assets/Resources/StageAudio"
OUT.mkdir(exist_ok=True)
RATE = 32000
rng = np.random.default_rng(357)
sin = lambda cycles: np.sin(2*np.pi*cycles)


def clock(seconds):
    return np.arange(round(seconds*RATE))/RATE


def save(name, x, peak=.78):
    x = x - x.mean()
    x *= peak / np.max(np.abs(x))
    with wave.open(str(OUT / (name+'.wav')), 'wb') as stream:
        stream.setparams((1, 2, RATE, 0, 'NONE', 'NONE'))
        stream.writeframes((x * 32767).astype('<i2').tobytes())


def mix(track, seconds, sound):
    # Wrap note tails and room reflections into the beginning of the loop.
    i = round(seconds*RATE) % len(track)
    n = min(len(track)-i, len(sound))
    track[i:i+n] += sound[:n]
    track[:len(sound)-n] += sound[n:]


def strike(hz, decay, metal=False):
    t = clock(decay*6)
    ratios = [1, 1.59, 2.34, 3.21] if metal else [1, 1.48, 2.78, 5.14]
    x = sum(sin(t*hz*r) * np.exp(-t*(1+j*.45)/decay)/(1+j*.55)
            for j,r in enumerate(ratios))
    x += rng.normal(size=len(t))*.55*np.exp(-t/.002)
    return x*np.minimum(1,t*9000)


def coin(kind):
    hz = [2740, 1960, 910][kind]*rng.uniform(.89,1.11)
    x = clock(.34)*0
    for delay, level in [(0,1),(.135,.32),(.253,.11)]:
        d = .046 if not delay else .013
        mix(x, delay, level*strike(hz,d,True))
        mix(x, delay, level*.74*strike(270 if kind==2 else 510,.011))
    return x


for i in range(3):
    save('metal'+str(i), coin(i))
# TavernMachine.Pour emits 85 pieces/s. The first impact starts playback.
rain = clock(103/85+.34)*0
for i in range(104):
    mix(rain, i/85, rng.uniform(.55,1)*coin(2 if i%11==0 else 1))
save('cascade', rain, .92)

for name, events in {
    'ratchet': [(0,670,.009,1),(.018,1130,.006,.46)],
    'handle': [(0,340,.03,1),(.034,771,.01,.46),(.078,490,.024,.7),(.117,145,.043,1.4)],
    'brake': [(0,174,.035,1),(.006,810,.02,.78),(.035,1270,.015,.48),(.064,330,.02,.38)],
    'rail': [(0,1150,.012,1),(.012,2430,.008,.4)],
    'launch': [(0,205,.04,1),(.045,1420,.022,.85),(.09,2350,.012,.49)],
    'socket': [(0,450,.032,1),(.051,920,.019,.84),(.084,1180,.014,.43),(.105,460,.02,.42)],
}.items():
    x = clock(max(s+d*6 for s,h,d,a in events))*0
    for s,h,d,a in events:
        mix(x,s,a*strike(h,d))
    save(name,x)

# Periodic, band-limited rolling textures. Rate follows machine movement.
for wheel in [False, True]:
    t = clock(1)
    freq = np.fft.rfftfreq(len(t),1/RATE)
    noise = np.fft.rfft(rng.normal(size=len(t)))
    x = np.fft.irfft(noise*np.exp(-((freq-(790 if wheel else 310))/430)**2))
    x *= .7+.18*sin(t*13)+.12*sin(t*7)
    if wheel:
        x += .029*sin(t*481+.13*sin(17*t))
    else:
        x += .09*sin(t*94)+.04*sin(t*188)
        for j in range(30):
            mix(x,j/30,.13*strike(654,.004))
    save('rolling' if wheel else 'reels',x)


def score(lively):
    beat = 60/(104 if lively else 80)
    track = clock(64*beat)*0
    # Scale steps D E F# A B, with octave displacement.
    def note(start, degree, dur, voice, amp):
        octave, step = divmod(degree,5)
        hz = 293.6648 * 2**(octave+[0,2,4,7,9][step]/12)
        length = dur*beat
        t = clock(length)
        if voice=='flute':
            phase = hz*t+.055*sin(5.1*t)*np.minimum(t*3,1)+.27*np.exp(-t/.027)
            x = sin(phase)+.18*sin(2*phase)+.075*sin(3*phase)
            x *= np.minimum(1,t/.103)*np.minimum(1,(length-t)/.17)
            x *= .94+.06*sin(4.9*t)
        else:
            bass = voice=='bass'
            decay = .64 if bass else (.23 if lively else .37)
            x = sum(sin(hz*j*t*(1+.00009*j*j))*np.exp(-t*(1+.38*(j-1))/decay)/j
                    for j in range(1,7))
            x += .09*rng.normal(size=len(t))*np.exp(-t/.009)
            x *= np.minimum(1,t/.002)*np.minimum(1,(length-t)/.04)
        mix(track,start*beat,x*amp)

    melody = ([
        [3,5,6,5,3,2,1,2],[3,2,1,0,1,3],[4,5,4,3,2,1,0],[1,2,3,1,0],
        [5,6,8,6,5,4,3],[4,3,2,1,2,3],[1,3,4,5,3,1],[2,1,0,-2,0],
        [8,6,5,3,4,5],[6,5,4,3,1],[2,3,5,6,5,3],[4,3,1,0],
        [3,5,6,8,6,5,3],[4,5,4,2,3,1],[2,1,0,-2,1,2],[0,3,1,0]
    ] if lively else [
        [0,1,3],[4,3,1,0],[2,3,5],[4,3],[1,2,3,1],[0,-2,0],[1,3,4],[3,1],
        [5,6,8],[6,5,3,4],[5,3,2],[1,0],[3,4,5,3],[2,1,0,-2],[1,3,1],[0]
    ])
    roots = [0,-2,-1,-2,0,-1,-3,-2,-1,-2,0,-3,0,-1,-2,0]
    for bar,phrase in enumerate(melody):
        b = 4*bar
        root = roots[bar]
        for j in range(2):
            note(b+2*j, root-10+(3 if j else 0), 2.4,'bass',.44)
        for j in range(4):
            note(b+j+.49,root+[0,3,5,3][j]-5,1.75,'pluck',.19)
        times = ([0,.5,1,1.5,2,2.5,3,3.5] if lively else [0,1.5,2,3])
        for j,d in enumerate(phrase):
            length = (times[j+1] if j+1<len(phrase) else 4)-times[j]
            flute = (8<=bar<12 if lively else bar%8<6)
            note(b+times[j],d+5 if flute else d,length*.98 if flute else 2,
                 'flute' if flute else 'pluck', .29 if flute else .51)
        if lively:
            for j in [0,2,3.5]:
                t=clock(.32)
                mix(track,(b+j)*beat,.42*sin(88*t-2*np.exp(-t/.05))*np.exp(-t/.073))
            for j in [1,3]:
                mix(track,(b+j)*beat,.12*strike(865,.016))
        elif bar%2==1:
            note(b+3.5,root+5,2.5,'pluck',.22)
    dry = track.copy()
    for delay,gain in [(.042,.12),(.079,.08),(beat*.75,.13),(beat*1.5,.061)]:
        track += gain*np.roll(dry,round(delay*RATE))
    save('lanterns' if lively else 'river',np.tanh(track*.93),.49)


score(False)
score(True)


# Duel: filtered air, drum-like body impacts, and two differently weighted clangs.
for name,hz,body in [('swing',1400,0),('leap',620,0),('punch',580,170),('kick',370,94)]:
    t=clock(.23)
    noise=rng.normal(size=len(t))
    freq=np.fft.rfftfreq(len(t),1/RATE)
    wind=np.fft.irfft(np.fft.rfft(noise)*np.exp(-((freq-hz)/hz)**2))
    if body:
        x=sin(body*t-1.7*np.exp(-t/.019))*np.exp(-t/.048)
        x+=.8*wind*np.exp(-t/.034)
        mix(x,0,.26*strike(hz,.012))
    else:
        x=wind*np.sin(np.pi*t/.23)**3
    save(name,x)
for name,hz in [('guard',1970),('parry',1120)]:
    x=clock(.64)*0
    mix(x,0,strike(323,.023))
    mix(x,.004,strike(hz,.094,True))
    mix(x,.018,strike(hz*1.49,.069,True)*.72)
    save(name,x)

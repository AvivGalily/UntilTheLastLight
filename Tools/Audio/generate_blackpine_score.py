"""Original, deterministic modal synthesis for Blackpine. No external samples."""
from pathlib import Path
import numpy as np
import wave
folder=Path(__file__).resolve().parents[2]/'Assets/_Game/Audio/Resources/Blackpine'
folder.mkdir(exist_ok=True,parents=True)
rate=32000
rng=np.random.default_rng(729)
tau=2*np.pi
def time(seconds):return np.arange(int(seconds*rate))/rate
def envelope(t,attack,fall):return (1-np.exp(-t/attack))*np.exp(-t/fall)
def hiss(t,freq,spread):
    f=np.fft.rfftfreq(len(t),1/rate)
    phase=rng.random(len(f))*tau
    y=np.fft.irfft(np.exp(-.5*((f-freq)/spread)**2+1j*phase),len(t))
    return y/np.std(y)
def impact(t,f):
    return np.sin(tau*(t*f+4*(1-np.exp(-t*34))))*envelope(t,.001,.062)
def metal(t,f):
    y=0
    for i,r in enumerate([1,1.007,1.49,2.13,2.76,3.93,5.37,7.95]):
        y+=np.sin(tau*t*f*r)*envelope(t,.003,1.6/(1+i*.42))/(1+i*.35)
    return y
def render(name,y,peak=.76,loop=False):
    y-=np.mean(y)
    if not loop:
        n=min(len(y)//3,int(rate*.15))
        y[-n:]*=np.linspace(1,0,n)
        y[:32]*=np.linspace(0,1,32)
    y=y*peak/max(abs(y))
    with wave.open(str(folder/(name+'.wav')),'wb') as w:
        w.setparams((1,2,rate,0,'NONE','NONE'));w.writeframes((y*32767).astype('<i2').tobytes())
    print(name,len(y)/rate,'s',round(20*np.log10(np.std(y)),1),'dBFS rms',round(abs(y[-1]-y[0]),5),'seam')
t=time(16)
def oscillator(freq,wobble,phase=0):
    return np.sin(tau*round(freq*16)*t/16+wobble*np.sin(tau*t/8+phase)+phase)
drone=oscillator(49,.13)+.75*oscillator(49.19,.1)+.5*oscillator(73.42,.26,1)+.27*oscillator(98,.9)
bow=(oscillator(146.81,1.8)+oscillator(147.1,2,1)+.55*oscillator(207.65,1.8,2))*(.56-.44*np.cos(tau*t/16))
render('hollow',drone+bow*.49+.19*hiss(t,174,60)+.055*hiss(t,763,110),.62,True)
run=np.zeros_like(t)
for i in range(36):
    s=(t-i*16/36)%16
    run+=impact(s,55 if i%3==0 else 82)*(.9 if i%3==0 else .35)
    if i%6 in [0,4]:run+=.16*metal(s,[196,185,146.83,138.59][i//6%4])
    if i%3==1:run+=.21*hiss(s,980,550)*envelope(s,.012,.063)
render('homeward',run+.11*bow+.08*drone,.82,True)
t=time(5)
render('gate',metal(t,98)+.47*metal(np.maximum(t-.48,0),92.5)+.24*hiss(t,141,48)*envelope(t,.19,1.55))
t=time(3.4)
for i,base in enumerate([352,537,728]):
    s=np.maximum(0,t-.81)
    y=hiss(t,base,126)*envelope(t,.31,.51)
    y+=.47*hiss(t,base*2,310)*envelope(t,.35,.37)
    y+=.61*hiss(t,base*.74,62)*envelope(s,.16,.59)
    y+=.28*metal(s,base/3)
    render('whisper'+str(i),y)
t=time(.9)
render('sidestep',hiss(t,270,132)*envelope(t,.028,.085)+.21*hiss(t,2420,1220)*envelope(t,.029,.092))
render('opening',metal(t,441)*envelope(t,.006,.29)+impact(t,65))
render('marrow',impact(t,88)+.33*metal(t,513)*np.exp(-t*15)+.52*hiss(t,1830,914)*envelope(t,.001,.029)+.6*impact(np.maximum(0,t-.062),163))
render('rupture',impact(t,64)+.59*hiss(t,341,302)*envelope(t,.001,.057)+.18*hiss(t,1572,530)*envelope(np.maximum(0,t-.035),.01,.052))
render('valve',.34*hiss(t,360,154)*envelope(t,.06,.15)+.8*metal(t,257)*np.exp(-t*13))
render('carve',hiss(t,573,220)*envelope(t,.006,.082)+impact(t,103))
render('latch',metal(t,392)*np.exp(-t*3)+.54*metal(np.maximum(t-.14,0),587)*np.exp(-t*3))

# Air forced past an irregular glottal pulse, filtered by two resonances.
t=time(2.35)
f0=53+14*np.sin(t*3)+4*np.sin(t*19)+hiss(t,19,12)*3
phase=tau*np.cumsum(f0)/rate
rattle=(.4+.6*np.maximum(np.sin(phase),0))*(.85+.15*np.sin(t*37))
snarl=.35*np.sin(phase*2)+.24*np.sin(phase*3)+.1*np.sin(phase*5)
snarl+=rattle*(.45*hiss(t,210,79)+.4*hiss(t,516,120)+.16*hiss(t,1340,346))
render('snarl',np.tanh(snarl*1.48)*envelope(t,.16,1.8)*(.74+.22*np.sin(t*6)))

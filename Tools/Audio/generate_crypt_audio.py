"""Original deterministic grave grinding, stone emergence and dry bone sounds."""
from pathlib import Path
import wave
import numpy as np

ROOT=Path(__file__).resolve().parents[2]/'Assets/_Game/Audio/Crypt'
ROOT.mkdir(parents=True,exist_ok=True)
rate=24000
rng=np.random.default_rng(18001950)
def write(name,sound):
    sound=np.tanh(sound*1.5)
    sound=sound/max(1,np.max(np.abs(sound))/.88)
    with wave.open(str(ROOT/(name+'.wav')),'wb') as out:
        out.setnchannels(1);out.setsampwidth(2);out.setframerate(rate);out.writeframes((sound*32767).astype('<i2').tobytes())
for name,duration in [('grave_stone',2.4),('crypt_rise',1.6),('bone_break',.85),('bone_strike',.5)]:
    t=np.arange(int(duration*rate))/rate
    noise=rng.normal(0,1,len(t));low=np.convolve(noise,np.ones(45)/45,'same')
    if name=='grave_stone':
        env=np.sin(np.pi*t/duration)**.65
        sound=(low*1.9+noise*.035+np.sin(t*2*np.pi*63)*.07)*env
        for at in (.18,.49,1.10,1.7,2.19):sound+=np.sin(t*2*np.pi*122)*np.exp(-np.maximum(0,t-at)*40)*(t>=at)*.15
    else:
        sound=np.zeros_like(t)
        for at in np.sort(rng.uniform(0,duration*.65,12 if name=='bone_break' else 6)):
            q=np.maximum(0,t-at)
            sound+=(t>=at)*np.exp(-q*(28 if name!='crypt_rise' else 14))*(noise*.12+np.sin(q*2*np.pi*rng.uniform(440,1100))*.14+np.sin(q*2*np.pi*rng.uniform(160,330))*.10)
        if name=='crypt_rise':sound+=low*np.sin(np.pi*t/duration)*.8
    sound*=np.minimum(1,t/.015)*np.minimum(1,(duration-t)/.035)
    write(name,sound)
# Original 136 BPM, eight-bar minor/tritone ostinato. Circular tails make a clean loop.
beat=60/136;duration=beat*32;t=np.arange(round(duration*rate))/rate
sound=np.zeros_like(t);notes=[55,55,65.406,51.913,55,73.416,58.270,51.913]
for step in range(64):
    q=np.mod(t-step*beat*.5,duration);freq=notes[(step//2)%len(notes)]
    env=(1-np.exp(-q*180))*np.exp(-q*10)
    sound+=(np.sin(2*np.pi*freq*q)+.24*np.sin(2*np.pi*freq*2*q)+.10*np.sin(2*np.pi*freq*3.01*q))*env*.16
for step in range(32):
    q=np.mod(t-step*beat,duration);env=np.exp(-q*22)
    sound+=np.sin(2*np.pi*(42*q+2*(1-np.exp(-q*35))))*env*(.40 if step%4==0 else .24)
    sound+=rng.normal(0,1,len(t))*np.exp(-q*125)*.035
for step in range(16):
    q=np.mod(t-(step*2+1)*beat,duration)
    sound+=(np.sin(q*2*np.pi*613)+np.sin(q*2*np.pi*971))*np.exp(-q*15)*.034
for cycles,gain in [(419,.035),(445,.025),(837,.02)]:sound+=np.sin(2*np.pi*cycles*t/duration)*gain*(.8+.2*np.cos(2*np.pi*t/duration*8))
write('crypt_battle',sound)
t=np.arange(int(.55*rate))/rate;noise=rng.normal(0,1,len(t))
sound=noise*np.sin(np.pi*t/.55)**2*.18+np.sin(2*np.pi*1130*t)*np.exp(-np.maximum(0,t-.28)*30)*(t>.28)*.1
write('warden_sword',sound)
t=np.arange(4*rate)/rate;noise=rng.normal(0,1,len(t));low=np.convolve(noise,np.ones(19)/19,'same')
sound=low*.16
for at in rng.uniform(0,4,45):
    q=np.mod(t-at,4);sound+=noise*np.exp(-q*200)*.15
write('torch_crackle',sound)
print('Seven original crypt clips authored, including the 136 BPM guardian score.')

"""Verify the actual URP flashlight-on/off screenshots, without editing images."""
import json
from pathlib import Path
from PIL import Image,ImageStat
ROOT=Path(__file__).resolve().parents[2]
def brightness(name):
    with Image.open(ROOT/'Docs/Screenshots'/name) as image:
        means=ImageStat.Stat(image.convert('RGB')).mean
        return sum(means)/3/255
lit=brightness('131-crypt-fork-flashlight.png')
dark=brightness('132-crypt-no-light.png')
with Image.open(ROOT/'Docs/Screenshots/131-crypt-fork-flashlight.png') as image:
    histogram=image.convert('L').histogram()
    pixels=sum(histogram)
    visible=sum(histogram[26:])/pixels
    clipped=sum(histogram[245:])/pixels
assert dark<.003, 'The crypt is illuminated with the flashlight off: '+str(dark)
assert .08<lit<.40, 'The lit corridor is too dark or overexposed: '+str(lit)
assert visible>.45, 'Too little of the corridor is readable: '+str(visible)
assert clipped<.03, 'Overexposure obscures the masonry: '+str(clipped)
data={'passed':True,'flashlightOnMean':lit,'flashlightOffMean':dark,'visibleFraction':visible,'clippedFraction':clipped,'method':'Readability, exposure and mean RGB values in the same Unity URP view with the only navigation light switched on and off; images are unchanged.'}
(ROOT/'Logs/CryptDarknessVerification.json').write_text(json.dumps(data,indent=2),encoding='utf-8')
print('CRYPT DARKNESS PASS:',json.dumps(data))

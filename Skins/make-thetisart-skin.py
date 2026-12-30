# make-thetisart-skin.py - the skin "ThetisART": "AetherSDR Style" (make-aether-skin.py) with the spectrum and waterfall
# of ArtSDR's SDRuno theme (Jull1ano fork; the colours need ForkLook.cs, other Thetis builds ignore them).
#
# Copies <skins folder>\AetherSDR Style to <skins folder>\ThetisART, draws the spectrum's background as ArtSDR's (its dark
# blue-grey, darker downwards, the left and the top edge fading to black) and adds <ForkTheme><Colours>: Setup's colour
# controls by name, values as in the database. ForkSkinColours.Names (ForkLook.cs) lists what a skin may set.
#
# Usage: python -I make-thetisart-skin.py <skins folder>      (run make-aether-skin.py first; Thetis may run)
import os, random, shutil, sys
from PIL import Image

skins = sys.argv[1]
src, out = os.path.join(skins, 'AetherSDR Style'), os.path.join(skins, 'ThetisART')
if not os.path.isfile(os.path.join(src, 'AetherSDR Style.xml')):
    sys.exit('no AetherSDR Style in ' + skins)
os.makedirs(os.path.join(out, 'Console'), exist_ok=True)
for f in os.listdir(os.path.join(src, 'Console')):
    shutil.copyfile(os.path.join(src, 'Console', f), os.path.join(out, 'Console', f))

# ArtSDR's values, 2026-12-30 (settings.json, mainSp.colors): background 141B21 x 0.72, grid 8080FF at 17 %, text F0F0FF,
# trace DCDCDC, VFO C80000, passband white at 6 %, peak hold 808080 at 20 %, fill opacity 90 %, snap 59FF84
COLOURS = [
    ('tbBackgroundAlpha', '0'), ('clrbtnBackground', '20.27.33.255'),
    ('tbGridCourseAlpha', '43'), ('clrbtnGrid', '128.128.255.255'),
    ('tbGridFineAlpha', '22'), ('clrbtnGridFine', '128.128.255.255'),
    ('tbHGridColorAlpha', '43'), ('clrbtnHGridColor', '128.128.255.255'),
    ('clrbtnZeroLine', '200.0.0.255'), ('clrbtnText', '240.240.255.255'),
    ('tbRX1FilterAlpha', '16'), ('clrbtnFilter', '255.255.255.255'),
    ('tbActiveSpectralPeakAlpha', '52'), ('clrbtnActiveSpectralPeak', '128.128.128.255'),
    ('tbDataLineAlpha', '255'), ('clrbtnDataLine', '220.220.220.255'),
    ('tbDataFillAlpha', '230'), ('clrbtnDataFill', '2.95.163.255'),
    ('chkPanadpatorGradient', 'False'), ('chkForkFillGradient', 'False'), ('chkForkLineGradient', 'False'),
    ('udForkSdrunoShift', '-13'), ('udForkSdrunoWfShift', '15'), ('udForkSdrunoWfRange', '49'), ('chkForkSdrunoFill', 'True'),
    ('comboColorPalette', 'SDRuno'), ('comboRX2ColorPalette', 'SDRuno'), ('comboColorPalette_tx', 'SDRuno'),
    ('clrbtnForkSnap', '89.255.132.255'),
]
xml = open(os.path.join(src, 'AetherSDR Style.xml'), encoding='utf-8', newline='').read()
nl = '\r\n' if '\r\n' in xml else '\n'
end = '  </ForkTheme>' + nl
assert xml.count(end) == 1 and '<Colours>' not in xml
lines = ['    <Colours>'] + ['      <%s>%s</%s>' % (k, v, k) for k, v in COLOURS] + ['    </Colours>']
xml = xml.replace(end, nl.join(lines) + nl + end)
open(os.path.join(out, 'ThetisART.xml'), 'w', encoding='utf-8', newline='').write(xml)

# the spectrum's background (Thetis stretches it over the whole display; the waterfall covers its lower part)
W, H = 1920, 1080
TOP, K, SPLIT = (20, 27, 33), 0.72, 0.56            # the gradient ends where the panadapter does
LEFT, UP = 170 * W / 1680.0, 15 * H / 640.0         # 170 and 15 px at 100 %, on a display of about 1680 x 640
rnd = random.Random(1)
img = Image.new('RGB', (W, H))
px = img.load()
for y in range(H):
    v = 1 - (1 - K) * min(1.0, y / (H * SPLIT))
    v *= min(1.0, y / UP)
    for x in range(W):
        k = v * min(1.0, x / LEFT)
        d = rnd.random()                            # dithered: no steps in the dark
        px[x, y] = (int(TOP[0] * k + d), int(TOP[1] * k + d), int(TOP[2] * k + d))
img.save(os.path.join(out, 'Console', 'picDisplay.png'), optimize=True)
print('ThetisART:', len(os.listdir(os.path.join(out, 'Console'))), 'pictures,', len(COLOURS), 'colours, background',
      os.path.getsize(os.path.join(out, 'Console', 'picDisplay.png')) // 1024, 'KB')

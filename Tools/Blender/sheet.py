"""Contact sheet of the RTS-view previews: python3 Tools/Blender/sheet.py [out.png]  (German left, Soviet right, one pair per row)"""
import os, sys
from PIL import Image, ImageDraw
D = os.path.join(os.path.dirname(__file__), '..', '..', 'Screenshots', 'Buildings', 'Player')
pairs = ['HQ', 'Barracks', 'MotorPool', 'Depot', 'House', 'Plant', 'Bunker']
CW, CH = 560, 400
sheet = Image.new('RGB', (CW * 2, CH * len(pairs)), (40, 40, 40))
for r, n in enumerate(pairs):
    for c, f in enumerate(('German', 'Soviet')):
        p = os.path.join(D, f + n + '_rtsF.png')
        if not os.path.exists(p):
            continue
        im = Image.open(p).convert('RGB')
        w, h = im.size
        # crop the middle where the building sits, scale to the cell
        box = (int(w * 0.22), int(h * 0.12), int(w * 0.78), int(h * 0.88))
        im = im.crop(box).resize((CW, int(CW * (box[3] - box[1]) / (box[2] - box[0]))))
        sheet.paste(im.crop((0, 0, CW, CH)), (c * CW, r * CH))
        ImageDraw.Draw(sheet).text((c * CW + 8, r * CH + 6), f + n, fill=(255, 255, 255))
out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(D, '..', 'RTS_sheet.png')
sheet.save(out)
print(out)

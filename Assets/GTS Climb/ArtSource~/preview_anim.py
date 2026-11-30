import json, sys
from PIL import Image
bg=Image.open('/home/claude/work/out/GTTS_Background_Final.png').convert('RGBA')
man=json.load(open('/home/claude/work/out/Anim/overlays.json'))
box=tuple(int(v) for v in sys.argv[1].split(','))  # x0,y0,x1,y1
scale=int(sys.argv[2]); out=sys.argv[3]
frames=[]
for f in range(8):
    im=bg.copy()
    for m in man:
        fr=Image.open(f"/home/claude/work/out/Anim/{m['name']}/{m['name']}_{f % m['frames']:02d}.png")
        im.alpha_composite(fr,(m['x'],m['y']))
    c=im.crop(box); c=c.resize((c.width*scale,c.height*scale),Image.NEAREST)
    frames.append(c.convert('RGB'))
frames[0].save(out,save_all=True,append_images=frames[1:],duration=130,loop=0)
# also a strip of 2 frames for viewing
s=Image.new('RGB',(frames[0].width*2+6,frames[0].height)); s.paste(frames[0],(0,0)); s.paste(frames[3],(frames[0].width+6,0)); s.save(out.replace('.gif','_2f.png'))

import sys
from PIL import Image, ImageDraw
import layout as L
PL='/home/claude/work/out/Platforms/'
bg=Image.open('/home/claude/work/out/GTTS_Background_Final.png').convert('RGBA')
im=bg.copy()
ov=Image.new('RGBA',im.size,(0,0,0,0)); d=ImageDraw.Draw(ov)
show_walls = '--walls' in sys.argv
if show_walls:
    for chain in (L.LEFT_SIDE, L.RIGHT_SIDE): d.line(chain, fill=(255,40,40,255), width=2)
    for (x0,y0,x1,y1) in L.WATER: d.rectangle([x0,y0,x1-1,y1-1],outline=(0,255,255,160))
    for (x0,y0,x1,y1,f) in L.WATERFALL_PUSH: d.rectangle([x0,y0,x1-1,y1-1],outline=(0,120,255,200))
    for (x0,y0,x1,y1,a,f) in L.WIND: d.rectangle([x0,y0,x1-1,y1-1],outline=(255,255,255,120))
im.alpha_composite(ov)
def tiled(sprite,w):
    s=Image.open(PL+sprite+'.png'); h=s.height
    out=Image.new('RGBA',(w,h)); 
    out.alpha_composite(s.crop((0,0,12,h)),(0,0))
    x=12
    while x<w-12:
        seg=s.crop((12,0,36,h)); cw=min(24,w-12-x); out.alpha_composite(seg.crop((0,0,cw,h)),(x,0)); x+=cw
    out.alpha_composite(s.crop((36,0,48,h)),(w-12,0))
    return out
for p in L.P:
    spr,h,ow,sl=L.KINDS[p['kind']]
    t=tiled(spr,int(p['w']))
    if p.get('blink'): t.putalpha(t.split()[3].point(lambda v:v*170//255))
    im.alpha_composite(t,(int(p['cx']-p['w']/2),int(p['y'])))
d=ImageDraw.Draw(im)
for (nid,x,y) in L.NPCS:
    d.rectangle([x-5,y-14,x+5,y-1],fill=(255,0,255,255)); d.text((x-12,y-26),nid,fill=(255,255,255,255))
# player-size marker at spawn
sx,sy=L.SPAWN; d.rectangle([sx-4,sy-15,sx+4,sy-1],fill=(40,40,40,255),outline=(255,255,255,255))
x,y=L.ROCKET; r=Image.open(PL+'Rocket.png'); im.alpha_composite(r,(x-13,y-48))
lab=Image.open('/home/claude/work/out/lab/Lab_0.png'); 
if '--lab' in sys.argv: im.alpha_composite(lab,L.LAB['overlay_px'])
im.save('/home/claude/work/layout_full.png')
for name,(a,b) in {'core':(2840,3200),'caves':(2420,2860),'ruins':(2020,2440),'ice':(1580,2040),'sea':(1090,1600),'surf':(690,1110),'atmo_lo':(330,720),'atmo_hi':(40,360)}.items():
    c=im.crop((0,a,480,b)); c.resize((c.width*2,c.height*2),Image.NEAREST).save(f'/home/claude/work/lay_{name}.png')

import sys
from PIL import Image, ImageDraw
bg=Image.open('/home/claude/work/out/GTTS_Background_Final.png').convert('RGBA')
y0,y1=int(sys.argv[1]),int(sys.argv[2]); out=sys.argv[3]; S=2
c=bg.crop((0,y0,480,y1)).resize((480*S,(y1-y0)*S),Image.NEAREST)
d=ImageDraw.Draw(c)
for x in range(0,481,16):
    d.line([(x*S,0),(x*S,c.height)],fill=(255,255,255,70 if x%80 else 160))
for y in range((y0//16)*16,y1,16):
    yy=(y-y0)*S
    d.line([(0,yy),(c.width,yy)],fill=(255,255,255,70 if y%80 else 160))
    if y%32==0: d.text((2,yy+1),str(y),fill=(255,255,0,255))
for x in range(0,481,80): d.text((x*S+2,2),str(x),fill=(0,255,255,255))
c.save(out)

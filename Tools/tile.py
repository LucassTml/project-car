"""python Tools/tile.py out.jpg columns width file..."""
import sys; from PIL import Image
o,c,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); I=[Image.open(f) for f in sys.argv[4:]]; h=round(I[0].height*w/I[0].width); r=(len(I)+c-1)//c; s=Image.new('RGB',(c*w,r*h))
for i,m in enumerate(I): s.paste(m.resize((w,h)),(i%c*w,i//c*h))
s.save(o,quality=88)

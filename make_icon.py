from PIL import Image, ImageDraw
s=1024
im=Image.new('RGBA',(s,s))
d=ImageDraw.Draw(im)
for y in range(s):
    d.line((0,y,s,y),fill=(3,175-79*y//s,169-37*y//s))
mask=Image.new('L',im.size)
ImageDraw.Draw(mask).rounded_rectangle((12,12,1011,1011),239,fill=255)
im.putalpha(mask)
link=Image.new('RGBA',im.size)
d=ImageDraw.Draw(link)
for a,b in [(52,563),(461,972)]:
    d.rounded_rectangle((a,317,b,707),195,outline='white',width=102)
d.rectangle((315,405,709,619),fill=(0,0,0,0))
d.rounded_rectangle((314,467,710,557),50,fill='white')
im.alpha_composite(link.rotate(45,resample=Image.Resampling.BICUBIC))
im.save('LinkDesk.ico',sizes=[(n,n) for n in (16,20,24,28,32,40,48,64,96,128,256)])
im.resize((96,96),Image.Resampling.LANCZOS).save('docs/icon.png')

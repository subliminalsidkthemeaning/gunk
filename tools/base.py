from PIL import Image
import numpy as np
pal=['ff00ff','171321','405924','688938','a4c444','cddc79','ffdc18','fff5bd','ed1929','961534','ffffff','8794af','413454','e8884c','86d8da','364c79']
colors=np.array([list(bytes.fromhex(c)) for c in pal])
def snap(im,size):
 a=np.array(im.convert('RGB').resize(size,Image.Resampling.BOX),int)
 i=((a[:,:,None]-colors)**2).sum(3).argmin(2)
 i[(a[:,:,0]>135)&(a[:,:,2]>115)&(a[:,:,1]<80)]=0
 return i
def rgba(i):
 return Image.fromarray(np.dstack([colors[i],(i!=0)*255]).astype('uint8'))
if __name__=='__main__':
 im=Image.open('art/options.png')
 print(im.size)
 b=snap(im.crop((645,62,1221,579)),(48,48))
 b[(b==12)|(b==9)]=1
 b[0,28]=1
 b[22,11]=1
 b[39,23]=1
 b[29,23:26]=[9,8,8]
 for y,line in enumerate("""
444444444444441114
443444444444114414
434444444441444444
414444414414444441
411111111441111111
441661661441661614
441666613443166614
434111134444311134
443333444444433344
444444444444441144
444441444441117144
444444111114417144
444444444444441344""".strip().splitlines(),12):
  b[y,15:33]=list(map(int,line))
 np.save('art/base',b)
 s=rgba(b)
 s.save('art/base.png')
 out=Image.new('RGB',(420,184))
 for j,c in enumerate(['#efefef','#202128']):
  x=j*210
  out.paste(c,(x,0,x+210,184))
  out.paste(['#dadada','#111117'][j],(x,152,x+210,184))
  for k in range(1,4):
   t=s.resize((48*k,48*k),0)
   if k<3:out.paste(t,(x+12+(k-1)*78,152-t.height),t)
 out.save('shots/base.png')
 s.resize((384,384),0).save('art/detail.png')

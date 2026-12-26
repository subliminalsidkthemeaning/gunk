from base import *
from pathlib import Path
import math,json
colors[11]=[184,202,138]
b=np.load('art/base.npy')
parts={}
def part(name,a):
 parts[name]=a
 return a
def pixels(*lines):return np.array([[int(c,16) for c in l] for l in lines])
def scale(a,w,h):return np.array(Image.fromarray(a.astype('uint8')).resize((w,h),0))
def stamp(dst,a,x,y):
 x,y=round(x),round(y)
 h,w=a.shape
 sl=dst[max(0,y):y+h,max(0,x):x+w]
 p=a[max(0,-y):max(0,-y)+len(sl),max(0,-x):max(0,-x)+sl.shape[1]]
 sl[p>0]=p[p>0]
def turn(a,deg,x,y):
 return np.array(Image.fromarray(a.astype('uint8')).rotate(deg,0,center=(x,y)))
def edge(a):
 r=a.copy()
 for axis in (0,1):
  for i in (-1,1):r[(a==0)&(np.roll(a,i,axis)>0)]=11
 return r
# retain crown and hair, close contour under the ear sockets
h=b[:28,11:37].copy()
for y,d in enumerate([9,6,5,4,3,2,2,1,1,1,0,0,0,0,0,0,0,0,1,2,3,5,7,10],4):
 h[y]=0;h[y,d:26-d]=1
 if y<27:h[y,d+1:25-d]=4
 if 21<=y<27:h[y,d+1:25-d]=3;h[y,d+2:24-d]=4
h[4:8]=b[4:8,11:37];h[5:8][h[5:8]>1]=4
head=part('head',scale(h,29,30))
ear=part('earL',b[8:28,:14].copy());ear[14:,11:]=0;ear[:2,12:]=0
ear[8:13,12:]=2
part('earR',ear[:,::-1])
body=b[27:43,15:34].copy()
for y,d in enumerate([4,3,2,2,1,1,0,0,0,0,0,0,1,1,3,6]):
 body[y,:d]=0;body[y,19-d:]=0
 body[y,d]=body[y,18-d]=1
 body[y,d+1:18-d]=4
 if 5<=y<=14:body[y,d+2:17-d]=5
body[12,8]=1;body[15]=b[42,15:34];body[15,:5]=0;body[15,-5:]=0
part('body',body)
arm=b[27:41,10:20].copy()
for y,n in enumerate([10,10,8,7,7,6,6,6,6,6,6,6,5,4]):
 arm[y,n:]=0;arm[y,n-1]=1
arm[-2:,4:]=0
leg=b[41:,13:23].copy();leg[:3,:4]=0;leg[:3,4:9]=[1,3,3,3,1];leg[:3,9]=0
for name,a in [('arm',arm),('leg',leg)]:
 part(name+'L',a);part(name+'R',a[:,::-1])
tie=part('tie',pixels('18881000','19881000','01111000','00181000','00188100','00188810','00188881','00018810','00018100','00011000'))
eyes=part('eyes',pixels('111111111','166611661','016616610','011666610','000111100'))
brow=part('brows',pixels('000011110','001110011','011000001','110000000'))
mouth=part('mouth',pixels('0000000001111','1000000111771','0111111001710','0000000000100'))
def face(k=0):
 a=np.zeros((15,21),int)
 for side in range(2):
  x=side*12
  stamp(a,eyes if not side else eyes[:,::-1],x,5)
  stamp(a,brow if side else pixels('100000001','111111111'),x,0 if side else 4)
 stamp(a,mouth,5,10)
 return a
def add(a,p,x,y,angle=0,px=0,py=0):
 l=np.zeros_like(a);stamp(l,p,x,y)
 stamp(a,turn(l,angle,x+px,y+py) if angle else l,0,0)
def pose(name,f,expression=0,show=True,ears=0):
 t=f*math.pi/4;s=math.sin(t);c=math.cos(t);z=math.cos(2*t)
 a=np.zeros((72,72),int)
 hip=name=='hip'
 dx=round(4*s) if hip else 0
 dy=round(z) if hip else round(-abs(c)*2)
 hx=36-round(s) if hip else 36+round(s)
 hy=15+dy
 bx=27+dx;by=43+dy
 for j,d in enumerate((-1,1)):
  lx=36+d*6-5
  ly=57
  if not hip:lx+=round(d*s*3);ly-=round(max(0,d*c)*4)
  for yy in range(by+11,ly+4):
   u=(yy-by-11)/(ly+4-by-11)
   xx=round((bx+9+d*4)*(1-u)+(lx+5-d*2)*u)
   a[yy,xx-2:xx+3]=[1,3,3,3,1]
  add(a,parts['leg'+'LR'[j]],lx,ly,0 if hip else max(0,d*c)*24,5,3)
 stamp(a,body,bx,by)
 for j,d in enumerate((-1,1)):
  add(a,parts['arm'+'LR'[j]],bx+(-4 if not j else 13),by, d*34 if hip else -s*39,7 if not j else 3,2)
 add(a,tie,bx+7,by+1,(-32*c if hip else -26+18*c),2,1)
 for j,d in enumerate((-1,1)):
  add(a,parts['ear'+'LR'[j]],hx+(-24 if not j else 10),hy+9,d*(ears+z*9+6*s),12 if not j else 2,5)
 stamp(a,head,hx-14,hy)
 if show:stamp(a,face(expression),hx-10,hy+12)
 return edge(a),(hx-10,hy+12,0)
def preview(name,frames):
 imgs=[]
 for a in frames:
  im=Image.new('RGB',(88,76),'#21232d')
  im.paste('#12121b',(0,64,88,76))
  im.paste(rgba(a),(8,0),rgba(a))
  imgs.append(im.resize((352,304),0))
 imgs[0].save('shots/'+name+'.gif',save_all=True,append_images=imgs[1:],duration=110,loop=0)
 return np.hstack(frames)
if __name__=='__main__':
 Path('art/parts').mkdir(exist_ok=True)
 for k,v in parts.items():rgba(v).save('art/parts/'+k+'.png')
 rows=[preview(n,[pose(n,i)[0] for i in range(8)]) for n in ['walk','hip']]
 rgba(np.vstack(rows)).resize((1152,288),0).save('shots/test.png')

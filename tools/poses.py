from faces import *
# Planted feet move back a fixed number of pixels per frame. Timing.Stride in the app uses the same numbers.
stride=dict(walk=3,run=5,carry=5,sneak=2)
def gait(n,f,j):
 d=stride[n];p=(f+4*j)%8
 if p<4:return round(d*(1.5-p)),0
 return round(d*(-.9+.6*(p-4))),(4 if n in ('run','carry') else 3)*[.6,1,1,.6][p-4]
def frame(n,f,k=None,ears=0):
 n=n.lower()
 if n=='hip' and k in (None,0):return pose(n,f,show=k!=None,ears=ears)
 t=f*math.pi/4;s=math.sin(t);c=math.cos(t);z=math.cos(2*t)
 a=np.zeros((72,72),int)
 dx=dy=lean=lift=spin=0
 earAngle=4*s; flap=9*s
 arms=[0,0];feet=[0,0];step=0;stretch=0
 if n=='idle':dy=round(s);earAngle=6*c
 if n=='mimic':lean=[-6,-4,-2,-1,1,2,4,6][f];lift=round(abs(lean)/3);earAngle=lean*3;arms=[-lean*2,-lean*2];flap=-26
 if n=='walk':dy=-round(abs(c)*2);lean=round(s);arms=[-s*39,-s*39];flap=-26+18*c;earAngle=z*9+6*s
 if n=='hip':
  a,m=pose(n,f,show=False,ears=ears);stamp(a,expression(k),*m[:2]);return a,m
 if n in ('run','sneak'):
  run=n=='run';lean=4 if run else 2
  dy=-round(abs(c)*3) if run else 2;arms=[-s*65-20,-s*65+20] if run else [-62+22*c,78+20*s]
  flap=-78+15*z;earAngle=18*z
 if n=='jump':
  dy=-3;arms=[-121+24*s,121-24*s];feet=[4+2*s,4-2*s];earAngle=45+25*c;flap=-55
 if n=='fall':
  arms=[-84+25*c,84-25*c];feet=[3+3*s,3-3*s];earAngle=45*f;flap=164+16*s
 if n=='land':
  dy=[6,8,5,-2,2,-1,1,0][f];stretch=[4,6,3,-2,2,0,1,0][f];arms=[-dy*9,dy*9];earAngle=-dy*5
 if n in ('plant','death'):
  spin=1;dy=2;arms=[-82+8*s,49];flap=155 if f<5 else 110;earAngle=-18;lean=round(s)
 if n in ('sit','sleep'):
  dy=4;feet=[2+2*s,2-2*s];arms=[-18,18];lean=-3 if n=='sleep' else 0
  if n=='sleep':lift=round(2+s);earAngle=-18+5*c;arms=[19,-21]
 if n=='grab':lean=round(3*s);dy=-2;lift=-2;feet=[3+3*c,3-3*c];earAngle=-24;arms=[-19-14*s,19-14*s]
 if n=='dizzy':dx=round(3*s);lean=round(3*c);lift=round(z);arms=[-72+19*c,72+19*c];earAngle=20*s
 if n=='push':dx=round(2*s);lean=3;dy=2;arms=[74+14*c,76+8*s];step=3;feet=[0,1];flap=-48
 if n=='pounce':dy=4;dx=round(4*z);lean=-dx;lift=1;arms=[-45,45];earAngle=30+9*s
 if n=='laugh':dy=round(2*z);arms=[41+9*c,86+10*z];lean=-2;earAngle=12*z
 if n=='dust':arms=[45+30*z,-20-35*c] if f<5 else [5,-51+12*c];flap=32*s if f<6 else 0;lift=round(z)
 if n=='climb':arms=[-146+48*s,146+48*s];feet=[4+4*s,4-4*s];dy=round(-2+z);lean=2
 if n=='peek':lean=round(s*4);dy=round(4-4*c);arms=[-58,74];earAngle=-16
 if n=='clap':arms=[36+16*c,-36-16*c];lift=round(s)
 if n=='shuffle':dx=round(3*s);feet=[max(0,c)*2,max(0,-c)*2];arms=[-25+16*s,25+16*s];lean=-dx
 if n=='victory':arms=[-132+42*c,132+42*c];dy=-round(abs(s)*5);feet=[4+4*s,4-4*s];flap=65*c;earAngle=34*z;lean=round(4*s)
 if n=='cry':arms=[142+8*z,-142-8*z];lift=round(2+z);earAngle=-18
 if n=='tongue':lift=round(s);arms=[12,-12];earAngle=15*z
 if n=='type':arms=[55+17*z,-55+17*z];lift=round(z);earAngle=9*c
 if n=='carry':arms=[-142,140];dy=round(-abs(c)*3);flap=-65+12*c
 if n=='eat':arms=[87+45*s,-87-45*s];stretch=round(2+2*s);lift=round(2*c);earAngle=19*c
 if n=='knock':arms=[0,79+32*z];lean=round(2+2*z)
 if n=='stomp':feet=[max(0,8*s),max(0,-8*s)];dy=round(z*2);arms=[-34+18*s,34+18*s];earAngle=25*z
 if n=='death':feet=[0,round(2+2*s)];flap=30
 if ears and n not in ('fall','plant','death'):
  earAngle=ears+round(4*s)
 bx=27+dx;by=43+dy;hx=36+dx+lean;hy=15+dy+lift
 for j,d in enumerate((-1,1)):
  lx=31+d*6+round(step*s*d);ly=57-round(feet[j]);tilt=d*feet[j]*6
  if n in stride:
   sx,up=gait(n,f,j);lx+=sx;ly-=round(up);tilt=-up*6
  if n in ('sit','sleep'):lx+=d*3;ly+=2
  for yy in range(by+9,ly+4):
   u=(yy-by-9)/(ly+4-by-9)
   xx=round((bx+9+d*4)*(1-u)+(lx+5-d*2)*u)
   a[yy,xx-2:xx+3]=[1,3,3,3,1]
  add(a,parts['leg'+'LR'[j]],lx,ly,tilt,5,3)
 stamp(a,scale(body,19+2*stretch,max(9,16-max(0,dy))),bx-stretch,by)
 for j,d in enumerate((-1,1)):
  add(a,parts['arm'+'LR'[j]],bx+(-4 if not j else 13),by,arms[j],7 if not j else 3,2)
  add(a,parts['ear'+'LR'[j]],hx+(-24 if not j else 10),hy+9,d*earAngle,12 if not j else 2,5)
 if n=='laugh':stamp(a,pixels('0111111110','1444444441','0111111110'),bx+21,by+round(2-2*z))
 add(a,tie,bx+7,by+1,flap,2,1)
 stamp(a,head,hx-14,hy)
 if k!=None:stamp(a,expression(k),hx-10,hy+12)
 if n=='tongue':stamp(a,pixels('18881','18881','01810','00100'),hx+1,hy+25+round(s))
 if n=='cry':
  for d in [-1,1]:stamp(a,pixels('0e0','eee','0e0'),hx+7*d,hy+22+f)
 if n in ('fall','plant'):add(a,scale(tie,8,16),bx+7,by+1,flap,2,1)
 x,y=hx-10,hy+12
 if n in ('clap','type','dust','eat','cry'):
  for j,d in enumerate((-1,1)):
   gap={'clap':round(2+2*(1-c)),'type':5,'dust':4,'cry':6,'eat':3}[n]
   yy={'clap':3,'type':5+d*round(z*2),'dust':round(4+3*c),'cry':-6,'eat':round(-1+3*s)}[n]
   stamp(a,pixels('01110','14441','13431','01110'),bx+7+d*gap,by+yy)
 if spin:
  a=np.rot90(a,-1);bottom=np.nonzero(a)[0].max()
  a=np.roll(a,63-bottom,axis=0)
  x,y=71-(y+7)-10,x+10+63-bottom-7
 return edge(a),(x,y,spin)

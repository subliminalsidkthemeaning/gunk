"""Website art, all of it cut from the app's own sprite and palette."""
from poses import *
import json,random
INK,GREEN,YELLOW,RED=1,4,6,8
H=74
def slab(a,points,width,seed):
    """One wobbly brush stroke, the way he'd do it."""
    r=random.Random(seed);wob=0
    for (x0,y0),(x1,y1) in zip(points,points[1:]):
        n=int(max(abs(x1-x0),abs(y1-y0)))
        for i in range(n+1):
            if i%6==0:wob=r.choice([-1,0,0,1])
            x=x0+(x1-x0)*i/n;y=y0+(y1-y0)*i/n
            if abs(x1-x0)>abs(y1-y0)*1.6:a[max(0,int(y-width/2+wob)):int(y+width/2),int(x)]=INK
            else:a[int(y),max(0,int(x-width/2+wob)):int(x+width/2)]=INK
def letters():
    w=17;out=[]
    g=np.zeros((H,70),int);slab(g,[(62,13),(12,11)],w,1);slab(g,[(12,4),(10,68)],w,2);slab(g,[(4,63),(60,65)],w-1,3);slab(g,[(56,36),(57,70)],w,4);slab(g,[(34,41),(62,42)],w-3,5)
    out.append((g,0,3))
    x=np.zeros((H,68),int);slab(x,[(11,2),(11,66)],w,6);slab(x,[(4,63),(60,61)],w,7);slab(x,[(56,6),(55,69)],w-1,8);out.append((x,74,0))
    n=np.zeros((H,72),int);slab(n,[(11,5),(12,71)],w,9);slab(n,[(13,8),(58,66)],w+4,10);slab(n,[(60,3),(59,70)],w,11);out.append((n,146,4))
    k=np.zeros((H,70),int);slab(k,[(11,1),(12,70)],w,12);slab(k,[(56,4),(20,40)],w+3,13);out.append((k,222,1))
    leg=np.zeros((H,70),int);slab(leg,[(29,34),(58,69)],w+4,14)
    return out,leg
def crop(a):
    y,x=np.nonzero(a);return a[y.min():y.max()+1,x.min():x.max()+1]
def title(whole=False):
    a=np.zeros((H+6,296),int);ls,leg=letters()
    for l,x,y in ls:stamp(a,l,x,y)
    if whole:stamp(a,leg,222,1)
    return crop(a)
def missing():
    ls,leg=letters();k=ls[3][0]
    return crop(np.where(k>0,0,leg))
ROWS='Walk Idle Run Fall Land Plant Sit Sleep Grab Dizzy Push Hip Laugh Dust Carry Stomp Climb'.split()
FACE=dict(Fall=2,Plant=9,Sleep=10,Dizzy=9,Push=5,Laugh=7,Dust=4,Grab=2,Stomp=5,Land=5,Hip=7)
def sheet():
    rows=[];eyes={}
    for n in ROWS:
        k=FACE.get(n,0);frames=[];spots=[]
        for f in range(8):
            a,(x,y,spin)=frame(n,f,k)
            if k in (0,2,4,5) and not spin:
                # wipe the baked pupils; the page draws them where the visitor's cursor is
                for eye in (4,16):
                    for j in range(4,10):
                        for i in range(eye-1,eye+2):
                            row=a[y+j];q=x+i
                            if row[q]==1 and (row[q-1]==6 or row[q+1]==6):row[q]=6
                spots.append([int(x),int(y+(7 if k==2 else 6))])
            else:spots.append(0)
            frames.append(a)
        rows.append(np.hstack(frames));eyes[n]=spots
    return np.vstack(rows),eyes
def save(a,path):
    im=rgba(a).convert('RGBA');im.quantize(16,method=Image.Quantize.FASTOCTREE).save(path,optimize=True);return im.size
if __name__=='__main__':
    out=Path('site');out.mkdir(exist_ok=True)
    print('title',save(title(),out/'gunk.png'),'leg',save(missing(),out/'leg.png'))
    s,eyes=sheet();print('sheet',save(s,out/'sprite.png'))
    (out/'frames.json').write_text(json.dumps(eyes,separators=(',',':')))
    # Favicon: his face, straight from the sprite.
    a,(x,y,_)=frame('idle',0,0)
    face=np.zeros((32,32),int);stamp(face,a[y-10:y+18,x-5:x+27],0,2)
    im=rgba(face).convert('RGBA');im.resize((64,64),0).save(out/'favicon.png')
    # Preview image for links: title at 3x, him at 4x holding the leg.
    card=Image.new('RGB',(1200,630),'#ffdc18')
    def put(im,x,y,k):
        im=im.convert('RGBA');im=im.resize((im.width*k,im.height*k),0);card.paste(im,(x,y),im)
    put(rgba(title()),76,88,3)
    him,_=frame('carry',3,0)
    put(rgba(him),800,630-64*6,6)
    put(rgba(np.fliplr(missing())),800+13*6,630-64*6-56,4)
    card.save(out/'preview.png',optimize=True)

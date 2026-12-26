from export import *
Path('shots/loops').mkdir(exist_ok=True)
rows=[]
for name in names:
 frames=[]
 for f in range(8):
  a,(x,y,r)=frame(name,f)
  for k in range(11):
   p=expression(k)
   dy,dx=np.nonzero(p)
   u,v=dx-10,dy-7
   if r:u,v=-v,u
   assert (a[y+7+v,x+10+u]!=0).all(),(name,f,k)
  frames.append(frame(name,f,dict(Sleep=10,Dizzy=9,Laugh=7,Plant=9,Death=9,Fall=2,Sneak=1).get(name,0))[0])
 rows.append(preview('loops/'+name,frames))
out=rgba(np.vstack(rows));im=Image.new('RGB',out.size,'#232333');im.paste(out,mask=out);im.save('shots/contact.png')

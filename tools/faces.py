from rig import *
def expression(k):
 a=face()
 if k==0:return a
 a[:]=0
 for j in range(2):
  eye=eyes
  brow1=brow
  if k in (2,3,8):
   eye=pixels('001111100','016666610','166611661','166611661','166666661','016666610','001111100')
  if k==4:eye=pixels('111111111','166611661','011111110')
  if k in (6,7,10):eye=pixels('001111100','011000110','110000011') if k==7 else pixels('110000011','011111110')
  if k==9:eye=pixels('1100011','0110110','0011100','0110110','1100011')
  if k in (1,5,6):brow1=pixels('110000000','011100000','000111000','000001111')[:,::-1]
  if k in (2,3,4):brow1=pixels('011111110')
  if k in (8,10):brow1=brow1[:,::-1] if k==10 else brow1
  stamp(a,eye if not j else eye[:,::-1],j*12+(k==9),4 if k in (2,3,8) else 5)
  if k not in (9,10):stamp(a,brow1 if j else brow1[:,::-1],j*12,0 if k!=4 else 3)
 lips=[mouth,mouth,pixels('01110','11011','11011','01110'),pixels('011111110','117777771','011111110'),pixels('11111111'),pixels('001111111','011777771','111111111'),pixels('110000011','011111110','001700000'),pixels('1111111111111','0177111111110','0011118881100','0001188811000','0000111110000'),pixels('001111100','011000110','110000011'),pixels('1100110011','0011001100'),pixels('01110','11011','01110')][k]
 stamp(a,lips,(21-lips.shape[1])//2,15-len(lips))
 return a
if __name__=='__main__':
 rgba(np.hstack([expression(k) for k in range(11)])).resize((924,60),0).save('art/faces.png')

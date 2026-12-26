from poses import *
import struct
names='Walk Hip Idle Run Sneak Jump Fall Land Plant Sit Sleep Grab Dizzy Push Pounce Laugh Dust Climb Peek Clap Shuffle Victory Cry Tongue Type Carry Eat Knock Stomp Death Mimic'.split()
with open('src/art.bin','wb') as out:
 for rgb in colors:out.write(bytes(map(int,rgb)))
 for k in range(11):out.write(expression(k).astype('uint8').tobytes())
 for ears in [0,53,-32]:
  for name in names:
   for f in range(8):
    a,m=frame(name,f,ears=ears)
    out.write(struct.pack('BBB',*m));out.write(a.astype('uint8').tobytes())
Path('src/Motion.cs').write_text('enum Motion { '+', '.join(names)+' }\n')

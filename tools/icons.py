from pathlib import Path
import struct
import sys
b=Path(sys.argv[1]).read_bytes()
u=lambda i:struct.unpack_from('<I',b,i)[0]
h=lambda i:struct.unpack_from('<H',b,i)[0]
p=u(60)
sections=[p+24+h(p+20)+40*i for i in range(h(p+6))]
def pos(addr):
 for s in sections:
  d=addr-u(s+12)
  if 0<=d<max(u(s+8),u(s+16)):return u(s+20)+d
 raise Exception(addr)
base=pos(u(p+24+(112 if h(p+24)==523 else 96)+16))
def entries(at):
 return {u(i):base+(u(i+4)&0x7fffffff) for i in range(at+16,at+16+8*(h(at+12)+h(at+14)),8)}
def data(at):
 r=next(iter(entries(at).values()))
 start=pos(u(r))
 return b[start:start+u(r+4)]
res=entries(base)
frames={k:data(v) for k,v in entries(res[3]).items()}
group=data(next(iter(entries(res[14]).values())))
ico=Path('Doctor.ico').read_bytes()
sizes=[]
for i in range(9):
 idx=struct.unpack_from('<H',group,6+i*14+12)[0]
 size,offset=struct.unpack_from('<II',ico,6+i*16+8)
 assert frames[idx]==ico[offset:offset+size]
 w,h=struct.unpack_from('>II',frames[idx],16)
 assert w==h and w==(group[6+i*14] or 256)
 sizes.append(w)
assert sizes==[16,20,24,32,40,48,64,128,256]
print('RT_GROUP_ICON + RT_ICON verified:',sizes)

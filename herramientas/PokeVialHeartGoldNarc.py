"""Manipulación de NARC en memoria para el prototipo HeartGold; no modifica ROM."""
import struct

def _u32(data,pos):return struct.unpack_from('<I',data,pos)[0]
def unpack(narc):
 if len(narc)<32 or narc[:4]!=b'NARC' or _u32(narc,8)!=len(narc) or narc[16:20]!=b'BTAF':raise ValueError('NARC no válido')
 fat_size=_u32(narc,20);count=struct.unpack_from('<H',narc,24)[0]
 if fat_size!=12+count*8:raise ValueError('BTAF inesperado')
 fnt=16+fat_size
 if narc[fnt:fnt+4]!=b'BTNF':raise ValueError('Falta BTNF')
 image=fnt+_u32(narc,fnt+4)
 if narc[image:image+4]!=b'GMIF' or image+_u32(narc,image+4)!=len(narc):raise ValueError('GMIF inesperado')
 body=narc[image+8:];files=[]
 for i in range(count):
  lo,hi=struct.unpack_from('<II',narc,28+i*8)
  if lo>hi or hi>len(body):raise ValueError('Índice NARC fuera de límites')
  files.append(bytes(body[lo:hi]))
 return files,bytes(narc[fnt:image])

def replace(narc,replacements):
 files,fnt=unpack(narc)
 for i,b in replacements.items():
  if not 0<=i<len(files):raise ValueError('Índice NARC fuera de límites')
  files[i]=bytes(b)
 body=bytearray();entries=[]
 for f in files:
  lo=len(body);body+=f;entries.append((lo,len(body)))
  body+=b'\xff'*((-len(body))%4)
 fat=b'BTAF'+struct.pack('<IHH',12+8*len(files),len(files),0)+b''.join(struct.pack('<II',*e) for e in entries)
 image=b'GMIF'+struct.pack('<I',8+len(body))+body
 result=bytearray(narc[:16]+fat+fnt+image);struct.pack_into('<I',result,8,len(result))
 if unpack(result)[0]!=files:raise ValueError('Error al verificar NARC reconstruido')
 return bytes(result)

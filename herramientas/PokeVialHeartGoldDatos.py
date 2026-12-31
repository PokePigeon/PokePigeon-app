"""Construcción experimental, en memoria, de un registro PokeVial para HeartGold.
No modifica ni crea ROM ni partidas. La ruta de uso aún no está implementada.
"""
import struct

ITEM_LENGTH=34
USE_TYPE=3
KEY_POCKET=7

def _u32(data,pos):return struct.unpack_from('<I',data,pos)[0]

def _layout(narc):
 if len(narc)<32 or narc[:4]!=b'NARC' or _u32(narc,8)!=len(narc):raise ValueError('NARC no válido')
 if narc[16:20]!=b'BTAF':raise ValueError('Falta BTAF')
 fat_size=_u32(narc,20);count=struct.unpack_from('<H',narc,24)[0]
 if fat_size!=12+count*8:raise ValueError('BTAF inesperado')
 fnt=16+fat_size
 if narc[fnt:fnt+4]!=b'BTNF':raise ValueError('Falta BTNF')
 fnt_size=_u32(narc,fnt+4);image=fnt+fnt_size
 if narc[image:image+4]!=b'GMIF':raise ValueError('Falta GMIF')
 image_size=_u32(narc,image+4)
 if image+image_size!=len(narc):raise ValueError('Tamaño GMIF inesperado')
 return count,fnt,image

def add_independent_item(narc):
 count,fnt,image=_layout(narc);entries=[];payload=narc[image+8:]
 for i in range(count):
  start,end=struct.unpack_from('<II',narc,28+i*8)
  if start>end or end>len(payload) or end-start!=ITEM_LENGTH:raise ValueError('Registro de objeto inesperado')
  if payload[start+10] in (USE_TYPE,):raise ValueError('El tipo de uso elegido ya está en uso')
  entries.append((start,end))
 if count>=65535:raise ValueError('Demasiados registros')
 new=bytearray(ITEM_LENGTH)
 # naturalGiftType=0; prevent_toss=1; selectable=1; fieldPocket=7; battlePocket=0.
 struct.pack_into('<H',new,8,(1<<5)|(1<<6)|(KEY_POCKET<<7));new[10]=USE_TYPE
 aligned=(len(payload)+3)&~3;extra=bytes(aligned-len(payload))+new
 extra+=bytes((-len(extra))%4);new_entry=(aligned,aligned+len(new))
 fat=b'BTAF'+struct.pack('<IHH',12+8*(count+1),count+1,0)+b''.join(struct.pack('<II',*e) for e in entries+[new_entry])
 filenames=narc[fnt:image];body=payload+extra;image_block=b'GMIF'+struct.pack('<I',8+len(body))+body
 result=bytearray(narc[:16]+fat+filenames+image_block);struct.pack_into('<I',result,8,len(result))
 n,_,_=_layout(result)
 if n!=count+1:raise ValueError('No se pudo verificar el registro añadido')
 return bytes(result),count

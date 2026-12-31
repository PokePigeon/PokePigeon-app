"""Edición experimental en memoria de mensajes Gen 4 para PokeVial.
Formato contrastado con thenewpoketext de Universal Pokemon Randomizer ZX.
No modifica ni crea archivos de juego.
"""
import struct
ITEM_ID=113
NAME=(0x013a,0x0139,0x0135,0x012f,0x0140,0x0133,0x012b,0x0136,0xffff)
DESCRIPTION=tuple(0x1de if ch==' ' else 0x12b+ord(ch)-ord('A') for ch in 'CURA AL EQUIPO')+(0xffff,)

def _get(data,index):
 if len(data)<4:raise ValueError('Mensaje incompleto')
 count,seed=struct.unpack_from('<HH',data,0)
 if count!=537 or index>=count or 4+8*count>len(data):raise ValueError('Tabla de texto inesperada')
 key=(seed*0x2fd*(index+1))&0xffff;mask=key|(key<<16)
 pos,num=struct.unpack_from('<II',data,4+8*index);pos^=mask;num^=mask
 if pos<4+8*count or num>len(data)//2 or pos+num*2>len(data):raise ValueError('Puntero de texto inesperado')
 key=(0x91bd3*(index+1))&0xffff;out=[]
 for i in range(num):
  out.append(struct.unpack_from('<H',data,pos+i*2)[0]^key);key=(key+0x493d)&0xffff
 return tuple(out),mask

def replace_vial_message(data,description=False):
 old,mask=_get(data,ITEM_ID)
 expected=(0xffff,) if description else (0x1b9,0x1ac,0x1ba,0xffff)
 if old!=expected:raise ValueError('El texto candidato no está vacío o ya ha sido modificado')
 text=DESCRIPTION if description else NAME
 out=bytearray(data)
 if len(out)%2:out.append(0)
 pos=len(out);key=(0x91bd3*(ITEM_ID+1))&0xffff
 for char in text:out+=struct.pack('<H',char^key);key=(key+0x493d)&0xffff
 struct.pack_into('<II',out,4+8*ITEM_ID,pos^mask,len(text)^mask)
 if _get(out,ITEM_ID)[0]!=text:raise ValueError('No se pudo verificar el texto')
 return bytes(out)

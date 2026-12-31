"""Shiny salvaje para HeartGold español verificado. Basado en KiraPatch DS 1.1.1.
Copyright (c) 2026 eightmouse, licencia MIT en KiraPatchDS-MIT.txt.
"""
from dataclasses import replace
from pathlib import Path
import hashlib,math,struct,sys
from kirapatch_ds import diamond_wild as dw
from kirapatch_ds.rom_layout import RomImage,read_module_params,read_autoload_blocks,MAIN_RAM

SHA256='9e0f7a1a4a18d9015936678722ce081d08b6a5d882fd648e89b624307f8f9e19'
SHA1='29f9682b7f08f9ee94fe9fa74f2a6cb7c64b0505'

def move(address):
 if 0x02200000<=address<0x02300000:return address+0x20
 if 0x021d0000<=address<0x021e0000:return address+0x20
 if 0x02050000<=address<0x02100000:return address-8
 return address

def profile(clean):
 if hashlib.sha256(clean).hexdigest()!=SHA256:raise ValueError('Esta versión de HeartGold no se ha verificado')
 rom=RomImage(clean);ovbase=rom.u32(rom.u32(0x50)+32*2+4)
 if ovbase!=0x02245ba0:raise ValueError('La estructura del juego no coincide')
 entries=tuple(replace(e,start=move(e.start),end=move(e.end),redirects={move(k):v for k,v in e.redirects.items()},call_site=move(e.call_site) if e.call_site else None) for e in dw.HGSS_ENTRIES if e.name in ('wild','safari','bug_contest'))
 helpers={name:(move(start),move(end),{move(k):v for k,v in redirects.items()}) for name,(start,end,redirects) in dw.HGSS_HELPERS.items() if name!='egg_parent'}
 addresses={k:move(v) for k,v in dw.HGSS_ADDRESSES.items()}
 game=dw.Game('heartgold-es-pr','HeartGold ESP verificado',SHA1,mt_index=move(dw.HGSS_ADDRESSES[dw.MT_INDEX]),addresses=addresses,overlays={2:ovbase},entries=entries,helpers=helpers,categories={'wild':('wild','safari','bug_contest')})
 return game

def block(rom):
 arm=rom.arm9_code;params=read_module_params(arm);cursor=params.autoload_start-MAIN_RAM
 for item in read_autoload_blocks(arm):
  data=arm[cursor:cursor+item.size];cursor+=item.size
  if item.destination==dw.BLOCK_START:
   if len(data)!=item.size or len(data)<32:raise ValueError('El bloque shiny está incompleto')
   return data
 raise ValueError('No se encontró el bloque shiny')

def create(src,dst,percent):
 if not 1<=percent<=99:raise ValueError('Porcentaje fuera del rango 1–99')
 source=Path(src);target=Path(dst)
 if source.resolve()==target.resolve() or target.exists():raise ValueError('El destino debe ser un archivo nuevo')
 clean=source.read_bytes();game=profile(clean)
 dw.GAMES[SHA1]=game;dw.GAMES_BY_KEY[game.key]=game
 attempts=round(math.log1p(-percent/100.0)/math.log1p(-1.0/8192.0))
 dw.attempts_for_odds=lambda odds:attempts
 dw._signature=lambda odds,categories,game:struct.pack('<4sBBH24s',b'PRDS',1,percent,attempts,bytes.fromhex(SHA256)[:24])
 dw.HGSS_SAFARI_LOAD_SLOTS=move(dw.HGSS_SAFARI_LOAD_SLOTS);dw.HGSS_DIV=move(dw.HGSS_DIV)
 patched,hook=dw.patch_wild(clean,2,{'wild'})
 result=RomImage(patched);payload=block(result)
 if payload[:len(hook.payload)]!=hook.payload or payload[-32:-28]!=b'PRDS':raise ValueError('No se pudo verificar el código shiny')
 _,overlay=result.overlay_code(2);base=game.overlays[2]
 for entry in game.entries:
  at=entry.start+entry.hook_offset-base
  if overlay[at:at+4]!=dw.encode_thumb_bl(entry.start+entry.hook_offset,dw.BLOCK_START+hook.entry_offsets[entry.name]):raise ValueError('No se pudo verificar un encuentro')
 created=False
 try:
  with target.open('xb') as f:created=True;f.write(patched)
  if hashlib.sha256(target.read_bytes()).digest()!=hashlib.sha256(patched).digest():raise IOError('No coincide el archivo guardado')
 except:
  if created and target.exists():target.unlink()
  raise
 actual=100.0*(-math.expm1(attempts*math.log1p(-1.0/8192.0)))
 print('HEARTGOLD SHINY solicitado=%d aproximado=%.4f intentos=%d' % (percent,actual,attempts))

def verify(before,after):
 original=RomImage(Path(before).read_bytes());result=RomImage(Path(after).read_bytes())
 if bytes(original.data[0x0c:0x10])!=b'IPKS' or bytes(result.data[0x0c:0x10])!=b'IPKS':raise ValueError('La edición del resultado no coincide')
 if block(original)!=block(result):raise ValueError('El randomizador cambió el código shiny')
 for index in (2,24):
  if original.overlay_code(index)[1]!=result.overlay_code(index)[1]:raise ValueError('El randomizador cambió una rutina de encuentros')
 a,b=original.arm9_code,result.arm9_code
 for lo,hi in ((0x10000,0x21000),(0x27000,0x2a700),(0x50300,0x51000),(0x6c000,0x71000),(0x97400,0x97600),(0xf2900,0xf2b00)):
  if a[lo:hi]!=b[lo:hi]:raise ValueError('El randomizador cambió código necesario para shiny')
 print('HEARTGOLD SHINY verificado tras randomizar')

if __name__=='__main__':
 try:
  if len(sys.argv)==5 and sys.argv[1]=='create':create(sys.argv[2],sys.argv[3],int(sys.argv[4]))
  elif len(sys.argv)==4 and sys.argv[1]=='verify':verify(sys.argv[2],sys.argv[3])
  else:raise ValueError('Uso incorrecto del componente HeartGold')
 except Exception as e:
  print('ERROR:',str(e),file=sys.stderr);sys.exit(1)

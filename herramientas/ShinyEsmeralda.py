"""Aplica KiraPatch exclusivamente a salvajes en la edición de Esmeralda verificada.
KiraPatch: Copyright (c) 2026 eightmouse, licencia MIT en KiraPatch-MIT.txt.
"""
import hashlib
import math
import os
import sys
from dataclasses import replace
from pathlib import Path
import kira_gba as k

EXPECTED='916e12b7a9ddf2eeeca51135e00910f33430d2b60fa9dc668bd5c06be65e4b05'
CODE_REGIONS=((0x67b4c,0x68100),(0x6f5c8,0x6f5f0),(0xb4e7c,0xb50f0),(0xb5748,0xb57a0))

def apply(source, destination, percent):
 if not 1<=percent<=99:raise ValueError('Porcentaje fuera del rango 1–99')
 src=Path(source);dst=Path(destination)
 if src.resolve()==dst.resolve():raise ValueError('El archivo original y el resultado deben ser distintos')
 original=src.read_bytes();data=bytearray(dst.read_bytes())
 if hashlib.sha256(original).hexdigest()!=EXPECTED:raise ValueError('Esta versión de Esmeralda no se ha verificado')
 if len(data)!=len(original) or data[0xac:0xb0]!=b'BPES':raise ValueError('El resultado no es el Esmeralda esperado')
 for lo,hi in CODE_REGIONS:
  if data[lo:hi]!=original[lo:hi]:raise ValueError('La randomización cambió código necesario para shiny')
 spec=replace(k.ROM_SPECS_BY_CRC[0x1f1c08fb],name='Esmeralda español verificado')
 boxcall=k.find_create_box_mon_call_layout(data,k.shiny_check_site(spec).offset)[0]-4
 pid=k.find_pidloop_site(data,k.decode_thumb_bl_target(data,boxcall))
 wild=k.find_wild_sites_emerald(data,spec,pid.random_target)
 if (pid.random_target,wild.try_generate,wild.fishing,wild.enemy_party)!=(0x6f5c8,0xb4f60,0xb5038,0x02024744):raise ValueError('Las rutinas del juego difieren de la edición comprobada')
 attempts=round(math.log1p(-percent/100.0)/math.log1p(-1.0/8192.0))
 plan=replace(k.build_odds_plan(2,'auto'),reroll_attempts=attempts)
 changes=k.patch_wild(data,spec,plan,pid)
 temporary=dst.with_name(dst.name+'.shiny-tmp')
 created=False
 try:
  with temporary.open('xb') as f:
   created=True
   f.write(data)
  if hashlib.sha256(temporary.read_bytes()).digest()!=hashlib.sha256(data).digest():raise IOError('No coincide el archivo guardado')
  os.replace(temporary,dst)
  created=False
 finally:
  if created and temporary.exists():temporary.unlink()
 actual=100.0*(-math.expm1(attempts*math.log1p(-1.0/8192.0)))
 print('ESMERALDA SHINY solicitado=%d aproximado=%.4f intentos=%d' % (percent,actual,attempts))
 print('\n'.join(changes))

if __name__=='__main__':
 try:
  if len(sys.argv)!=4:raise ValueError('Uso: ShinyEsmeralda origen resultado porcentaje')
  apply(sys.argv[1],sys.argv[2],int(sys.argv[3]))
 except Exception as e:
  print('ERROR:',str(e),file=sys.stderr)
  sys.exit(1)

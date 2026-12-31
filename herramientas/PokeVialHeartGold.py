"""PokeVial experimental para HeartGold español y randomizados compatibles.
Genera exclusivamente una ROM nueva; no modifica originales ni guardados.
No modifica los originales; el usuario debe probar interfaz y persistencia.
"""
from pathlib import Path
import hashlib,struct,sys
from kirapatch_ds.rom_layout import RomImage,read_autoload_blocks
from kirapatch_ds.patcher import ThumbPatchBuilder,encode_thumb_bl
from PokeVialHeartGoldDatos import add_independent_item
from PokeVialHeartGoldTexto import replace_vial_message
from PokeVialHeartGoldNarc import unpack,replace
import PokeVialHeartGoldPrototipo as proto

BASE=0x023cc000;FIELD=BASE;MENU=BASE+0x100;DELIVER=BASE+0x200
SIGNATURES={
 0x3e3f4:'78b581b0051ce8680e1c3af0c9f914490b223af019f94321',
 0x50644:'80697047c0687047',0x505b8:'004b1847e9de030208b5edf7dffc0028',
 0x748fc:'014b02211847c046c972020208b5b5f7',0x78390:'f0b583b0071c0d1c141c1e1cfff7ccff',
 0x784a8:'08b5fff7adff002801d0012008bd0020',0x78794:'014b03211847c046c972020210b52421',
 0x90c14:'f0b583b00090e3f70dfd00270190002830dd7f260098391ce3f706fdac210022',
 0x64b4c:'f8b5061c3068ebf777fd051c3068ebf7',0x65148:'38b5051c0b201821b5f79cfc041c0020',
}

def delivery():
 t=ThumbPatchBuilder();t.emit_halfword(0xb530);t.emit_bl(0x02078794);t.emit_halfword(0x1c04)
 t.emit_halfword(0x2171);t.emit_halfword(0x2201);t.emit_halfword(0x230b);t.emit_bl(0x020784a8)
 t.emit_halfword(0x2800);t.emit_b_cond('ne','done')
 t.emit_halfword(0x1c20);t.emit_halfword(0x2171);t.emit_halfword(0x2201);t.emit_halfword(0x230b);t.emit_bl(0x02078390)
 t.label('done');t.emit_halfword(0x1c20);t.emit_halfword(0xbd30)
 return t.build(DELIVER)

def create(src,dst):
 src=Path(src);dst=Path(dst)
 if src.resolve()==dst.resolve() or dst.exists():raise ValueError('Destino debe ser nuevo y distinto')
 raw=src.read_bytes()
 if len(raw)>0x8000000 or len(raw)<0x100000 or raw[12:16]!=b'IPKS':raise ValueError('Solo se admite HeartGold español compatible')
 r=RomImage(raw);arm=r.arm9_code
 for offset,expected in SIGNATURES.items():
  if arm[offset:offset+len(bytes.fromhex(expected))]!=bytes.fromhex(expected):raise ValueError('La ROM difiere en una rutina necesaria; no se ha modificado')
 if len(r.data)<0x8000000:r.data.extend(b'\xff'*(0x8000000-len(r.data)))
 if struct.unpack_from('<4H',arm,0x10017c+113*8)!=(0,793,794,0):raise ValueError('Objeto ocupado')
 if struct.unpack_from('<3I',arm,0xfe24c+3*12)!=(0,0,0x02064bed):raise ValueError('Tipo de uso ocupado')
 if arm[0x90c14:0x90c1a]!=bytes.fromhex('f0b583b00090'):raise ValueError('Curación no coincide')
 if arm[0x3e3fe:0x3e402]!=encode_thumb_bl(0x0203e3fe,0x02078794):raise ValueError('Entrega no coincide')
 p,idx=add_independent_item(r.file_data(146));messages=r.file_data(156);allmsgs,_=unpack(messages)
 m=replace(messages,{i:replace_vial_message(allmsgs[i],i==221) for i in (221,222,223,224)})
 proto.FIELD_ORIGIN=FIELD;proto.MENU_ORIGIN=MENU
 codes=[(0,proto.field_callback()),(0x100,proto.menu_callback()),(0x200,delivery())]
 blob=bytearray(0x300)
 for off,code in codes:
  if len(code)>0x100:raise ValueError('Rutina demasiado grande')
  blob[off:off+len(code)]=code
 r.add_arm9_autoload(BASE,bytes(blob))
 armstart=r.u32(0x20)
 struct.pack_into('<H',r.data,armstart+0x10017c+113*8,idx)
 struct.pack_into('<3I',r.data,armstart+0xfe24c+3*12,MENU|1,FIELD|1,0)
 r.data[armstart+0x3e3fe:armstart+0x3e402]=encode_thumb_bl(0x0203e3fe,DELIVER)
 for fileid,data in ((146,p),(156,m)):
  start=r._append(data);fat=r.u32(0x48)+8*fileid;r.set_u32(fat,start);r.set_u32(fat+4,start+len(data))
 result=r.finalize();check=RomImage(result)
 if check.file_data(146)!=p or check.file_data(156)!=m:raise ValueError('NARC no coincide')
 if not any(x.destination==BASE and x.size==len(blob) for x in read_autoload_blocks(check.arm9_code)):raise ValueError('Autoload no coincide')
 with dst.open('xb') as f:f.write(result)
 print('POKEVIAL HEARTGOLD preparado; SHA256',hashlib.sha256(result).hexdigest())
if __name__=='__main__':
 try:
  if len(sys.argv)!=3:raise ValueError('Uso incorrecto del componente PokeVial')
  create(*sys.argv[1:])
 except Exception as exc:
  print('ERROR:',str(exc),file=sys.stderr);sys.exit(1)

"""Prototipos aislados para PokeVial de HeartGold español.
No se instalan ni insertan en ROM. Faltan entrega, nombre e integración visual.
Las direcciones de destino de prueba NO se han verificado como memoria libre.
"""
from kirapatch_ds.patcher import encode_thumb_bl

FIELD_ORIGIN=0x023b0000
MENU_ORIGIN=0x023b0100
SAVE_PARTY=0x020748fc
HEAL_PARTY=0x02090c14
TASK_FIELD=0x02050644
TASK_ENV=0x02050648
LOAD_FIELD=0x020505b8

def _bl(code,origin,target):code.extend(encode_thumb_bl(origin+len(code),target))

def field_callback():
 code=bytearray.fromhex('10b50068c068') # push; campo; FieldSystem.saveData
 _bl(code,FIELD_ORIGIN,SAVE_PARTY);_bl(code,FIELD_ORIGIN,HEAL_PARTY)
 code+=bytes.fromhex('002010bd') # return FALSE
 return bytes(code)

def menu_callback():
 code=bytearray.fromhex('30b50468201c') # push r4,r5,lr; r4=data->taskManager; r0=r4
 _bl(code,MENU_ORIGIN,TASK_FIELD)
 code+=bytes.fromhex('051ce868') # r5=FieldSystem; r0=FieldSystem.saveData
 _bl(code,MENU_ORIGIN,SAVE_PARTY);_bl(code,MENU_ORIGIN,HEAL_PARTY)
 code+=bytes.fromhex('281c') # r0=FieldSystem
 _bl(code,MENU_ORIGIN,LOAD_FIELD)
 code+=bytes.fromhex('201c') # r0=taskManager
 _bl(code,MENU_ORIGIN,TASK_ENV)
 code+=bytes.fromhex('0f21c18430bd') # env->state = START_MENU_STATE_RETURN; pop
 return bytes(code)

if __name__=='__main__':
 print('Prototipos aislados; no instalados en juego.')
 print('campo:',field_callback().hex())
 print('mochila:',menu_callback().hex())

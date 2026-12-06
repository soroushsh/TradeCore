"""Independent Python producer for new retention companion encodings; synthetic facts only.
This does not call C#, admit finance, or change any existing TCWE/PDR grammar.
"""
from pathlib import Path
import base64, hashlib, json, struct, uuid, datetime

def guid(n): return uuid.UUID(int=0).bytes_le if not n else uuid.UUID(f'12345678-9abc-4def-8123-{n:012x}').bytes_le
def i32(n): return struct.pack('<i', n)
def i64(n): return struct.pack('<q', n)
def blob(b): return struct.pack('<I', len(b))+b
def text(s): return blob(s.encode('utf-8', 'strict'))
def integer_raw(n):
 size=max(1,(n.bit_length()+8)//8)
 while True:
  try: b=n.to_bytes(size,'little',signed=True);break
  except OverflowError:size+=1
 while len(b)>1 and ((b[-1]==0 and b[-2]<128) or (b[-1]==255 and b[-2]>=128)):b=b[:-1]
 return b
def integer(n):return blob(integer_raw(n))
def nullable(b):return b'\0' if b is None else b'\1'+b
def seq(values):return struct.pack('<I',len(values))+b''.join(values)
def vector(v):return b''.join(integer(x) for x in v)
origin=(datetime.datetime(2026,11,30)-datetime.datetime(1,1,1)).days*864000000000
deadline=origin+25*600000000
identity=b''.join(guid(n) for n in range(1,10))+i32(1)+i32(1)+nullable(None)
epoch=guid(13)+guid(14)+i32(2)+text('A'*64)
policy=i32(30)+nullable(i64(deadline))+nullable(None)
receipt=identity+guid(10)+guid(11)+guid(12)+i32(7)+i64(origin)+i64(deadline)+policy
order=receipt+epoch+guid(15)+guid(16)+integer(10)
zero=(0,0,0,0);grant=(11,7,3,5)
state=(b'TCLS1\0'+order+integer(3)+guid(17)+receipt+i64(deadline+1)+b'\1'+i32(1)+seq([])+seq([])+seq([])+nullable(None)+i32(0)+b'\0\0'+vector(zero)+vector(zero)+seq([])+seq([])+seq([]))
# Original PDR-S1 uses its existing signed-Int64 lengths/counts and fixed numbers.
def pdr_text(s):b=s.encode('utf-8','strict');return i64(len(b))+b
def pdr_integer(n):b=integer_raw(n);return i64(len(b))+b
def pdr_vector(v):return b''.join(pdr_integer(n) for n in v)
pdr=(i64(1)+b''.join(guid(n) for n in [1,2,3,4,5,6,7,8,9,0,10,11,12,15,16,13,14])+i64(1)+i64(1)+i64(2)+pdr_text('A'*64)+i64(0)+i64(7)+i64(origin)+i64(deadline)+i64(30)+i64(1)+i64(deadline)+i64(0)+i64(0)+pdr_integer(10)+i64(1)+guid(21)+i64(1)+i64(deadline+1)+i64(0)+i64(16384)+i64(1))
pdr+=(pdr_text('α\0e\u0301')+guid(15)+guid(16)+guid(0)+pdr_text('bucket')+i64(0)+i64(1)+pdr_vector(grant)+i64(1)+i64(deadline)+i64(0)+i64(0)+i64(1)+pdr_text('h')+pdr_text('')+i64(1)+i64(4)+bytes([0,255,1,0]))
command_prefix=b'TLCMD1\0'+guid(18)+guid(19)+guid(20)+order+integer(3)+guid(17)+i64(deadline+2)+b'\0'*5
command=command_prefix+nullable(text('offline-fixture')+nullable(order+blob(pdr))+nullable(None)+nullable(None))
missing_command=command_prefix+nullable(text('offline-fixture')+nullable(None)+nullable(None)+nullable(None))
admission_request=guid(10)+identity+epoch+integer(0)+guid(0)+i32(1)+vector(grant)
admission_next=identity+epoch+integer(1)+guid(10)+vector(grant)+vector(grant)+vector(zero)+vector(zero)
admission=b'TADM1\0'+admission_request+admission_next
work=b'TWRK1\0'+b''.join(i64(n) for n in range(1,11))
result_bytes=b'TRR1\0'+guid(18)+i32(1)+integer(3)+guid(17)+i64(1)+guid(21)+vector(grant)+work
def authority(account_version,account_head,lifecycle_version,lifecycle_head):
 return integer(1)+integer(2)+guid(22)+guid(28)+integer(account_version)+guid(account_head)+integer(3)+integer(lifecycle_version)+guid(lifecycle_head)+integer(4)+guid(23)+integer(1)+guid(10)+i64(1)+guid(21)
def member(role):
 digest=bytearray(hashlib.sha256(b'TradeCore.RetainMember.v1\0'+uuid.UUID(bytes_le=guid(18)).bytes+role.encode('utf-8')).digest()[:16])
 digest[6]=(digest[6]&15)|128;digest[8]=(digest[8]&63)|128
 return uuid.UUID(bytes=bytes(digest)).bytes_le
member_specs=[(1,guid(18),0),(2,member('event'),0)]+[(3,member('event'),n) for n in range(1,5)]+[(4,guid(18),0),(5,member('observation'),0),(6,guid(18),0),(7,member('audit'),0),(8,member('outbox'),0),(9,guid(18),0)]
write_set=b'TRW1\0'+guid(1)+guid(2)+guid(3)+guid(18)+blob(b'TCWE\0\1')+blob(command)+blob(state)+blob(state)+authority(2,17,3,17)+authority(3,18,4,18)+seq([i32(k)+g+i32(o) for k,g,o in member_specs])+work
values={'writeSet':write_set,'result':result_bytes,'state':state,'command':command,'missingFactsCommand':missing_command,'admission':admission,'originalPdrS1':pdr,'work':work}
result={'grammar':'retention-companions-v1','producer':'independent-python-struct-uuid-v1','facts':{'receivedUtcTicks':origin,'deadlineUtcTicks':deadline,'profileHash':'A'*64,'profileVersion':2,'integerBits':16384,'grant':[str(n) for n in grant]},'vectors':{k:{'base64':base64.b64encode(v).decode(),'length':len(v),'sha256':hashlib.sha256(v).hexdigest().upper()} for k,v in values.items()}}
p=Path(__file__).resolve().parents[1]/'tests/TradeCore.UnitTests/Fixtures/retention-companions-v1.json';p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(result,ensure_ascii=True,indent=2)+'\n',encoding='utf-8')
print('Produced independent retention companion vectors:', ', '.join(f'{k}={len(v)}' for k,v in values.items()))

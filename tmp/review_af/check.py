from pathlib import Path
from zipfile import ZipFile
from lxml import etree
from collections import Counter
import re,hashlib
NS={'w':'http://schemas.openxmlformats.org/wordprocessingml/2006/main'}
for lang in ['AR','EN']:
 p=Path.home()/'Downloads'/f'SmartFoundation_Handover_{lang}_v1.1.0_Appendices_A_F.docx'
 with ZipFile(p) as z:
  print(lang,'SHA256',hashlib.sha256(p.read_bytes()).hexdigest())
  for n in z.namelist():
   if n.startswith('word/') and n.endswith('.xml') and any(x in n for x in ['header','footer','document.xml']):
    root=etree.fromstring(z.read(n));t=' '.join(root.xpath('//w:t/text()',namespaces=NS))
    print(n,'v1.1',[(t[max(0,m.start()-50):m.end()+50]) for m in re.finditer(r'1\.1\.0',t)])
    if 'footer' in n:print('FOOTER',t)
    if 'document.xml' in n:print('HASHES',re.findall(r'\b[0-9A-F]{64}\b',t))
  before=Path('output/final_annexes_a_f')/p.name
  with ZipFile(before) as bz:
   aa=Counter(hashlib.sha256(z.read(n)).hexdigest() for n in z.namelist() if n.startswith('word/media/'))
   bb=Counter(hashlib.sha256(bz.read(n)).hexdigest() for n in bz.namelist() if n.startswith('word/media/'))
   print('MEDIA IDENTICAL',aa==bb)

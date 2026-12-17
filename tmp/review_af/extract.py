from pathlib import Path
from docx import Document
from docx.oxml.ns import qn
from docx.text.paragraph import Paragraph
from docx.table import Table
from difflib import unified_diff
from zipfile import ZipFile
import hashlib
for lang in ['AR','EN']:
 f=Path.home()/'Downloads'/f'SmartFoundation_Handover_{lang}_v1.1.0_Appendices_A_F.docx'
 def extract(f):
  d=Document(f);out=[]
  for i,e in enumerate(d.element.body):
   if e.tag==qn('w:p'):
    p=Paragraph(e,d._body)
    if p.text.strip():out.append(f'P{i} [{p.style.name}] '+p.text)
   elif e.tag==qn('w:tbl'):
    out.append('TABLE '+str(i))
    for row in Table(e,d._body).rows:out.append(' | '.join(c.text for c in row.cells))
  return out
 new=extract(f);old=extract(Path('output/final_annexes_a_f')/f.name)
 Path(f'tmp/review_af/{lang}.txt').write_text('\n'.join(new),encoding='utf8')
 # Drop indices so additions do not cause noisy diffs.
 import re
 clean=lambda a:[re.sub(r'^P\d+ ', '',x) for x in a]
 diff='\n'.join(unified_diff(clean(old),clean(new),fromfile='Previous',tofile='User modified',n=2))
 Path(f'tmp/review_af/{lang}_diff.txt').write_text(diff,encoding='utf8');print(lang,diff)
 with ZipFile(f) as z:
  print('TRACKED',sum(z.read(n).count(b'<w:ins ') + z.read(n).count(b'<w:del ') for n in z.namelist() if n.startswith('word/') and n.endswith('.xml')))
  print('MEDIA',len([n for n in z.namelist() if n.startswith('word/media/')]))

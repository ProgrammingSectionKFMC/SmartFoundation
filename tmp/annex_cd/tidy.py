from pathlib import Path
from docx import Document
for f in Path('output/final_annexes_a_d').glob('*.docx'):
 d=Document(f)
 for p in d.paragraphs:
  if 'Original report SHA-256' in p.text:
   prefix='Original report SHA-256';v=p.text.replace(prefix,'').strip();p.runs[0].text=prefix+': '+v
   for r in p.runs[1:]:r.text=''
  if 'outputPresentation' in p.text:
   for r in p.runs:r.text=r.text.replace('outputPresentation','output — Presentation')
  if 'الديناميكيDynamic' in p.text:
   for r in p.runs:r.text=r.text.replace('الديناميكيDynamic','الديناميكي — Dynamic')
 d.save(f)

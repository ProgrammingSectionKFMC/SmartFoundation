from pathlib import Path
from docx import Document
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.enum.text import WD_ALIGN_PARAGRAPH
for f in Path('output/final_annexes_a_f').glob('*AR*.docx'):
 d=Document(f);active=False
 def fix(p):
  if any('\u0600'<=ch<='\u06ff' for ch in p.text):
   pr=p._p.get_or_add_pPr()
   for b in pr.findall(qn('w:bidi')):pr.remove(b)
   b=OxmlElement('w:bidi');b.set(qn('w:val'),'1');pr.append(b);p.alignment=WD_ALIGN_PARAGRAPH.RIGHT
 for e in d.element.body:
  if e.tag==qn('w:p'):
   from docx.text.paragraph import Paragraph
   p=Paragraph(e,d._body)
   if p.text.startswith('الملحق هـ'):active=True
   if active:fix(p)
  elif active and e.tag==qn('w:tbl'):
   from docx.table import Table
   for row in Table(e,d._body).rows:
    for c in row.cells:
     for p in c.paragraphs:fix(p)
 d.save(f)

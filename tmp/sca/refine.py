from pathlib import Path
from docx import Document
from docx.shared import Inches
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
for f in Path('output/final_annex_b').glob('*.docx'):
 d=Document(f);ar='_AR_' in f.name
 started=False
 for p in d.paragraphs:
  if p.text.startswith(('الملحق ب','Appendix B')):started=True
  if started and p.text in ['فهرس الأدلة الرئيسية','Evidence inventory']:p.paragraph_format.page_break_before=True
 # Only tables added after Appendix B; original tables are preserved.
 active=False
 for elem in d.element.body:
  if elem.tag==qn('w:p') and ('الملحق ب' in ''.join(elem.itertext()) or 'Appendix B' in ''.join(elem.itertext())):active=True
  if not active or elem.tag!=qn('w:tbl'):continue
  from docx.table import Table
  t=Table(elem,d._body)
  if len(t.columns)==3:
   widths=[1.7,1.3,3.2]
   for col,w in zip(t.columns,widths):col.width=Inches(w)
   for row in t.rows:
    for c,w in zip(row.cells,widths):c.width=Inches(w)
   row=t.rows[0];pr=row._tr.get_or_add_trPr();pr.append(OxmlElement('w:tblHeader'))
  for row in t.rows:
   for cell in row.cells:
    for p in cell.paragraphs:
     if p.text and p.text.isascii():
      bidi=OxmlElement('w:bidi');bidi.set(qn('w:val'),'0');p._p.get_or_add_pPr().append(bidi)
      for run in p.runs:
       rp=run._r.get_or_add_rPr();rtl=OxmlElement('w:rtl');rtl.set(qn('w:val'),'0');rp.append(rtl)
       lang=OxmlElement('w:lang');lang.set(qn('w:val'),'en-US');lang.set(qn('w:bidi'),'en-US');rp.append(lang)
 d.save(f)

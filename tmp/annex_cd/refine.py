from pathlib import Path
from docx import Document
from docx.shared import Inches
from docx.oxml.ns import qn
for f in Path('output/final_annexes_a_d').glob('*.docx'):
 d=Document(f);active=False
 for p in d.paragraphs:
  if p.text.startswith(('الملحق ج','Appendix C')):active=True
  if not active:continue
  text=p.text.replace('SmartFoundationSecurity','SmartFoundation — Security').replace('AssessmentDynamic','Assessment — Dynamic')
  if text!=p.text:
   p.runs[0].text=text
   for r in p.runs[1:]:r.text=''
  if p.text in ['SHA-256:','SmartFoundation_NPM_CycloneDX_SBOM.json','SmartFoundation_NuGet_Inventory.json'] or p.text.startswith(('npm inventory:','NuGet inventory:','الملف الأول','الملف الثاني')):p.paragraph_format.keep_with_next=True
 active=False
 for el in d.element.body:
  if el.tag==qn('w:p') and any(s in ''.join(el.itertext()) for s in ['الملحق ج','Appendix C']):active=True
  if active and el.tag==qn('w:tbl'):
   from docx.table import Table
   t=Table(el,d._body)
   if len(t.columns)==3:
    for col,w in zip(t.columns,[1.,3.1,2.1]):col.width=Inches(w)
    for row in t.rows:
     for cell,w in zip(row.cells,[1.,3.1,2.1]):cell.width=Inches(w)
 d.save(f)

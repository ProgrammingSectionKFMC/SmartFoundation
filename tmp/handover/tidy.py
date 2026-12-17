from pathlib import Path
from docx import Document
p=Path('output/final_annex_a/SmartFoundation_Handover_EN_v1.1.0_Appendix_A.docx')
d=Document(p)
for x in d.paragraphs:
 if x.text.startswith('0Source-file'):x.runs[0].text='Source-file hash differences: 0. Source files compared: 1,126. New issues: 0. Open security issues: 0.'
# Join line wraps from PDF into natural paragraphs.
pairs=[("Individual digests are not reproduced",False),('source file is defect-free.',False),('displayed records.',False),('and an updated SHA-256',False)]
for x in list(d.paragraphs)[330:]:
 if any(x.text.startswith(k) for k,_ in pairs):
  prev=x._p.getprevious()
  from docx.text.paragraph import Paragraph
  pp=Paragraph(prev,x._parent);pp.add_run(' '+x.text);x._p.getparent().remove(x._p)
d.save(p)

from pypdf import PdfReader
from pathlib import Path
for p in Path('tmp/handover').glob('*.pdf'):
 r=PdfReader(p);print(p.name,len(r.pages))
 for i,page in enumerate(r.pages):
  text=page.extract_text() or ''
  if 'Appendix A' in text or 'الملحق أ' in text or i>len(r.pages)-8: print(i+1,text[:110].replace('\n',' '))

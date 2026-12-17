from pathlib import Path
from pypdf import PdfReader
for p in Path('tmp/annex_cd').glob('*.pdf'):
 r=PdfReader(p);print(p.name,len(r.pages))
 for i,x in enumerate(r.pages):
  t=x.extract_text()
  if any(s in t for s in ['الملحق ج','الملحق د','Appendix C','Appendix D']):print(i+1,t[80:190].replace('\n',' '))

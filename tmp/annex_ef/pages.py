from pathlib import Path
from pypdf import PdfReader
for p in Path('tmp/annex_ef').glob('*.pdf'):
 r=PdfReader(p);print(p.name,len(r.pages))
 for i,x in enumerate(r.pages):
  t=x.extract_text()
  if any(s in t for s in ['الملحق هـ','الملحق و','Appendix E','Appendix F']):print('START',i+1,t[80:200].replace('\n',' '))

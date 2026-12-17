from pypdf import PdfReader
from pathlib import Path
for p in Path('tmp/handover').glob('*Appendix_A.pdf'):
 r=PdfReader(p);print(p.name,len(r.pages))
 for i in range(len(r.pages)-9,len(r.pages)):
  t=r.pages[i].extract_text();print(i+1,t[90:170].replace('\n',' '))

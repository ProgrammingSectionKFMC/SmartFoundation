from pypdf import PdfReader
from pathlib import Path
for lang in ['AR','EN']:
 r=PdfReader(Path.home()/'Downloads'/f'SmartFoundation_SCA_Final_{lang}.pdf')
 print(lang,len(r.pages))
 for i,p in enumerate(r.pages):
  print('PAGE',i+1,p.extract_text())
  print('IMAGE COUNT',len(p.images))

from pypdf import PdfReader
from pathlib import Path
for lang in ['AR','EN']:
 p=Path.home()/'Downloads'/f'SmartFoundation_SAST_Evidence_Annex_{lang}_20261114_Portrait.pdf'
 r=PdfReader(p)
 print(lang,len(r.pages))
 for i,x in enumerate(r.pages):
  print('PAGE',i+1,x.extract_text());print('IMAGES',[(z.name,len(z.data)) for z in x.images])

from pathlib import Path
from pypdf import PdfReader
for base in ['01_Manual_Security_Verification','02_OWASP_ASVS_5_Alignment']:
 for lang in ['AR','EN']:
  p=Path.home()/'Downloads'/f'{base}_{lang}.pdf';r=PdfReader(p);print(p.name,len(r.pages))
  for i,x in enumerate(r.pages):print('PAGE',i+1,x.extract_text());print('IMAGES',len(x.images))

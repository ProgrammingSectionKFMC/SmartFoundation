from pathlib import Path
from pypdf import PdfReader
for p in Path('tmp/sca').glob('*.pdf'):
 r=PdfReader(p);print(p.name,len(r.pages))
 for i,x in enumerate(r.pages):
  t=x.extract_text()
  if 'Appendix B' in t or 'الملحق ب' in t: print('APPENDIX START',i+1)

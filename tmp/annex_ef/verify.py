from pathlib import Path
from pypdf import PdfReader
from PIL import Image
from docx import Document
for lang in ['AR','EN']:
 r=PdfReader(Path.home()/'Downloads'/f'01_Manual_Security_Verification_{lang}.pdf');n=0
 for name,ref in r.pages[0]['/Resources']['/XObject'].items():
  obj=ref.get_object();f=Path('tmp/annex_ef/assets')/(str(name)[1:]+'.png')
  if f.exists():assert Image.open(f).convert('RGB').tobytes()==obj.get_data();n+=1
 assert n==7
 src=Document(f'output/final_annexes_a_d/SmartFoundation_Handover_{lang}_v1.1.0_Appendices_A_D.docx');out=Document(f'output/final_annexes_a_f/SmartFoundation_Handover_{lang}_v1.1.0_Appendices_A_F.docx')
 assert all(a.xml==b.xml for a,b in zip(list(src.element.body)[:-1],list(out.element.body)))
 print(lang,'7 screenshots pixel-identical; all previous body elements unchanged')

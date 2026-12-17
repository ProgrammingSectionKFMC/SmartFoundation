from pathlib import Path
from docx import Document
from pypdf import PdfReader
root=Path(r'C:\Delivery\Documentation\وثيقة التسليم الفني والتشغيلي للمنصة الموحدة للإدارة الهندسية بالقوات البرية - الإصدار 1.0.0')
for f in root.glob('*1.1.0.docx'):
 d=Document(f)
 print('\nFILE',f.name,'paragraphs',len(d.paragraphs),'sections',len(d.sections))
 for p in d.paragraphs[-55:]:
  print(p.style.name,repr(p.text), [(r.font.name,r.font.size.pt if r.font.size else None) for r in p.runs[:2]])
 print('STYLES',[(s.name,s.font.name,s.font.size.pt if s.font.size else None) for s in d.styles if s.name in ['Normal','Heading 1','Heading 2','Caption']])
 print('SECTION',[(s.page_width.inches,s.page_height.inches,s.left_margin.inches,s.right_margin.inches) for s in d.sections])
p=PdfReader(r'C:\Users\samia\Downloads\SmartFoundation_Final_SAST_Delivery_Evidence_20261114\SmartFoundation_Final_SAST_Evidence_20261114.pdf')
for i,page in enumerate(p.pages):
 print('PDF PAGE',i+1,page.extract_text())


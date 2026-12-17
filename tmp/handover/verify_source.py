from pathlib import Path
from docx import Document
root=Path(r'C:\Delivery\Documentation\وثيقة التسليم الفني والتشغيلي للمنصة الموحدة للإدارة الهندسية بالقوات البرية - الإصدار 1.0.0')
for x in root.glob('*1.1.0.docx'):
 d=Document(x);print(x.name,len(d.paragraphs),d.paragraphs[-1].text)
for x in Path('output/final_annex_a').glob('*.docx'):
 d=Document(x);print(x.name,len(d.paragraphs),d.paragraphs[10].text)

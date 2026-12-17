from pathlib import Path
from docx import Document
p=Path('output/final_annexes_a_f/SmartFoundation_Handover_AR_v1.1.0_Appendices_A_F.docx');d=Document(p)
for x in d.paragraphs:
 if x.text=='2. حدود المواءمة':x.paragraph_format.page_break_before=False
d.save(p)

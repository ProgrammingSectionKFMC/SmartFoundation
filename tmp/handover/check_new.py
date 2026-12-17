from docx import Document
from pathlib import Path
for p in Path('output/final_annex_a').glob('*EN*.docx'):
 d=Document(p)
 for x in d.paragraphs[330:]: print(repr(x.text))

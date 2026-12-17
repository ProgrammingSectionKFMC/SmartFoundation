from pathlib import Path
from copy import deepcopy
import re
from lxml import html
from docx import Document
from docx.shared import Inches,Pt
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.enum.text import WD_ALIGN_PARAGRAPH

def txt(e):return ' '.join(''.join(e.itertext()).split())
for lang in ['AR','EN']:
 ar=lang=='AR';src=Path('output/final_annex_b')/f'SmartFoundation_Handover_{lang}_v1.1.0_Appendices_A_B.docx';d=Document(src)
 templates={s:next(p for p in reversed(d.paragraphs) if p.style.name==s and p.text.strip()) for s in ['Normal','Heading 1','Heading 2']}
 def para(text,sty='Normal',page=False,bold=False,target=None):
  p=d.add_paragraph(style=sty) if target is None else target;t=templates[sty]
  if t._p.pPr is not None:p._p.insert(0,deepcopy(t._p.pPr))
  if page:p.paragraph_format.page_break_before=True
  if text.isascii():
   b=OxmlElement('w:bidi');b.set(qn('w:val'),'0');p._p.get_or_add_pPr().append(b);p.alignment=WD_ALIGN_PARAGRAPH.LEFT
  for segment in re.split(r'([A-Za-z0-9@_/\\.:*%+=()\-]+(?: [A-Za-z0-9@_/\\.:*%+=()\-]+)*)',text):
   if not segment:continue
   r=p.add_run(segment)
   if t.runs and t.runs[0]._r.rPr is not None:r._r.insert(0,deepcopy(t.runs[0]._r.rPr))
   if segment.isascii():
    rp=r._r.get_or_add_rPr();rtl=OxmlElement('w:rtl');rtl.set(qn('w:val'),'0');rp.append(rtl)
    lg=OxmlElement('w:lang');lg.set(qn('w:val'),'en-US');lg.set(qn('w:bidi'),'en-US');rp.append(lg)
   if bold:r.bold=True
  if re.fullmatch('[0-9A-F]{64}',text):
   for r in p.runs:r.font.size=Pt(10)
   p.paragraph_format.keep_with_next=False
  return p
 def table(rows,widths,header=True):
  t=d.add_table(rows=0,cols=len(widths));t.autofit=False
  for c,w in zip(t.columns,widths):c.width=Inches(w)
  if ar:t._tbl.tblPr.append(OxmlElement('w:bidiVisual'))
  borders=OxmlElement('w:tblBorders')
  for edge in ['top','left','bottom','right','insideH','insideV']:
   x=OxmlElement('w:'+edge);x.set(qn('w:val'),'single');x.set(qn('w:sz'),'4');x.set(qn('w:color'),'D9D9D9');borders.append(x)
  t._tbl.tblPr.append(borders)
  for i,row in enumerate(rows):
   cells=t.add_row().cells;pr=t.rows[-1]._tr.get_or_add_trPr();pr.append(OxmlElement('w:cantSplit'))
   if header and i==0:pr.append(OxmlElement('w:tblHeader'))
   for c,w,value in zip(cells,widths,row):
    c.width=Inches(w);p=para(value,target=c.paragraphs[0],bold=header and i==0);p.paragraph_format.space_before=Pt(4);p.paragraph_format.space_after=Pt(4)
    if header and i==0:
     sh=OxmlElement('w:shd');sh.set(qn('w:fill'),'EDEFF2');c._tc.get_or_add_tcPr().append(sh)
  p=d.add_paragraph();p.paragraph_format.space_after=Pt(3);p.paragraph_format.space_before=Pt(0)
 lines=Path(f'tmp/annex_cd/sbom_{lang.lower()}.txt').read_text(encoding='utf-8-sig').strip().splitlines();i=0
 while i<len(lines):
  s=lines[i]
  if '|' in s:
   rows=[]
   while i<len(lines) and '|' in lines[i]:rows.append(lines[i].split('|'));i+=1
   table(rows,[.7,3.4,2.1]);continue
  if s.startswith('##'):para(s[2:],'Heading 2')
  elif s.startswith('#'):para(s[1:],'Heading 1',True)
  elif s.startswith('**'):para(s[2:],bold=True)
  else:para(s)
  i+=1
 suffix='' if ar else '_EN';h=html.fromstring((Path.home()/'Downloads'/f'SmartFoundation_DAST_20261115_Professional{suffix}.html').read_bytes())
 para('الملحق د — تقرير التقييم الأمني الديناميكي DAST' if ar else 'Appendix D — Dynamic Application Security Assessment','Heading 1',True)
 hero=h.xpath('//header')[0]
 for e in hero.xpath('.//div[@class="brand"]/div[2] | .//div[@class="brand-meta"] | .//h1 | .//p[@class="lead"] | .//div[@class="pill"]'):para(txt(e))
 metrics=[]
 for e in h.xpath('//div[@class="metric"]'):metrics.append([txt(e.find('span[@class="label"]')),txt(e.find('span[@class="n"]'))])
 table(metrics,[4.7,1.5],False)
 # Preserve all substantive source sections and finding fields in source order.
 main=h.xpath('//main')[0]
 for child in main:
  cls=child.get('class','')
  if cls=='summary-cards':continue
  if child.tag=='section':
   for e in child.iter():
    if e.tag=='h2':
     tail=''.join(e.xpath('text()')).strip();span=e.find('span');num=txt(span).split('/')[0].strip() if span is not None else ''
     para((num+' '+tail).strip(),'Heading 2')
    elif e.tag=='h3':para(txt(e),bold=True)
    elif e.tag=='p' or e.get('class') in ['notice','safe-note']:para(txt(e))
  elif cls=='findings-head':
   para(txt(child.find('h2')),'Heading 2');para(txt(child.find('small')))
  elif child.tag=='article':
   top=child.find('div');number=txt(top.find('span'));title=txt(top.find('.//h3'));tag=txt(top.xpath('.//span[contains(@class,"tag")]')[0])
   p=para(number+' '+title,'Heading 2');para(tag+' — '+txt(top.find('.//p')))
   for field in child.xpath('.//div[@class="field"]'):
    label=field.find('span');p=para(txt(label),bold=True);p.paragraph_format.keep_with_next=True
    body=field.find('p')
    if body is not None:para(txt(body))
    else:
     url=field.find('div');para(txt(url))
 # Footer evidence fingerprint and source qualifications.
 footer=h.xpath('//footer')[0] if h.xpath('//footer') else None
 if footer is not None:
  # Use leaf block containers to avoid repeated parent text.
  for e in footer.xpath('.//p | .//div[not(div)]'):
   if txt(e):para(txt(e))
 out=Path('output/final_annexes_a_d')/f'SmartFoundation_Handover_{lang}_v1.1.0_Appendices_A_D.docx';d.save(out)
 after=Document(out);assert all(a.xml==b.xml for a,b in zip(list(Document(src).element.body)[:-1],list(after.element.body)))
 # Every finding observation and recommendation must survive verbatim.
 alltext=' '.join(p.text for p in after.paragraphs)
 for e in h.xpath('//article//div[@class="field"]/p'):assert txt(e) in alltext
 print(out)


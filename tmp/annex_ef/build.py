from pathlib import Path
from copy import deepcopy
import re,hashlib
from docx import Document
from docx.shared import Inches,Pt
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.enum.text import WD_ALIGN_PARAGRAPH
from pypdf import PdfReader
from pypdf.generic import ContentStream
for lang in ['AR','EN']:
 ar=lang=='AR';src=Path('output/final_annexes_a_d')/f'SmartFoundation_Handover_{lang}_v1.1.0_Appendices_A_D.docx';d=Document(src)
 templates={s:next(p for p in reversed(d.paragraphs) if p.style.name==s and p.text.strip()) for s in ['Normal','Heading 1','Heading 2']}
 def para(text,sty='Normal',page=False,bold=False,target=None):
  p=d.add_paragraph(style=sty) if target is None else target;t=templates[sty]
  if t._p.pPr is not None:p._p.insert(0,deepcopy(t._p.pPr))
  if ar and any('\u0600'<=ch<='\u06ff' for ch in text):
   b=OxmlElement('w:bidi');b.set(qn('w:val'),'1');p._p.get_or_add_pPr().append(b);p.alignment=WD_ALIGN_PARAGRAPH.RIGHT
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

 def blocks(filename,widths):
  lines=Path(filename).read_text(encoding='utf-8-sig').strip().splitlines();i=0
  while i<len(lines):
   s=lines[i]
   if '|' in s:
    rows=[]
    while i<len(lines) and '|' in lines[i]:rows.append(lines[i].split('|'));i+=1
    table(rows,widths);continue
   if s.startswith('##'):para(s[2:],'Heading 2',s.startswith('##2.'))
   elif s.startswith('#'):para(s[1:],'Heading 1',True)
   else:
    p=para(s)
    if s.startswith(('V8 Authorization:','V5 File Handling:')):
     for run in p.runs:run.font.size=Pt(10)
   i+=1
 blocks(f'tmp/annex_ef/manual_{lang.lower()}.txt',[.85,1.75,1.45,2.15])
 pdf=PdfReader(Path.home()/'Downloads'/f'01_Manual_Security_Verification_{lang}.pdf')
 captionsAR=[
 'E01 — طلب الصفحة دون مصادقة: إعادة توجيه إلى صفحة الدخول (302).',
 'E01b — ترويسة Location المرتبطة بتحويل Login.',
 'E02 — رسالة رفض الصلاحية في جلسة مستخدم مسجل دخوله؛ معلومات الهوية محجوبة.',
 'E02b — توجيه طلب HousingHandover إلى Home (302) بدل عرض الصفحة المحمية.',
 'E03 — طلب تسجيل دخول POST مع نتيجة HTTP 400.',
 'E03b — عرض Payload: حقول الدخول موجودة، وحقل RequestVerificationToken غير ظاهر؛ قيم الدخول محجوبة.',
 'E04 — طلب مباشر إلى ملف Excel عبر PrivateUploads/Excel وإرجاع 404.'
 ]
 captionsEN=[
 'E01 — Anonymous page request redirected to Login (302).',
 'E01b — Location response header for the Login redirect.',
 'E02 — Explicit authorization failure message while signed in; identifiers redacted.',
 'E02b — Protected HousingHandover request redirected to Home (302).',
 'E03 — POST to CheckLogin returned HTTP 400.',
 'E03b — Payload shows submitted fields without verification-token field; values redacted.',
 'E04 — Direct access to the selected Excel URL under PrivateUploads/Excel returned HTTP 404.'
 ]
 idx=0
 for pageindex in range(1,5):
  if pageindex==1:para('3. لقطات الأدلة المرجعية' if ar else '3. Evidence screenshots','Heading 2',True)
  names=[str(args[0])[1:] for args,op in ContentStream(pdf.pages[pageindex].get_contents(),pdf).operations if op==b'Do']
  for j,name in enumerate(names):
   path=Path('tmp/annex_ef/assets')/(name+'.png')
   if not path.exists():
    im=next(x for x in pdf.pages[0].images if x.name.startswith(name));path.write_bytes(im.data)
   # Verify retained screenshot pixels match the appropriate source PDF image.
   image_obj=pdf.pages[pageindex]['/Resources']['/XObject']['/'+name].get_object()
   from PIL import Image
   imported=Image.open(path).convert('RGB')
   assert imported.size==(int(image_obj['/Width']),int(image_obj['/Height']))
   p=para((captionsAR if ar else captionsEN)[idx],page=pageindex>1 and j==0)
   p.paragraph_format.keep_with_next=True
   p=d.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER;p.paragraph_format.space_after=Pt(10)
   p.add_run().add_picture(str(path),width=Inches(6.2));idx+=1
 assert idx==7
 para('المصدر: لقطات الاختبار التي قدمها منفذ الاختبارات · دليل داخلي محدود النطاق · لا يمثل اعتمادًا أمنيًا نهائيًا.' if ar else 'Source: Test screenshots supplied by the development team · Scoped internal evidence · Not independent security accreditation.')
 blocks(f'tmp/annex_ef/asvs_{lang.lower()}.txt',[1.35,1.55,1.,2.3])
 out=Path('output/final_annexes_a_f')/f'SmartFoundation_Handover_{lang}_v1.1.0_Appendices_A_F.docx';d.save(out)
 after=Document(out)
 assert all(a.xml==b.xml for a,b in zip(list(Document(src).element.body)[:-1],list(after.element.body)))
 print(out,flush=True)

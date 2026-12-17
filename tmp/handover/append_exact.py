from pathlib import Path
from copy import deepcopy
from docx import Document
from docx.shared import Inches,Pt
from docx.enum.text import WD_ALIGN_PARAGRAPH
from pypdf import PdfReader
root=Path(r'C:\Delivery\Documentation\وثيقة التسليم الفني والتشغيلي للمنصة الموحدة للإدارة الهندسية بالقوات البرية - الإصدار 1.0.0')
outdir=Path('output/final_annex_a');outdir.mkdir(exist_ok=True)
assets=Path('tmp/handover/annex_assets');assets.mkdir(exist_ok=True)
reader=PdfReader(Path.home()/'Downloads/SmartFoundation_SAST_Evidence_Annex_EN_20261114_Portrait.pdf')
images=[]
for im in reader.pages[0].images:
 p=assets/im.name;p.write_bytes(im.data);images.append(p)
AR1=[('h','الملحق أ أدلة اختبار أمان الشفرة الثابت SAST'),('p','ملحق توثيقي لنتائج فحص SonarQube Community لنسخة التسليم الخاصة بمشروع SmartFoundation، استنادًا إلى الصور وملخص التحقق المقدم من فريق التطوير.'),('p','نجاح الاختبار — Quality Gate: Passed. النتيجة المسجلة ضمن نطاق الشفرة المصدرية المفحوصة.'),('p','ملاحظات الأمان المفتوحة: 0. الملاحظات الجديدة: 0. ملف مصدر قورنت بصماته: 1,126. اختلافات بصمات الملفات: 0.'),('s','تعريف الفحص'),('p','المشروع: SmartFoundation-Final-Release-20261114'),('p','بوابة الجودة: SmartFoundation Quality Gate'),('p','وقت التحليل المذكور في الملخص: 2026-11-14 14:31:28 UTC'),('p','آخر مهمة ناجحة: 14 نوفمبر 2026 — 5:33:13 مساءً'),('p',r'نسخة التسليم: C:\Delivery\SmartFoundation-Release'),('p',r'نسخة الفحص: C:\Delivery_2026_11\SmartFoundation-Final-Sonar-20261114'),('s','قراءة النتيجة'),('p','أظهرت بوابة الجودة Passed، ولم تظهر ملاحظات أمنية مفتوحة ضمن Overall Code. تطبق شروط البوابة على New Code فقط، ولا تعني هذه النتيجة اكتمال تغطية الاختبارات أو خلو جميع جوانب الجودة من الملاحظات.'),('p','مراجع الصور: E01 إعدادات البوابة، E02 سجل التنفيذ، E03 نتائج الشفرة الكاملة، E04 نتائج الشفرة الجديدة.')]
AR6=[('s','ملخص الأدلة وربطها بمعايير الفحص'),('s','شروط البوابة على الشفرة الجديدة فقط'),('p','المعيار — حد الفشل'),('p','Issues: أكثر من 0'),('p','Security hotspots reviewed: أقل من 100%'),('p','Coverage: أقل من 80%'),('p','Duplicated lines: أكثر من 15%'),('p','النتيجة المسجلة ضمن نطاق الشفرة المصدرية المفحوصة.'),('s','مؤشرات إضافية ظاهرة في النتائج'),('p','الملاحظات الأمنية المفتوحة: 0'),('p','ملاحظات الموثوقية المفتوحة: 452'),('p','ملاحظات قابلية الصيانة المفتوحة: 515'),('p','تغطية الاختبارات: 0.0%'),('p','الأسطر المتكررة: 16.9%'),('s','حدود الأدلة والاستقلالية'),('p','1. لم يُجرَ فحص جديد للشيفرة عند إعداد هذا الملحق؛ بل نُظّمت الأدلة المقدمة فقط.'),('p','2. نتيجة تطابق بصمات 1,126 ملفًا مستمدة من ملخص التحقق الصادر عن فريق التطوير، وليست قائمة البصمات الفردية ضمن هذا الملحق.'),('p','3. نوقشت تحذيرات الأداة سابقًا ضمن سياق التوثيق؛ ولا يمثل هذا الملحق شهادة بخلو كل ملف من العيوب.'),('p','4. توقيت 14:31:28 UTC الوارد بالملخص وتوقيت إنهاء المهمة 5:33:13 مساءً المعروض في الواجهة يخصان سجلين مختلفين.'),('p','5. لا يغني SAST عن DAST أو IAST أو القبول الأمني النهائي في بيئة الإنتاج.'),('s','محتويات حزمة الأدلة'),('p','الملحق، ولقطات الشاشة المرجعية E01–E04، وملخص التحقق، والملاحظات الفنية، وملفات الحزمة الأصلية وفهرس SHA-256 المحدث.'),('p','تمت معالجة مشكلة البصمة الذاتية القديمة لملف SHA256SUMS.txt باستبعاد الملف من فهرسة نفسه.'),('p','المرجع: وثيقة التسليم الفني والتشغيلي v1.1.0، القسم 16.3 — 29 سبتمبر 2026.')]
titlesAR=['إعدادات بوابة الجودة وربطها بالمشروع','آخر مهمة تحليل مكتملة بنجاح','النتائج الأمنية على كامل الشفرة','نتائج الشفرة الجديدة ونجاح البوابة']
textsAR=['تُظهر الصورة اسم البوابة، شروط New Code، والمشروع المرتبط بها.','تُظهر صفحة Background Tasks أحدث مهمة ناجحة انتهت في 14 نوفمبر 2026 الساعة 5:33:13 مساءً.','تُظهر صفحة Overall Code أن Security = 0، مع إبقاء مؤشرات الجودة غير الأمنية ظاهرة.','تُظهر صفحة New Code أن Quality Gate = Passed وNew Issues = 0 وSecurity Hotspots = 0.']
for lang in ['AR','EN']:
 ar=lang=='AR'; src=next(p for p in root.glob('*1.1.0.docx') if p.name.startswith('SmartFoundation') != ar)
 d=Document(src); original=list(d.element.body)[:-1]
 templates={s:next(p for p in reversed(d.paragraphs) if p.style.name==s and p.text.strip()) for s in ['Normal','Heading 1','Heading 2']}
 def add(text,sty='Normal',page=False):
  t=templates[sty];p=d.add_paragraph(style=t.style)
  if t._p.pPr is not None:p._p.insert(0,deepcopy(t._p.pPr))
  r=p.add_run(text)
  if t.runs and t.runs[0]._r.rPr is not None:r._r.insert(0,deepcopy(t.runs[0]._r.rPr))
  if page:p.paragraph_format.page_break_before=True
  return p
 def blocks(items):
  for j,(k,t) in enumerate(items):add(t,{'h':'Heading 1','s':'Heading 2','p':'Normal'}[k],j==0)
 if ar:blocks(AR1)
 else:
  text=reader.pages[0].extract_text(); text=text[text.index('A documented'):text.index('SmartFoundation | SAST')]
  add('Appendix A Static Application Security Testing Evidence','Heading 1',True)
  # Retain complete source wording and values; regroup PDF lines as document paragraphs.
  lines=text.splitlines();buf=[]
  for line in lines:
   line=line.replace('T est','Test')
   if line in ['Test Identification','Interpreting the Result']:
    if buf:add(' '.join(buf));buf=[]
    add(line,'Heading 2')
   else:
    if line.startswith(('Project ','Assigned ','Source analysis','Last successful','Delivery source','Analyzed copy','Evidence references:','Development-team','0Source')) and buf:add(' '.join(buf));buf=[]
    buf.append(line)
  if buf:add(' '.join(buf))
 disclaimer='دليل فني مقدم من فريق التطوير ضمن نطاق الاختبار؛ وليس اعتمادًا سيبرانيًا مستقلاً.' if ar else 'Development-team evidence within the tested scope; not independent cybersecurity accreditation.'
 if ar:add(disclaimer)
 for i in range(4):
  code=f'E0{i+1}'
  if ar:title=titlesAR[i];desc=textsAR[i]
  else:
   lines=reader.pages[i+1].extract_text().splitlines();title=lines[1][4:];desc=' '.join(lines[2:lines.index(f'Full original SonarQube screenshot ({code})')]).replace('T asks','Tasks')
  add(f'{code} {title}','Heading 2',True);add(desc)
  for n in range(2):
   add((f'لقطة الشاشة الأصلية من SonarQube ({code})' if ar else f'Full original SonarQube screenshot ({code})') if n==0 else ('تكبير توضيحي لمنطقة النتائج من اللقطة نفسها (دون تغيير القيم).' if ar else 'Enlarged detail from the same screenshot (reported values unchanged).'))
   p=d.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER;p.paragraph_format.space_after=Pt(3)
   p.add_run().add_picture(str(images[i*2+n]),width=Inches(6.25))
  add(disclaimer)
 if ar:blocks(AR6)
 else:
  lines=reader.pages[5].extract_text().splitlines()[1:];add(lines[0],'Heading 2',True)
  headings=['Quality Gate Conditions — New Code Only','Additional Indicators Visible in the Results','Evidence Scope and Independence','Evidence Package Contents']
  for line in lines[1:]:
   if line.startswith('SmartFoundation | SAST'):break
   if line.strip() in ['1.','2.','3.','4.','5.']:continue
   add(line.replace('T est','Test').replace('T echnical','Technical'),'Heading 2' if line in headings else 'Normal')
 path=outdir/f'SmartFoundation_Handover_{lang}_v1.1.0_Appendix_A.docx';d.save(path)
 print(path)
 # Confirm original body is unchanged.
 check=Document(path)
 assert all(a.xml==b.xml for a,b in zip(original,list(check.element.body)))

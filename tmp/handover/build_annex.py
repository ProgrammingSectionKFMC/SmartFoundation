from pathlib import Path
from copy import deepcopy
from docx import Document
from docx.shared import Inches
from docx.enum.text import WD_ALIGN_PARAGRAPH
root=Path(r'C:\Delivery\Documentation\وثيقة التسليم الفني والتشغيلي للمنصة الموحدة للإدارة الهندسية بالقوات البرية - الإصدار 1.0.0')
imgs=Path(r'C:\Users\samia\Desktop\نتائج استعلامات اس كيو ال')
for src in root.glob('*1.1.0.docx'):
 ar=not src.name.startswith('SmartFoundation')
 d=Document(src)
 templates={}
 for sty in ['Normal','Heading 1','Heading 2']:
  templates[sty]=next(p for p in reversed(d.paragraphs) if p.style.name==sty and p.text.strip())
 def para(text,sty='Normal',page=False):
  t=templates[sty];p=d.add_paragraph(style=t.style)
  if t._p.pPr is not None:p._p.insert(0,deepcopy(t._p.pPr))
  r=p.add_run(text)
  if t.runs and t.runs[0]._r.rPr is not None:r._r.insert(0,deepcopy(t.runs[0]._r.rPr))
  if page:p.paragraph_format.page_break_before=True
  return p
 para('الملحق أ أدلة الفحص الأمني الثابت للشيفرة' if ar else 'Appendix A Static Application Security Testing Evidence','Heading 1',True)
 para('أ 1 نطاق الفحص ونتيجته' if ar else 'A 1 Assessment scope and result','Heading 2')
 para('يوثق هذا الملحق فحص الشيفرة الثابت SAST لنسخة التسليم 1.1.0 بتاريخ 14 نوفمبر 2026، ويدعم أنشطة التحقق الواردة في القسم 16.3. اجتازت بوابة الجودة الفحص ضمن النطاق الذي حلله SonarQube، مع صفر ملاحظات أمنية مفتوحة وصفر نقاط أمنية تستلزم المراجعة في الصور المرفقة.' if ar else 'This annex records the SAST assessment of release 1.1.0 on November 14, 2026 and supports the verification activities in Section 16.3. SonarQube reports a passed Quality Gate within the analyzed scope, with zero open security issues and zero security hotspots in the attached screenshots.')
 para('المشروع المفحوص هو SmartFoundation-Final-Release-20261114. يسجل تقرير الإثبات حالة Compute Engine بقيمة SUCCESS، وصفر نتائج للقاعدتين S6932 وS6444، ومطابقة بصمات SHA-256 لعدد 1,126 ملف مصدر بين نسخة التسليم ونسخة الفحص دون اختلافات.' if ar else 'The assessed project is SmartFoundation-Final-Release-20261114. The evidence report records Compute Engine status SUCCESS, zero findings for rules S6932 and S6444, and matching SHA-256 hashes for 1,126 source files between the release and scan copies, with no differences.')
 para('أ 2 حدود النتيجة والملاحظات' if ar else 'A 2 Qualifications and observations','Heading 2')
 para('الاجتياز لا يمثل اعتمادًا أمنيًا مستقلًا أو اختبار اختراق أو فحصًا ديناميكيًا أو IAST، ولا يثبت غياب جميع الثغرات. تعرض الصور تحذيرًا في آخر تحليل؛ ويذكر التقرير تعذر التعرف التلقائي على SCM وملاحظات ترميز لأربعة مكونات Razor. لا تتوفر سجلات تفصيلية لإثبات ما إذا كانت ملفات قد استُبعدت أو حُللت جزئيًا.' if ar else 'Passing does not constitute independent security certification, penetration testing, dynamic testing, IAST, or proof that all vulnerabilities are absent. The screenshots show an analysis warning. The report records unavailable SCM autodetection and encoding concerns in four Razor components. Detailed logs are unavailable to confirm whether any file was excluded or incompletely parsed.')
 para('تظهر الشيفرة الإجمالية 452 ملاحظة اعتمادية بتصنيف D، و515 ملاحظة قابلية صيانة بتصنيف A، وتغطية مسجلة 0.0%، وتكرارًا 16.9%. أما الشيفرة الجديدة فتظهر صفر ملاحظات جديدة ومقبولة، مع عدم احتساب التغطية والتكرار. شروط البوابة المعروضة تخص الشيفرة الجديدة، فلا يُستنتج من الاجتياز تحقق حدود التغطية والتكرار للشيفرة الإجمالية.' if ar else 'Overall Code shows 452 reliability issues rated D, 515 maintainability issues rated A, recorded coverage of 0.0%, and duplication of 16.9%. New Code shows zero new or accepted issues, with coverage and duplication not computed. The displayed gate conditions apply to New Code; passing therefore does not demonstrate that Overall Code meets those coverage and duplication thresholds.')
 para('يسجل تقرير PDF تحليلًا عند 17:31:28 بتوقيت السعودية، بينما تعرض صورة مهام الخلفية اكتمال مهمتين عند 17:21:30 و17:33:13. تُحفظ هذه الأوقات كما وردت في مصادرها دون اعتبارها سجلًا واحدًا متطابقًا.' if ar else 'The PDF records an analysis at 17:31:28 Saudi time, while the background-task screenshot shows completions at 17:21:30 and 17:33:13. These source timestamps are retained separately and are not represented as one identical execution record.')
 titles=[('نتائج الشيفرة الإجمالية','Overall Code results'),('نتائج الشيفرة الجديدة','New Code results'),('سجل اكتمال التحليل','Analysis completion history'),('شروط بوابة الجودة','Quality Gate conditions')]
 notes=[('تظهر بوابة الجودة بحالة Passed، والأمان بصفر ملاحظات مفتوحة وتصنيف A. وتعرض الصورة أيضًا نتائج الاعتمادية وقابلية الصيانة والتغطية والتكرار المشار إليها أعلاه.','The gate is Passed and Security has zero open issues with an A rating. The image also records the reliability, maintainability, coverage, and duplication results described above.'),('تظهر صفر ملاحظات جديدة، وصفر ملاحظات مقبولة، وصفر نقاط أمنية. لا توجد أسطر كافية لاحتساب التغطية، والتكرار غير محتسب. يبقى تحذير آخر تحليل ظاهرًا.','New issues, accepted issues, and security hotspots are zero. There are insufficient lines to compute coverage, and duplication is not computed. The analysis warning remains visible.'),('تعرض الصورة مهمتي تحليل بحالة Success بتاريخ 14 نوفمبر 2026، ومدتهما 10 ثوانٍ و7 ثوانٍ، مع عدم وجود مهام معلقة. نجاح المعالجة يختلف عن تقييم نتائج بوابة الجودة.','Two analysis tasks show Success on November 14, 2026, taking 10 and 7 seconds, with zero pending tasks. Successful processing is distinct from evaluation of Quality Gate results.'),('توضح الصورة شروط الفشل للشيفرة الجديدة: ملاحظات أكبر من صفر، أو مراجعة نقاط أمنية أقل من 100%، أو تغطية أقل من 80%، أو تكرار أكبر من 15%. وتعرض ارتباط المشروع ببوابة SmartFoundation Quality Gate.','The image shows failure conditions on New Code: issues greater than zero, security hotspots reviewed below 100%, coverage below 80%, or duplicated lines above 15%. It also shows the project associated with SmartFoundation Quality Gate.')]
 for i in range(4):
  para(('أ '+str(i+3)+' '+titles[i][0]) if ar else ('A '+str(i+3)+' '+titles[i][1]),'Heading 2',True)
  para(notes[i][0 if ar else 1])
  p=d.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER
  p.add_run().add_picture(str(imgs/f'final{i+1}.png'),width=Inches(6.3))
  para((f'الشكل أ {i+1} صورة الدليل الأصلية final{i+1}.png' if ar else f'Figure A {i+1} Original evidence screenshot final{i+1}.png'))
 para('أ 7 مرجع الأدلة وحفظها' if ar else 'A 7 Evidence reference and retention','Heading 2')
 para('المرجع: SmartFoundation_Final_SAST_Evidence_20261114.pdf، الصفحات 1 إلى 3، والصور الأصلية الأربع المضمنة أعلاه. يذكر التقرير حفظ ملخص النتائج وسجل التحذيرات وتقرير الترميز وبصمات الأدلة لدى فريق التطوير. يُحفظ الملحق باعتباره إثباتًا فنيًا ضمن وثيقة التسليم.' if ar else 'Reference: SmartFoundation_Final_SAST_Evidence_20261114.pdf, pages 1 to 3, and the four original screenshots reproduced above. The report records retention of the result summary, warning log, encoding audit, and evidence hashes by the development team. This annex forms part of the technical handover evidence.')
 out=Path('output/handover')/('SmartFoundation_Handover_AR_v1.1.0_SAST_Annex.docx' if ar else 'SmartFoundation_Handover_EN_v1.1.0_SAST_Annex.docx')
 d.save(out)
 print(out)

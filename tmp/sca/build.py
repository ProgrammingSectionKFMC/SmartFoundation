from pathlib import Path
from copy import deepcopy
from docx import Document
from docx.shared import Inches,Pt
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from pypdf import PdfReader
OUT=Path('output/final_annex_b')
AR='''#الملحق ب تقرير تحليل مكوّنات البرمجيات SCA
SmartFoundation — نسخة التسليم · 15 نوفمبر 2026
تقرير فني موثّق · قابل للتسليم
ناجح ضمن نطاق الفحص — قبول المخاطر المتبقية معلّق
يوثّق هذا التقرير فحص اعتماديات ومكونات نسخة التسليم باستخدام OWASP Dependency-Check 13.0.0 مع ملفات الاستثناءات المراجَعة، ويضع نتائج npm المستقلة وحدود الأدلة ضمن سياقها الصحيح. لا يعني وصول النتائج غير المستثناة إلى الصفر أن التطبيق خالٍ من جميع الثغرات.
##الملخص التنفيذي
الاعتمادات المفحوصة|285
النتائج غير المستثناة|0
النتائج المستثناة|24
أخطاء التحليل|0
نتائج npm Low المتبقية|4
##هوية النسخة ونطاق الفحص
النسخة التي فُحصت|C:\Delivery\SmartFoundation-Release
المشروع الأصلي المعتمد|C:\Projects\SmartFoundation
إصدار أداة الفحص|OWASP Dependency-Check 13.0.0
اسم المشروع في التقرير|SmartFoundation-SCA-FinalDelivery-20261115
تاريخ التقرير UTC|2026-11-14T23:15:04.104118700Z
آخر تعديل لقاعدة NVD بتوقيت UTC|2026-11-14T16:17:04Z
بصمة تقرير JSON باستخدام SHA-256|4DEC7FFAF24AB704253E8A51589A4346C93EE2FF929CFEB98A67494A2E7563C1
##الاستثناءات والإعدادات التي تحدد معنى النتيجة
فحص: --scan C:\Delivery\SmartFoundation-Release؛ يشمل مكونات JavaScript و.NET التي تعرّفت إليها المحللات المفعّلة.
مستثنى من المسح: **/bin/Debug/**، **/obj/**، **/node_modules/**، **/.git/**، **/bin/**/package-lock.json. مع ذلك يجري تحليل package-lock.json الخاص بالمشروع.
فُعّل: Node Package Analyzer وAssembly Analyzer وRetireJS وNVD وSuppression Analyzer.
عُطلت في هذا التشغيل: NodeAudit وYarnAudit وPnpmAudit وOSS Index وCentral؛ كما استخدم --noupdate؛ لذا لا يغني التقرير عن دليل npm audit المستقل أو فحص .NET إضافي إذا كان مطلوبًا في سياسة التسليم.
تغيّرت أعداد الاستثناءات بين التشغيلات السابقة مع تغير مطابقة CPE؛ يعتمد هذا التقرير فقط على آخر JSON مُرفق وما يقابله من سجل.
##نتائج المطابقات ومراجعتها
الرقم 24 هو عدد نتائج CVE المستثناة المرتبطة بالملفات، وليس 24 ثغرة مختلفة؛ ويحتوي التقرير النهائي على 12 معرف CVE مميزًا ضمن الاستثناءات. يوضح الجدول التوزيع الفعلي:
المكوّن أو التفسير|عدد النتائج المستثناة|حدود الإثبات
Azure.Core.dll|2|مراجعة نطاق حزم Azure SDK وتجنّب المطابقة الآلية الخاطئة.
Azure.Identity.dll|2|الإصدار 1.14.2؛ استُخدمت مراجعة توافق نطاق الإصدارات المتأثرة.
System.ClientModel.dll|4|منتج مختلف عن Azure.Identity؛ يلزم توثيق خصوصية المطابقة.
zlib1.dll (x64)|8|x64: إفادة سابقة من zlibVersion() بالإصدار 1.3.1، وبصمة الملف مثبتة.
zlib1.dll (x86)|8|x86: نص إصدار 1.3.1 وفحص ثابت؛ لا توجد نتيجة تشغيل ناجحة لـ zlibVersion().
استثناءات CPE الإضافية: سجل آخر تشغيل يُظهر قاعدتي استثناء CPE لهما zero matches. لذلك لا يجوز نسب نجاح الفحص إليهما أو عرضهما كاستثناءات فعالة. الملف الذي استُخدم فعليًا حسب سجل التشغيل موجود تحت AppData، ويجب حفظ نسخة منه مع نسخة العمل المعدّلة ومقارنة البصمات.
##فحص npm وإثبات التثبيت النظيف
أظهر npm audit المستقل أربع نتائج Low مرتبطة بسلسلة deepmerge / @rollup/plugin-node-resolve / flowbite-datepicker / flowbite؛ لم يُستخدم npm audit fix --force لأنه يقترح تغييرًا كاسرًا للتوافق. لا تعد هذه النتائج مشمولة بصفر نتائج Dependency-Check لأن NodeAudit معطل في ذلك التشغيل.
تأكد تثبيت 158 حزمة في بيئة مستقلة مع --ignore-scripts، وتطابق @humanfs/core 0.19.2 و@humanfs/node 0.16.8 و@humanfs/types 0.15.0.
مجلد node_modules في نسخة التسليم كان متأخرًا عن ملف القفل؛ ولم تُجر إعادة تثبيت داخله. لذلك يحل الاختبار المستقل قابلية تثبيت الحزم، لا اتساق المجلد القديم نفسه.
##ضبط التغييرات وتطابق النسخ
تمت مزامنة ملفات إصلاح SCA الستة بين أربع نسخ، وثبتت مطابقة 18/18 مقارنة SHA-256 وقت التحقق. تشمل package.json وpackage-lock.json ونسختَي DOMPurify وmoment.min.js وreportDesigner.js. إعادة النقل بعد التطوير تستلزم تجديد بصمات الأدلة؛ لا يُفترض استمرار مطابقة النسخ تلقائيًا.
##المخاطر والقيود المطلوب الإفصاح عنها
قبول رسمي للمخاطر الأربع Low من npm لم يُثبت بعد؛ يظل قرار الاعتماد التشغيلي لصاحب الصلاحية.
مراجعة zlib: دليل x86 ثابت وليس تشغيلاً؛ وفحص UNTGZ_FOUND=0 نطاقه SmartFoundation.Mvc؛ ولا يثبت وحده غياب كل مسارات MiniZip أو مخاطرها.
نتيجة zero findings بعد الاستثناءات لا تساوي انعدام الثغرات؛ ينبغي الحفاظ على التقرير الخام وملف الاستثناءات الفعّال.
هذا تحليل مكونات SCA لا يمثل SAST أو DAST أو اختبار اختراق أو تحققًا مستقلاً شاملاً من NuGet.
التثبيت النظيف عطّل سكربتات npm؛ لم يثبت البناء أو تشغيل التطبيق نتيجة هذا الاختبار وحده.
يجب حفظ بصمات أحدث نسخة تسليم وربطها بالتقرير قبل الاعتماد النهائي إذا تغيرت ملفات المشروع بعد الفحص.
##قرار التقييم والتسليم
نتيجة الفحص الفني المراجع PASS ضمن النطاق المحدد: 285 مكوّنًا، صفر نتائج CVE غير مستثناة، 24 نتيجة مستثناة، وصفر أخطاء تحليل. الإغلاق الإداري الكامل مشروط بحفظ ملف الاستثناء الفعلي وسجل الأدلة، والتحقق من ثبات النسخة، وتوثيق قبول المخاطر الأربع Low والقيود المذكورة. لا يقدم هذا التقرير اعتمادًا أمنيًا مطلقًا.
##فهرس الأدلة الرئيسية
01_Reports|نسختا التقرير بالعربية والإنجليزية PDF وHTML.
02_Final_Scan|مخرجات HTML/JSON/SARIF وسجل OWASP لآخر تشغيل. JSON هو الدليل العددي الأساسي.
03_Raw_Baseline_Experimental|تقرير خام سابق على نسخة تجريبية: 287 مكوّنًا و24 نتيجة غير مستثناة؛ ليس نتيجة التسليم النهائية.
04_NPM_Evidence|نسخة npm audit مستقلة بصيغة JSON خام وإثبات تثبيت محلي يضيفه سكربت التثبيت.
05_Guides|فهرس مفصل للأسئلة والأجوبة وحدود الإثبات وقرار المخاطر.
06_Configuration|ملف الاستثناء الفعلي وملف الاستثناء المعدل وسكربت الفحص، تُنسخ من جهازك وقت تثبيت الحزمة.
07_Integrity|Manifest SHA-256 لملفات الحزمة؛ ولقطة بصمات المشروع تُنتج محليًا عند التثبيت.
08_Scripts|سكريبت PowerShell لإعداد مجلد التسليم والتحقق من الأدلة دون تعديل المشاريع.
##إجابات مختصرة للمراجعة
لماذا الصفر لا يلغي 24؟ الصفر للنتائج غير المستثناة؛ الـ24 نتائج مستثناة محفوظة بالاسم والبصمة.
هل عولجت مخاطر npm؟ تبقت 4 Low وتحتاج قبول مخاطر موثقًا.
هل تم تعديل نسخة التسليم لإصلاح humanfs؟ لا؛ ثبت نجاح التثبيت النظيف في بيئة مستقلة، وبقي node_modules القديم.
لماذا قواعد CPE الجديدة؟ بلغ عدد تطابقاتها صفرًا في آخر فحص؛ لم تُنتج PASS.
هل يُعد x86 zlib مثبتًا بالتشغيل؟ لا؛ الدليل ثابت فقط، خلافًا لـx64.
إصدار 1.0 · 15 نوفمبر 2026 · تفسير الأرقام مقيد بآخر مخرجات مرفقة وبالبيانات التي يضيفها سكربت التثبيت محليًا.
'''
# English: preserve all source text, joining only PDF line wraps. Tables use source values below.
r=PdfReader(Path.home()/'Downloads/SmartFoundation_SCA_Final_EN.pdf')
heads=['Executive summary','Release identity and scan scope','Scanner configuration and scope limitations','Finding review and suppression accounting','Independent npm audit and clean-install validation','Remediation synchronization and provenance','Open risks and evidentiary boundaries','Assessment outcome and handover condition','Evidence inventory','Reviewer talking points']
starts=['Scan target:','Excluded paths:','Enabled:','Disabled in','Historical suppression','The 24 suppressed','Unused supplemental','npm audit reported','An isolated npm','Six SCA-related','Formal owner','For x86 zlib','Zero unsuppressed','SCA is not','The npm clean','If application','Technical reviewed','Version 1.0','Why do','Are npm','Was delivery','Did new','Was x86']
EN='''#Appendix B Software Composition Analysis Report
SmartFoundation — Delivery Release · 15 November 2026
Evidence-based technical handover report
PASS within the assessed scope — residual-risk acceptance pending
This report documents the OWASP Dependency-Check 13.0.0 assessment of the delivery release, scoped suppressions, and the separate npm audit evidence. Zero unsuppressed findings is not a claim of zero vulnerabilities across the application.
##Executive summary
Dependencies analyzed|285
Unsuppressed findings|0
Suppressed findings|24
Analysis exceptions|0
Remaining npm Low findings|4
##Release identity and scan scope
Assessed release|C:\Delivery\SmartFoundation-Release
Authoritative development source|C:\Projects\SmartFoundation
Scanner|OWASP Dependency-Check 13.0.0
Report project identifier|SmartFoundation-SCA-FinalDelivery-20261115
Report timestamp UTC|2026-11-14T23:15:04.104118700Z
NVD data last modified UTC|2026-11-14T16:17:04Z
JSON report SHA-256|4DEC7FFAF24AB704253E8A51589A4346C93EE2FF929CFEB98A67494A2E7563C1
'''
# Explicit table transcription preserves the scan accounting and evidence inventory.
tab1='''Component|Suppressed instances|Rationale / evidence limits
Azure.Core.dll|2|Azure SDK CPE attribution and affected-range review.
Azure.Identity.dll|2|Detected version 1.14.2; affected package/version mapping reviewed.
System.ClientModel.dll|4|Different product than Azure.Identity; false automated product match under review.
zlib1.dll (x64)|8|x64: prior zlibVersion() runtime evidence indicated 1.3.1; exact binary SHA-256 recorded.
zlib1.dll (x86)|8|x86: embedded 1.3.1 version and static export evidence only; runtime proof is unavailable.'''
tab2='''01_Reports|Arabic and English reports (PDF and editable HTML).
02_Final_Scan|Final HTML/JSON/SARIF scan outputs and debug log. JSON is the authoritative quantitative result.
03_Raw_Baseline_Experimental|Earlier unsuppressed experimental baseline: 287 dependencies, 24 findings; not the final release result.
04_NPM_Evidence|Independent npm audit raw UTF-16 JSON; clean-install log will be collected by the install script.
05_Guides|Detailed evidence descriptions, Q&A and risk disposition guide.
06_Configuration|Actual effective and working-copy suppression XMLs and scan script, copied from the user device at install time.
07_Integrity|Packaged-file SHA-256 manifest; local release hash snapshot generated during installation.
08_Scripts|PowerShell installer to place and verify evidence without modifying source project files.'''
buf=[];linesout=[];skip=False;active=False
for page in r.pages:
 for line in page.extract_text().splitlines():
  line=line.replace('T echnical','Technical')
  if line=='Scanner configuration and scope limitations':active=True
  if not active or line.startswith('SmartFoundation / SCA') or line.strip()=='•':continue
  if line.startswith('Component Suppressed'):
   if buf:linesout.append(' '.join(buf));buf=[]
   linesout.append(tab1);skip=True;continue
  if line.startswith('Unused supplemental'):skip=False
  if line=='Evidence inventory':
   if buf:linesout.append(' '.join(buf));buf=[]
   linesout+=['##'+line,tab2];skip=True;continue
  if line=='Reviewer talking points':skip=False
  if skip:continue
  if line in heads:
   if buf:linesout.append(' '.join(buf));buf=[]
   linesout.append('##'+line)
  elif any(line.startswith(s) for s in starts):
   if buf:linesout.append(' '.join(buf))
   buf=[line]
  else:buf.append(line)
if buf:linesout.append(' '.join(buf))
EN+='\n'.join(linesout)
for lang,text in [('AR',AR),('EN',EN)]:
 src=Path('output/final_annex_a')/f'SmartFoundation_Handover_{lang}_v1.1.0_Appendix_A.docx'
 d=Document(src);before=[deepcopy(e) for e in list(d.element.body)[:-1]]
 templates={s:next(p for p in reversed(d.paragraphs) if p.style.name==s and p.text.strip()) for s in ['Normal','Heading 1','Heading 2']}
 def para(text,sty='Normal',target=None):
  p=d.add_paragraph(style=sty) if target is None else target
  t=templates[sty]
  if t._p.pPr is not None:p._p.insert(0,deepcopy(t._p.pPr))
  run=p.add_run(text)
  if t.runs and t.runs[0]._r.rPr is not None:run._r.insert(0,deepcopy(t.runs[0]._r.rPr))
  return p
 lines=text.strip().splitlines();i=0
 while i<len(lines):
  line=lines[i]
  if '|' in line:
   rows=[]
   while i<len(lines) and '|' in lines[i]:rows.append(lines[i].split('|'));i+=1
   count=len(rows[0]);table=d.add_table(rows=0,cols=count);table.autofit=False
   widths=([2.0,4.2] if count==2 else [1.5,.9,3.8])
   for col,w in zip(table.columns,widths):col.width=Inches(w)
   if lang=='AR':
    bidi=OxmlElement('w:bidiVisual');table._tbl.tblPr.append(bidi)
   borders=OxmlElement('w:tblBorders')
   for edge in ['top','left','bottom','right','insideH','insideV']:
    x=OxmlElement('w:'+edge);x.set(qn('w:val'),'single');x.set(qn('w:sz'),'4');x.set(qn('w:color'),'D9D9D9');borders.append(x)
   table._tbl.tblPr.append(borders)
   for j,row in enumerate(rows):
    cells=table.add_row().cells
    trpr=table.rows[-1]._tr.get_or_add_trPr();trpr.append(OxmlElement('w:cantSplit'))
    for k,(cell,val) in enumerate(zip(cells,row)):
     cell.width=Inches(widths[k]);p=para(val,target=cell.paragraphs[0]);p.paragraph_format.space_before=Pt(3);p.paragraph_format.space_after=Pt(3)
     if len(val)>50 and ' ' not in val:
      for run in p.runs:run.font.size=Pt(9)
   para('')
   continue
  if line.startswith('##'):para(line[2:],'Heading 2')
  elif line.startswith('#'):
   p=para(line[1:],'Heading 1');p.paragraph_format.page_break_before=True
  elif line:para(line)
  i+=1
 out=OUT/f'SmartFoundation_Handover_{lang}_v1.1.0_Appendices_A_B.docx';d.save(out)
 check=Document(out)
 assert all(a.xml==b.xml for a,b in zip(list(Document(src).element.body)[:-1],list(check.element.body)))
 print(out,flush=True)
Path('tmp/sca/content_en.txt').write_text(EN,encoding='utf8')


from pathlib import Path
from pypdf import PdfReader
terms={'AR':['16.3 تطبيق','تم تحليل تبعيات','تم إجراء فحص سلبي','الملحق أ','الملحق ب','الملحق ج','الملحق د','الملحق هـ','الملحق و','مدعوم بدليل','سامي محمد','مستوى الجلسة'],'EN':['16.3 Application','Documented passive','Technical reviewed','Appendix A','Appendix B','Appendix C','Appendix D','Appendix E','Appendix F','Sami Mohammed','session expiry']}
for lang in ['AR','EN']:
 r=PdfReader(f'tmp/review_af/Review_{lang}.pdf');print(lang,'PAGES',len(r.pages))
 for i,p in enumerate(r.pages):
  t=p.extract_text();
  for k in terms[lang]:
   if k in t:print(i+1,k)

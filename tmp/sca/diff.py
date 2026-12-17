from docx import Document
from difflib import unified_diff
x=Document('output/final_annex_a/SmartFoundation_Handover_AR_v1.1.0_Appendix_A.docx');y=Document('output/final_annex_b/SmartFoundation_Handover_AR_v1.1.0_Appendices_A_B.docx')
for i,(a,b) in enumerate(zip(list(x.element.body)[:-1],list(y.element.body))):
 if a.xml!=b.xml:print(i,'\n'.join(list(unified_diff(a.xml.splitlines(),b.xml.splitlines()))[:15]));break

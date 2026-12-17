from pathlib import Path
import hashlib
expected={'AR':'f94a2242cecf296f3970d53a42faff5581a637489d7997646f533b2b61766a8f','EN':'f05bbd4c6d6cbcc82257b3c3ef85eac88dc93d7ca14d992d5a9863c855be1cf8'}
for lang,v in expected.items():
 p=Path.home()/'Downloads'/f'SmartFoundation_Handover_{lang}_v1.1.0_Appendices_A_F.docx';assert hashlib.sha256(p.read_bytes()).hexdigest()==v;print(lang,'original unchanged')

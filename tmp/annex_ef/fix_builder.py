from pathlib import Path
p=Path('tmp/annex_ef/build.py');s=p.read_text(encoding='utf8')
s=s.replace("  t=templates[sty]", "  t=templates[sty]")
# Insert an explicit RTL paragraph setting after cloning, leaving ASCII-only values LTR.
s=s.replace("  if page:p.paragraph_format.page_break_before=True", "  if ar and any('\\u0600'<=ch<='\\u06ff' for ch in text):\n   b=OxmlElement('w:bidi');b.set(qn('w:val'),'1');p._p.get_or_add_pPr().append(b);p.alignment=WD_ALIGN_PARAGRAPH.RIGHT\n  if page:p.paragraph_format.page_break_before=True")
s=s.replace(" if s.startswith('##'):para(s[2:],'Heading 2')", " if s.startswith('##'):para(s[2:],'Heading 2',s.startswith('##2.'))")
s=s.replace("[1.,1.7,1.15,2.35]", "[1.35,1.55,1.,2.3]")
p.write_text(s,encoding='utf8')

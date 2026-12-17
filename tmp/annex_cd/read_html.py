from lxml import html
from pathlib import Path
for lang,suf in [('AR',''),('EN','_EN')]:
 s=html.fromstring((Path.home()/'Downloads'/f'SmartFoundation_DAST_20261115_Professional{suf}.html').read_bytes())
 body=s.find('body');print(lang,' | '.join(x.strip() for x in body.itertext() if x.strip()));print('images',len(s.xpath('//img')))
 Path(f'tmp/annex_cd/{lang}_tree.txt').write_text(html.tostring(body,encoding='unicode',pretty_print=True),encoding='utf8')

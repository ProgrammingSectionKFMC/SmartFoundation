from pypdf import PdfReader
from pypdf.generic import ContentStream
from pathlib import Path
from PIL import Image,ImageDraw
p=Path('tmp/annex_ef/assets');p.mkdir(exist_ok=True)
r=PdfReader(Path.home()/'Downloads/01_Manual_Security_Verification_EN.pdf');sheet=Image.new('RGB',(1200,1200),'#ddd')
for i,im in enumerate(r.pages[0].images):
 f=p/im.name;f.write_bytes(im.data);a=Image.open(f);print(i,im.name,a.size)
 a.thumbnail((600,270));x=(i%2)*600;y=(i//2)*300;sheet.paste(a,(x,y));ImageDraw.Draw(sheet).text((x+3,y+270),str(i)+' '+im.name,fill='black')
sheet.save('tmp/annex_ef/images.png')
for i,page in enumerate(r.pages):
 c=ContentStream(page.get_contents(),r)
 print('PAGE',i+1,[str(args[0]) for args,op in c.operations if op==b'Do'])

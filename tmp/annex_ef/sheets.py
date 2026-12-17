from pathlib import Path
from PIL import Image
import math
for lang in ['ar','en']:
 files=list(Path('tmp/annex_ef').glob(lang+'-*.png'));print(lang,len(files));s=Image.new('RGB',(1800,850*math.ceil(len(files)/3)),'#ddd')
 for i,f in enumerate(files):
  im=Image.open(f);im.thumbnail((600,850));s.paste(im,((i%3)*600,(i//3)*850))
 s.save('tmp/annex_ef/sheet-'+lang+'.png')

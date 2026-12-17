from PIL import Image,ImageOps,ImageDraw
from pathlib import Path
for lang in ['ar','en']:
 files=list(Path('tmp/handover').glob('qa-'+lang+'-*.png'))
 sheet=Image.new('RGB',(1500,1400),'#dddddd')
 for i,f in enumerate(files):
  im=Image.open(f);im.thumbnail((500,700));sheet.paste(im,((i%3)*500,(i//3)*700))
 sheet.save('tmp/handover/sheet-'+lang+'.png')

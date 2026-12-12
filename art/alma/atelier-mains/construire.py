import mains, ancienne, contexte, sys
from volume import *
for version in [1,2]:
 for name in ['vote','appui','hanche','prise','pieds']:
  key=f'{name}-{version}'
  if len(sys.argv)>1 and key not in sys.argv:continue
  pieces.clear()
  if name=='pieds':contexte.chaussures(version==1)
  else:
   if version==1:ancienne.original(name)
   else:getattr(mains,name)()
   if name=='prise':contexte.anse(version==1)
   if name=='hanche':contexte.tissu()
   if name=='appui':contexte.table()
  print(key,flush=True);write('renders/'+key+'.npz',name)

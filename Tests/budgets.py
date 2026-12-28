"""List exact cost by equipment group, including instancing for the Q4 stand."""
from prism import counts,read,totals
groups={'Шлем N-01':'helmet','Очки Q4':'quad','Куртка, рукава, манжеты':'jacket sleeve cuff','Броня, шея и внутренние панели':'chest','Наплечники':'pauldron plaincap','Наручи':'brace','Пояс с напашником и задней защитой':'hip','Разгрузка N-03':'rig','Рюкзак N-04':'pack','Перчатки и пальцы':'glove proximal middle tip thumbbase thumbmid thumbtip','Брюки':'waist thigh shin','Бёдра и голени, бронепанели':'tasset greave','Ботинки':'boot'}
included=' '.join(groups.values()).split()
assert len(included)==len(set(included))==len(counts) and set(included)==set(counts)
rows={}
expected=[]
for level in range(4):
 m=read(level)
 expected.append(totals(m))
 for name,ids in groups.items():
  values=[sum(len(m[key][i])*counts[key] for key in ids.split()) for i in [0,1]]
  rows.setdefault(name,[]).append(values)
 assert [sum(values[-1][i] for values in rows.values()) for i in [0,1]]==list(expected[-1])
print('# NOCTURNE · Геометрия на одном бойце с Q4\n')
print('Числа учитывают обе конечности, пальцы и зеркальные детали. Сетки игры и оружия исключены.\n')
for i,title in [(1,'Треугольники'),(0,'Вершины')]:
 print('##',title+'\n')
 print('| Группа | LOD0 | LOD1 | LOD2 | LOD3 |')
 print('|---|---:|---:|---:|---:|')
 for name,values in list(rows.items())+[('**Всего**',expected)]:
  print('|',name,'|',' | '.join(f'{v[i]:,}'.replace(',',' ') for v in values),'|')
 if i:print()

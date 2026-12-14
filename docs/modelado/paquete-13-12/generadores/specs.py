import re,unicodedata,csv,collections
from meta import M
t=open('/tmp/backlog2.md',encoding='utf8').read()
rows=re.findall(r'^\| (E\d[^|]*)\| (F[^|]*)\| ((?:HU|HR)[^|]*)\| (\d+) \| (\w+) \| ([^|]*)\| ([^|]*)\|',t,re.M)
info={}
for e,f,h,p,mo,s,cu in rows:
    i=h.split(' ')[0]; info[i]=dict(ep=e.strip(),feat=f.strip(),title=h[len(i)+1:].strip(),pts=p,mos=mo,sp=s.strip(),cu=cu.strip())
crit={}
for m in re.finditer(r'^- \*\*((?:HU|HR)\w+) (.*?)\*\* \((.*?)\)\n((?:  - .*\n)+)',t,re.M):
    crit[m.group(1)]=[re.sub(r'^\s*-\s*','',l).strip() for l in m.group(4).strip('\n').split('\n')]
info['HU19']=dict(ep='E1 Usuarios, estructura y configuración',feat='F1.1 Acceso y permisos',title='Consultar el historial de acciones',pts='3',mos='Must (propuesto)',sp='a definir',cu='CU43 (propuesto)')
crit['HU19']=['Dado un Administrador, cuando abre el historial y filtra por fecha, usuario o residencia, entonces ve quién hizo qué y cuándo, con el valor anterior y el nuevo.','Dado un usuario sin permiso \'ver\' en Auditoría, cuando abre el historial, entonces se rechaza (error).','Dado un filtro sin resultados, cuando se consulta, entonces se muestra vacío con un mensaje (borde).','Dado un registro del historial, cuando alguien intenta modificarlo o borrarlo, entonces se rechaza (error).']
E2E={'HU01a','HU06b','HU07b1','HU04a','HU09c'}
def slug(s,n=5):
    s=unicodedata.normalize('NFD',s).encode('ascii','ignore').decode()
    w=[x for x in re.findall(r'[A-Za-z0-9]+',s) if x.lower() not in('el','la','los','las','un','una','de','del','que','se','y','en','a','es','al','o','con','por','para','lo')]
    return ''.join(x.capitalize() for x in w[:n])
def tname(h,c,n):
    m=re.match(r'(Dad[oa]s?)\s+(.*?),\s*cuando\s+(.*?),\s*entonces\s+(.*)',c.rstrip('.'))
    if m: return f'{h}_{slug(m.group(3),4)}_{slug(m.group(2),4)}_{slug(re.sub(r"\(.*?\)","",m.group(4)),4)}'
    return f'{h}_CA{n}'
def kind(c):
    if '(error)' in c or '(error,' in c: return 'error'
    if '(borde)' in c or '(borde,' in c: return 'borde'
    return 'normal'
def level(h,c,n):
    k=kind(c)
    if h in E2E and n==1: return 'E2E'
    if 'permiso' in c.lower(): return 'Integración'
    if k in('error','borde'): return 'Unidad'
    return 'Integración'
def clean(c): return re.sub(r'\s*\((error|borde)\)','',c)
PILOT={'HU01a','HU01b','HU01c','HU04a','HU04b','HU04c'}
ALL='Dada una acción que agrega, quita, reemplaza, edita, anula o inactiva datos, cuando se completa, entonces se muestra el cartel con la acción realizada y se guarda un registro en el historial con usuario, fecha y detalle (decidido por Ramiro 13/12).'
def mod_perm_modifies(p): return p in ('M','V y M','Administrador')
PROP={'HU01b':['Dado un user_name de 20 caracteres, cuando se crea, entonces se acepta; con 21 se rechaza (borde, decidido por Ramiro 13/12).','Dada una contraseña que no cumple las reglas de validación, cuando se crea el usuario, entonces el formulario la rechaza y el backend también (error, reglas exactas PENDIENTES: propuesta Estimado = mínimo 8 caracteres con mayúscula, minúscula y número).'],'HU14a':['Dada una habitación con una cama ocupada, cuando se intenta quitar esa cama, entonces se rechaza con el mensaje "La cama está ocupada" (error, decidido por Ramiro 13/12).','Dada una habitación cuádruple sin camas ocupadas, cuando se la pasa a triple, entonces queda con 3 camas (borde, caso del documento CU06).'],'HU06d':['Dado un cambio de cama, cuando se abre el listado de camas, entonces las camas ocupadas no aparecen; si se envía igual una cama ocupada, entonces se rechaza con el cartel "Esa cama está ocupada" y no se crea ninguna asignación (borde, decidido por Ramiro 13/12).'],'HU06b':['Dada un alta de residente, cuando se abre el listado de camas, entonces las camas ocupadas no aparecen; si se envía igual una cama ocupada, entonces se rechaza con el cartel "Esa cama está ocupada" (borde, decidido por Ramiro 13/12).'],'HU04b':['Dado un movimiento anulado, cuando se intenta editar, entonces se rechaza (borde, PROPUESTO; coincide con el estado Anulado final).']}
out=collections.defaultdict(list); tm=[]; miss=[]
for h,i in info.items():
    cr=list(crit[h]); mod,perm,tabs,api,reg,dat,noinc,preg=M[h]
    L=[f'### {h} · {i["title"]}',f'Épica {i["ep"]} · {i["feat"]} · {i["pts"]} pts (Estimado) · {i["mos"]} · {i["sp"]} (Estimado) · Casos de uso: {i["cu"]}','',
    f'**1. Historia.** Como/quiero/para: ver Borrador-historias-de-usuario.md (base HU01-HU18) y la descripción de {i["cu"]} en Borrador-descripciones-de-casos-de-uso.md. Módulo: {mod}. Permiso requerido: {perm}.','','**2. Criterios de aceptación (Dado / Cuando / Entonces)**']
    for n,c in enumerate(cr,1): L.append(f'- CA{n} [{kind(c)}]: {clean(c)}')
    if mod_perm_modifies(perm):
        cr=cr+[ALL]; L.append(f'- CA{len(cr)} [normal, agregado]: '+ALL)
    if h in PROP:
        for p in PROP[h]:
            cr=cr+[p]; L.append(f'- CA{len(cr)} [{kind(p)}, agregado]: '+p)
    ks=[kind(c) for c in cr]
    if 'error' not in ks: miss.append((h,'error'))
    if 'borde' not in ks: miss.append((h,'borde'))
    L+=['','**3. Tabla de tests** (nivel = propuesta; nombre Acción_Escenario_Resultado)','','| Test | Criterio | Tipo | Nivel | Nombre sugerido |','|---|---|---|---|---|']
    for n,c in enumerate(cr,1):
        tid=f'T-{h}-{n}'; lv=level(h,c,n); nm=tname(h,c,n)
        L.append(f'| {tid} | CA{n} | {kind(c)} | {lv} | {nm} |'); tm.append((h,f'CA{n}',tid,kind(c),lv,nm))
    L+=['','**4. Notas de desarrollo**',f'- Tablas: {tabs}.',f'- Endpoint propuesto (Estimado): {api}.',f'- Reglas y restricciones: {reg}.'+(' Cada alta, baja o cambio escribe una fila en audit_log (solo agregado).' if mod_perm_modifies(perm) else ''),'- Control de acceso en el backend por módulo y permiso (RNF02). Importes en decimal. Textos en español.','- Patrón a copiar: '+('es una historia piloto: su spec detallada está en docs/specs del repo (HU01 acceso, HU04 caja); este bloque la resume' if h in PILOT else 'el de HU01 (acceso) para validación y permisos, y el de HU04 (caja) para movimientos')+'. No tocar tablas ajenas a esta historia sin decisión registrada.','',
    f'**5. No incluye.** {noinc}.','',f'**6. Datos de prueba (inventados).** {dat}.','',f'**7. Decisiones y preguntas abiertas.** {preg if preg!="—" else "Ninguna conocida; si aparece una, se anota acá y no se resuelve en el código."}','',
    '**Definition of Ready:** criterios con error y borde (ver arriba), datos de prueba definidos y permiso identificado. Pendiente de aprobar por Ramiro antes de codificar.','']
    out[i['ep'][:2]].append('\n'.join(L))
import os
os.makedirs('../out',exist_ok=True)
names={'E1':'Usuarios, estructura y configuración','E2':'Residentes y reservas','E3':'Cobranzas y cuentas corrientes','E4':'Caja, impuestos y servicios','E5':'Informes y reportes'}
for e,bl in out.items():
    head=f'# BORRADOR – Specs por historia: {e} {names[e]}\nGrupo 23 · Residencias Rupi · 12/12/2026 · Borrador; no es parte del documento oficial ni se mergea al repo sin OK de Ramiro.\nBase: backlog reestructurado (PR 2 del repo, 53 historias) y diccionario de datos del PDF vigente (20 tablas). Los criterios son los del backlog; las notas de desarrollo, endpoints y datos de prueba son PROPUESTA (Estimado). Lo no relevado figura como pregunta abierta.\n\n'
    open(f'../out/Spec-{e}-{names[e].split(",")[0].replace(" ","-")}.md','w',encoding='utf8').write(head+'\n\n'.join(bl)+'\n')
with open('../out/Matriz-criterio-caso-de-prueba.csv','w',newline='',encoding='utf8') as f:
    w=csv.writer(f); w.writerow(['historia','criterio','test','tipo','nivel','nombre_sugerido']); w.writerows(tm)
c=collections.Counter(x[4] for x in tm); k=collections.Counter(x[3] for x in tm)
print(len(tm),c,k,miss)

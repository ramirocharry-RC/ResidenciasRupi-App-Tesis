import re
from schema import T
def pascal(s):
    s=s[:-1] if s.endswith('ies')==False and s.endswith('s') else s
    return s
def cls(t):
    if t.endswith('ies'): t=t[:-3]+'y'
    elif t.endswith('ses'): t=t[:-2]
    elif t.endswith('s'): t=t[:-1]
    return ''.join(p.capitalize() for p in t.split('_'))
def camel(c): return ''.join(p.capitalize() for p in c.split('_'))
ty={'integer':'int','smallint':'int','boolean':'bool','date':'date','timestamp':'datetime','text':'string','numeric(12,2)':'decimal'}
def ct(t): return ty.get(t,'string')
rels=[]
for t,cols in T.items():
    for c,tp,nn,note in cols:
        if note.startswith('FK '):
            rels.append((note[3:],t,nn=='N',c))
# ER
o=['erDiagram']
for p,ch,opt,c in rels:
    o.append(f'  {p} ||--{"o{" if True else ""} {ch} : "{c}"' if not opt else f'  {p} |o--o{{ {ch} : "{c}"')
for t,cols in T.items():
    o.append(f'  {t} {{'); o.append('    int id PK')
    for c,tp,nn,note in cols:
        k=' FK' if note.startswith('FK') else (' UK' if note=='único' else '')
        o.append(f'    {tp.split("(")[0] if not tp.startswith("numeric") else "numeric"} {c}{k}')
    o.append('  }')
open('../mmd/er-12-diagrama-entidad-relacion.mmd','w').write('\n'.join(o)+'\n')
# Class
o=['classDiagram']
for t,cols in T.items():
    o.append(f'  class {cls(t)} {{'); o.append('    +Id int')
    for c,tp,nn,note in cols:
        o.append(f'    +{camel(c)} {ct(tp)}{"?" if nn=="N" else ""}')
    o.append('  }')
for p,ch,opt,c in rels:
    o.append(f'  {cls(p)} "{"0..1" if opt else "1"}" --> "0..*" {cls(ch)}')
open('../mmd/clases-11-diagrama-de-clases.mmd','w').write('\n'.join(o)+'\n')
# DDL
o=['-- BORRADOR de DDL generado desde el diccionario de datos del PDF vigente (oficial-h13). No ejecutado.','-- Tipos y obligatoriedad: "Tipos y obligatoriedad" del documento. Las claves foráneas se agregan al final.','']
fk=[]
for t,cols in T.items():
    o.append(f'CREATE TABLE {t} (')
    L=['  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY']
    for c,tp,nn,note in cols:
        L.append(f'  {c} {tp}{" NOT NULL" if nn=="NN" else ""}{" UNIQUE" if note=="único" else ""}')
        if note.startswith('FK '): fk.append(f'ALTER TABLE {t} ADD CONSTRAINT fk_{t}_{c} FOREIGN KEY ({c}) REFERENCES {note[3:]}(id);')
    if t=='user_module_permissions': L.append('  UNIQUE (user_id, module_code)')
    o.append(',\n'.join(L)); o.append(');')
o.append(''); o+=fk
o+=['','-- Reglas del documento como restricciones (propuesta):',
"ALTER TABLE cash_movements ADD CONSTRAINT ck_cash_channel CHECK (channel IN ('efectivo','banco'));",
"ALTER TABLE cash_movements ADD CONSTRAINT ck_cash_bank CHECK ((channel='banco') = (bank_account_id IS NOT NULL));",
"ALTER TABLE monthly_fees ADD CONSTRAINT ck_fee_status CHECK (status IN ('pendiente','pagada'));",
"ALTER TABLE resident_account_entries ADD CONSTRAINT ck_entry_type CHECK (entry_type IN ('cargo','pago'));",
"ALTER TABLE monthly_fees ADD CONSTRAINT ck_fee_concept CHECK (concept_type IN ('cuota','deposito','inscripcion','interes','otro'));",
"ALTER TABLE business_units ADD CONSTRAINT ck_unit_type CHECK (unit_type IN ('residencia','kiosco'));",
"ALTER TABLE tax_services ADD CONSTRAINT ck_service_type CHECK (service_type IN ('impuesto','servicio'));",
'ALTER TABLE payment_applications ADD CONSTRAINT ck_applied_pos CHECK (applied_amount > 0);',
'CREATE UNIQUE INDEX ux_bed_current_assignment ON bed_assignments(bed_id) WHERE end_date IS NULL;',
'CREATE UNIQUE INDEX ux_resident_current_assignment ON bed_assignments(resident_id) WHERE end_date IS NULL;',
'CREATE UNIQUE INDEX ux_fee_resident_period_cuota ON monthly_fees(resident_id, period) WHERE concept_type = \'cuota\';',
'-- audit_log solo admite altas: no se modifica ni se borra (RNF03 y trazabilidad).',"CREATE FUNCTION audit_log_inmutable() RETURNS trigger AS $$ BEGIN RAISE EXCEPTION 'audit_log es de solo agregado'; END; $$ LANGUAGE plpgsql;",'CREATE TRIGGER trg_audit_log_inmutable BEFORE UPDATE OR DELETE ON audit_log FOR EACH ROW EXECUTE FUNCTION audit_log_inmutable();','CREATE INDEX ix_audit_log_fecha ON audit_log(action_at);','CREATE INDEX ix_audit_log_tabla ON audit_log(table_name, record_id);','-- La suma de payment_applications de un movimiento no supera su importe: regla de servicio (y trigger opcional), no CHECK.']
open('../ddl-borrador.sql','w').write('\n'.join(o)+'\n')
print(len(T))

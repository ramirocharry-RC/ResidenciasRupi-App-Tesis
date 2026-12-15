-- Pone al día una base creada con el schema.sql inicial: lo que el esquema sumó hasta el 13/12 (tabla de sesiones cerradas,
-- índices únicos y restricciones de integridad). Idempotente. Antes de crear cada regla cuenta los datos que la violan:
-- si hay, corta con tabla, regla y cantidad de filas (la regla vale también para los datos que ya existen: no se usa NOT VALID).
CREATE TABLE IF NOT EXISTS revoked_tokens (
  jti varchar(36) PRIMARY KEY,
  expires_at timestamp NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_revoked_tokens_vence ON revoked_tokens(expires_at);

DO $migracion$
DECLARE
  r record;
  n bigint;
  existe boolean;
BEGIN
  FOR r IN SELECT * FROM (VALUES
    -- tipo, tabla, nombre, expresión (condición del CHECK o columnas que no pueden repetirse), instrucción, regla en palabras
    ('check', 'cash_movements', 'ck_cash_amount_pos', 'amount > 0',
      'ALTER TABLE cash_movements ADD CONSTRAINT ck_cash_amount_pos CHECK (amount > 0)', 'el importe del movimiento de caja debe ser mayor a 0'),
    ('check', 'cash_movements', 'ck_cash_voided', 'is_voided = (voided_at IS NOT NULL AND voided_by IS NOT NULL) AND (is_voided OR (voided_at IS NULL AND voided_by IS NULL))',
      'ALTER TABLE cash_movements ADD CONSTRAINT ck_cash_voided CHECK (is_voided = (voided_at IS NOT NULL AND voided_by IS NOT NULL) AND (is_voided OR (voided_at IS NULL AND voided_by IS NULL)))',
      'un movimiento anulado debe tener fecha y usuario de anulación, y uno vigente no'),
    ('check', 'residents', 'ck_resident_fee_nonneg', 'monthly_fee_amount >= 0',
      'ALTER TABLE residents ADD CONSTRAINT ck_resident_fee_nonneg CHECK (monthly_fee_amount >= 0)', 'la cuota mensual del residente no puede ser negativa'),
    ('check', 'monthly_fees', 'ck_fee_amount_nonneg', 'amount >= 0',
      'ALTER TABLE monthly_fees ADD CONSTRAINT ck_fee_amount_nonneg CHECK (amount >= 0)', 'el importe de la cuota no puede ser negativo'),
    ('check', 'monthly_fees', 'ck_fee_due_after_period', 'due_date >= period',
      'ALTER TABLE monthly_fees ADD CONSTRAINT ck_fee_due_after_period CHECK (due_date >= period)', 'el vencimiento de la cuota no puede ser anterior a su período'),
    ('check', 'resident_account_entries', 'ck_entry_amount_pos', 'amount > 0',
      'ALTER TABLE resident_account_entries ADD CONSTRAINT ck_entry_amount_pos CHECK (amount > 0)', 'el importe del asiento de la cuenta corriente debe ser mayor a 0'),
    ('check', 'tax_service_charges', 'ck_charge_amounts', 'amount >= 0 AND (paid_amount IS NULL OR paid_amount >= 0)',
      'ALTER TABLE tax_service_charges ADD CONSTRAINT ck_charge_amounts CHECK (amount >= 0 AND (paid_amount IS NULL OR paid_amount >= 0))', 'los importes de impuestos y servicios no pueden ser negativos'),
    ('check', 'bed_assignments', 'ck_assignment_dates', 'end_date IS NULL OR end_date >= start_date',
      'ALTER TABLE bed_assignments ADD CONSTRAINT ck_assignment_dates CHECK (end_date IS NULL OR end_date >= start_date)', 'la asignación de cama no puede terminar antes de empezar'),
    ('check', 'bed_reservations', 'ck_reservation_year', 'reservation_year BETWEEN 2000 AND 2100',
      'ALTER TABLE bed_reservations ADD CONSTRAINT ck_reservation_year CHECK (reservation_year BETWEEN 2000 AND 2100)', 'el año de la reserva debe estar entre 2000 y 2100'),
    ('check', 'currencies', 'ck_currency_code_upper', 'code = upper(code)',
      'ALTER TABLE currencies ADD CONSTRAINT ck_currency_code_upper CHECK (code = upper(code))', 'el código de la moneda debe estar en mayúsculas'),
    ('check', 'users', 'ck_user_name_format', 'char_length(user_name) BETWEEN 1 AND 20 AND user_name = btrim(user_name)',
      'ALTER TABLE users ADD CONSTRAINT ck_user_name_format CHECK (char_length(user_name) BETWEEN 1 AND 20 AND user_name = btrim(user_name))',
      'el usuario debe tener de 1 a 20 caracteres y sin espacios en los bordes'),
    ('unique', 'rooms', 'uq_room_number_per_unit', 'business_unit_id, number',
      'ALTER TABLE rooms ADD CONSTRAINT uq_room_number_per_unit UNIQUE (business_unit_id, number)', 'no puede haber dos habitaciones con el mismo número en una residencia'),
    ('unique', 'beds', 'uq_bed_number_per_room', 'room_id, number',
      'ALTER TABLE beds ADD CONSTRAINT uq_bed_number_per_room UNIQUE (room_id, number)', 'no puede haber dos camas con el mismo número en una habitación'),
    ('unique', 'payment_applications', 'uq_payment_application', 'cash_movement_id, monthly_fee_id',
      'ALTER TABLE payment_applications ADD CONSTRAINT uq_payment_application UNIQUE (cash_movement_id, monthly_fee_id)', 'un pago no puede aplicarse dos veces a la misma cuota'),
    ('index', 'users', 'ux_users_user_name_lower', 'lower(user_name)',
      'CREATE UNIQUE INDEX ux_users_user_name_lower ON users (lower(user_name))', 'el usuario es único sin distinguir mayúsculas'),
    ('index', 'cash_operation_groups', 'uq_cash_group_name', 'lower(btrim(name))',
      'CREATE UNIQUE INDEX uq_cash_group_name ON cash_operation_groups (lower(btrim(name)))', 'el nombre del grupo es único sin distinguir mayúsculas'),
    ('index', 'cash_operations', 'uq_cash_operation_name', 'lower(btrim(name))',
      'CREATE UNIQUE INDEX uq_cash_operation_name ON cash_operations (lower(btrim(name)))', 'el nombre de la operación es único sin distinguir mayúsculas'),
    ('index', 'bank_accounts', 'uq_bank_account_name', 'lower(btrim(name))',
      'CREATE UNIQUE INDEX uq_bank_account_name ON bank_accounts (lower(btrim(name)))', 'el nombre de la cuenta bancaria es único sin distinguir mayúsculas')
  ) AS v(tipo, tabla, nombre, expresion, instruccion, regla) LOOP
    IF r.tipo = 'index' THEN
      existe := to_regclass(format('%I.%I', current_schema(), r.nombre)) IS NOT NULL;
    ELSE
      existe := EXISTS (SELECT 1 FROM pg_constraint WHERE conname = r.nombre AND conrelid = r.tabla::regclass);
    END IF;
    CONTINUE WHEN existe;

    IF r.tipo = 'check' THEN
      EXECUTE format('SELECT count(*) FROM %I WHERE NOT COALESCE(%s, true)', r.tabla, r.expresion) INTO n;
    ELSE
      EXECUTE format('SELECT COALESCE(sum(c), 0) FROM (SELECT count(*) AS c FROM %I GROUP BY %s HAVING count(*) > 1) d', r.tabla, r.expresion) INTO n;
    END IF;
    IF n > 0 THEN
      RAISE EXCEPTION 'En la tabla % hay % fila(s) que no cumplen la regla "%". Corregí esos datos y volvé a iniciar.', r.tabla, n, r.regla;
    END IF;
    EXECUTE r.instruccion;
  END LOOP;
END
$migracion$;

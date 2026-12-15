-- BORRADOR de DDL generado desde el diccionario de datos del PDF vigente (oficial-h13). No ejecutado.
-- Tipos y obligatoriedad: "Tipos y obligatoriedad" del documento. Las claves foráneas se agregan al final.

-- Búsquedas sin tildes (pena encuentra Peña): extensión de PostgreSQL disponible también en Neon (ADR-011).
CREATE EXTENSION IF NOT EXISTS unaccent;

CREATE TABLE users (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  user_name varchar(50) NOT NULL UNIQUE,
  password_hash varchar(255) NOT NULL,
  is_admin boolean NOT NULL,
  is_active boolean NOT NULL
);
CREATE TABLE user_module_permissions (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  user_id integer NOT NULL,
  module_code varchar(30) NOT NULL,
  can_view boolean NOT NULL,
  can_modify boolean NOT NULL,
  UNIQUE (user_id, module_code)
);
CREATE TABLE business_units (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  name varchar(100) NOT NULL,
  unit_type varchar(20) NOT NULL,
  is_active boolean NOT NULL
);
CREATE TABLE rooms (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  business_unit_id integer NOT NULL,
  number varchar(10) NOT NULL,
  room_type varchar(30) NOT NULL,
  gender varchar(15)
);
CREATE TABLE beds (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  room_id integer NOT NULL,
  number varchar(10) NOT NULL,
  is_active boolean NOT NULL
);
CREATE TABLE residents (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  first_name varchar(60) NOT NULL,
  last_name varchar(60) NOT NULL,
  document_number varchar(20),
  phone varchar(30),
  email varchar(120),
  monthly_fee_amount numeric(12,2) NOT NULL,
  is_active boolean NOT NULL
);
CREATE TABLE resident_notes (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  resident_id integer NOT NULL,
  note_date date NOT NULL,
  text text NOT NULL,
  is_debt_detail boolean NOT NULL,
  amount numeric(12,2)
);
CREATE TABLE bed_assignments (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  resident_id integer NOT NULL,
  bed_id integer NOT NULL,
  start_date date NOT NULL,
  end_date date
);
CREATE TABLE bed_reservations (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  resident_id integer NOT NULL,
  bed_id integer NOT NULL,
  reservation_year smallint NOT NULL,
  reservation_date date NOT NULL
);
CREATE TABLE monthly_fees (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  resident_id integer NOT NULL,
  period date NOT NULL,
  due_date date NOT NULL,
  concept varchar(80) NOT NULL,
  concept_type varchar(15) NOT NULL,
  amount numeric(12,2) NOT NULL,
  status varchar(10) NOT NULL
);
CREATE TABLE cash_operation_groups (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  name varchar(100) NOT NULL,
  is_header boolean NOT NULL,
  is_active boolean NOT NULL,
  is_income boolean NOT NULL
);
CREATE TABLE cash_operations (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  cash_operation_group_id integer NOT NULL,
  name varchar(100) NOT NULL,
  is_active boolean NOT NULL,
  is_cash boolean NOT NULL
);
CREATE TABLE currencies (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  code varchar(3) NOT NULL UNIQUE,
  name varchar(40) NOT NULL
);
CREATE TABLE bank_accounts (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  name varchar(60) NOT NULL,
  is_active boolean NOT NULL
);
CREATE TABLE cash_movements (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  business_unit_id integer NOT NULL,
  cash_operation_id integer NOT NULL,
  currency_id integer NOT NULL,
  movement_date date NOT NULL,
  channel varchar(10) NOT NULL,
  bank_account_id integer,
  amount numeric(12,2) NOT NULL,
  receipt_number varchar(20),
  paid_to varchar(100),
  is_voided boolean NOT NULL,
  voided_at timestamp,
  voided_by integer,
  observations text
);
CREATE TABLE resident_account_entries (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  resident_id integer NOT NULL,
  monthly_fee_id integer,
  cash_movement_id integer,
  entry_date date NOT NULL,
  concept varchar(80) NOT NULL,
  entry_type varchar(10) NOT NULL,
  amount numeric(12,2) NOT NULL
);
CREATE TABLE payment_applications (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  cash_movement_id integer NOT NULL,
  monthly_fee_id integer NOT NULL,
  applied_amount numeric(12,2) NOT NULL
);
CREATE TABLE tax_services (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  business_unit_id integer NOT NULL,
  name varchar(100) NOT NULL,
  service_type varchar(10) NOT NULL,
  is_active boolean NOT NULL
);
CREATE TABLE tax_service_charges (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  tax_service_id integer NOT NULL,
  cash_movement_id integer,
  period date NOT NULL,
  due_date date NOT NULL,
  amount numeric(12,2) NOT NULL,
  paid_amount numeric(12,2),
  paid_date date
);
CREATE TABLE audit_log (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  user_id integer NOT NULL,
  action_at timestamp NOT NULL,
  action varchar(20) NOT NULL,
  table_name varchar(60) NOT NULL,
  record_id integer NOT NULL,
  business_unit_id integer,
  detail text
);
CREATE TABLE employees (
  id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  first_name varchar(60) NOT NULL,
  last_name varchar(60) NOT NULL,
  document_number varchar(20),
  phone varchar(30),
  position varchar(60),
  is_active boolean NOT NULL
);

ALTER TABLE user_module_permissions ADD CONSTRAINT fk_user_module_permissions_user_id FOREIGN KEY (user_id) REFERENCES users(id);
ALTER TABLE rooms ADD CONSTRAINT fk_rooms_business_unit_id FOREIGN KEY (business_unit_id) REFERENCES business_units(id);
ALTER TABLE beds ADD CONSTRAINT fk_beds_room_id FOREIGN KEY (room_id) REFERENCES rooms(id);
ALTER TABLE resident_notes ADD CONSTRAINT fk_resident_notes_resident_id FOREIGN KEY (resident_id) REFERENCES residents(id);
ALTER TABLE bed_assignments ADD CONSTRAINT fk_bed_assignments_resident_id FOREIGN KEY (resident_id) REFERENCES residents(id);
ALTER TABLE bed_assignments ADD CONSTRAINT fk_bed_assignments_bed_id FOREIGN KEY (bed_id) REFERENCES beds(id);
ALTER TABLE bed_reservations ADD CONSTRAINT fk_bed_reservations_resident_id FOREIGN KEY (resident_id) REFERENCES residents(id);
ALTER TABLE bed_reservations ADD CONSTRAINT fk_bed_reservations_bed_id FOREIGN KEY (bed_id) REFERENCES beds(id);
ALTER TABLE monthly_fees ADD CONSTRAINT fk_monthly_fees_resident_id FOREIGN KEY (resident_id) REFERENCES residents(id);
ALTER TABLE cash_operations ADD CONSTRAINT fk_cash_operations_cash_operation_group_id FOREIGN KEY (cash_operation_group_id) REFERENCES cash_operation_groups(id);
ALTER TABLE cash_movements ADD CONSTRAINT fk_cash_movements_business_unit_id FOREIGN KEY (business_unit_id) REFERENCES business_units(id);
ALTER TABLE cash_movements ADD CONSTRAINT fk_cash_movements_cash_operation_id FOREIGN KEY (cash_operation_id) REFERENCES cash_operations(id);
ALTER TABLE cash_movements ADD CONSTRAINT fk_cash_movements_currency_id FOREIGN KEY (currency_id) REFERENCES currencies(id);
ALTER TABLE cash_movements ADD CONSTRAINT fk_cash_movements_bank_account_id FOREIGN KEY (bank_account_id) REFERENCES bank_accounts(id);
ALTER TABLE cash_movements ADD CONSTRAINT fk_cash_movements_voided_by FOREIGN KEY (voided_by) REFERENCES users(id);
ALTER TABLE resident_account_entries ADD CONSTRAINT fk_resident_account_entries_resident_id FOREIGN KEY (resident_id) REFERENCES residents(id);
ALTER TABLE resident_account_entries ADD CONSTRAINT fk_resident_account_entries_monthly_fee_id FOREIGN KEY (monthly_fee_id) REFERENCES monthly_fees(id);
ALTER TABLE resident_account_entries ADD CONSTRAINT fk_resident_account_entries_cash_movement_id FOREIGN KEY (cash_movement_id) REFERENCES cash_movements(id);
ALTER TABLE payment_applications ADD CONSTRAINT fk_payment_applications_cash_movement_id FOREIGN KEY (cash_movement_id) REFERENCES cash_movements(id);
ALTER TABLE payment_applications ADD CONSTRAINT fk_payment_applications_monthly_fee_id FOREIGN KEY (monthly_fee_id) REFERENCES monthly_fees(id);
ALTER TABLE tax_services ADD CONSTRAINT fk_tax_services_business_unit_id FOREIGN KEY (business_unit_id) REFERENCES business_units(id);
ALTER TABLE tax_service_charges ADD CONSTRAINT fk_tax_service_charges_tax_service_id FOREIGN KEY (tax_service_id) REFERENCES tax_services(id);
ALTER TABLE tax_service_charges ADD CONSTRAINT fk_tax_service_charges_cash_movement_id FOREIGN KEY (cash_movement_id) REFERENCES cash_movements(id);
ALTER TABLE audit_log ADD CONSTRAINT fk_audit_log_user_id FOREIGN KEY (user_id) REFERENCES users(id);
ALTER TABLE audit_log ADD CONSTRAINT fk_audit_log_business_unit_id FOREIGN KEY (business_unit_id) REFERENCES business_units(id);

-- Reglas del documento como restricciones (propuesta):
ALTER TABLE cash_movements ADD CONSTRAINT ck_cash_channel CHECK (channel IN ('efectivo','banco'));
ALTER TABLE cash_movements ADD CONSTRAINT ck_cash_bank CHECK ((channel='banco') = (bank_account_id IS NOT NULL));
ALTER TABLE monthly_fees ADD CONSTRAINT ck_fee_status CHECK (status IN ('pendiente','pagada'));
ALTER TABLE resident_account_entries ADD CONSTRAINT ck_entry_type CHECK (entry_type IN ('cargo','pago'));
ALTER TABLE monthly_fees ADD CONSTRAINT ck_fee_concept CHECK (concept_type IN ('cuota','deposito','inscripcion','interes','otro'));
ALTER TABLE business_units ADD CONSTRAINT ck_unit_type CHECK (unit_type IN ('residencia','kiosco'));
ALTER TABLE tax_services ADD CONSTRAINT ck_service_type CHECK (service_type IN ('impuesto','servicio'));
ALTER TABLE payment_applications ADD CONSTRAINT ck_applied_pos CHECK (applied_amount > 0);
-- El nombre de usuario es único sin distinguir mayúsculas (ADMIN_TEST = admin_test). Decisión deducida 13/12.
CREATE UNIQUE INDEX ux_users_user_name_lower ON users (lower(user_name));
CREATE UNIQUE INDEX ux_bed_current_assignment ON bed_assignments(bed_id) WHERE end_date IS NULL;
CREATE UNIQUE INDEX ux_resident_current_assignment ON bed_assignments(resident_id) WHERE end_date IS NULL;
CREATE UNIQUE INDEX ux_fee_resident_period_cuota ON monthly_fees(resident_id, period) WHERE concept_type = 'cuota';
-- audit_log solo admite altas: no se modifica ni se borra (RNF03 y trazabilidad).
CREATE FUNCTION audit_log_inmutable() RETURNS trigger AS $$ BEGIN RAISE EXCEPTION 'audit_log es de solo agregado'; END; $$ LANGUAGE plpgsql;
CREATE TRIGGER trg_audit_log_inmutable BEFORE UPDATE OR DELETE ON audit_log FOR EACH ROW EXECUTE FUNCTION audit_log_inmutable();
CREATE INDEX ix_audit_log_fecha ON audit_log(action_at);
CREATE INDEX ix_audit_log_tabla ON audit_log(table_name, record_id);
-- La suma de payment_applications de un movimiento no supera su importe: regla de servicio (y trigger opcional), no CHECK.

-- Restricciones de integridad (Deducido de las reglas del negocio y buenas prácticas; la base es la última defensa).
ALTER TABLE cash_movements ADD CONSTRAINT ck_cash_amount_pos CHECK (amount > 0);
ALTER TABLE cash_movements ADD CONSTRAINT ck_cash_voided CHECK (is_voided = (voided_at IS NOT NULL AND voided_by IS NOT NULL) AND (is_voided OR (voided_at IS NULL AND voided_by IS NULL)));
ALTER TABLE residents ADD CONSTRAINT ck_resident_fee_nonneg CHECK (monthly_fee_amount >= 0);
ALTER TABLE monthly_fees ADD CONSTRAINT ck_fee_amount_nonneg CHECK (amount >= 0);
ALTER TABLE monthly_fees ADD CONSTRAINT ck_fee_due_after_period CHECK (due_date >= period);
ALTER TABLE resident_account_entries ADD CONSTRAINT ck_entry_amount_pos CHECK (amount > 0);
ALTER TABLE tax_service_charges ADD CONSTRAINT ck_charge_amounts CHECK (amount >= 0 AND (paid_amount IS NULL OR paid_amount >= 0));
ALTER TABLE bed_assignments ADD CONSTRAINT ck_assignment_dates CHECK (end_date IS NULL OR end_date >= start_date);
ALTER TABLE bed_reservations ADD CONSTRAINT ck_reservation_year CHECK (reservation_year BETWEEN 2000 AND 2100);
ALTER TABLE rooms ADD CONSTRAINT uq_room_number_per_unit UNIQUE (business_unit_id, number);
ALTER TABLE beds ADD CONSTRAINT uq_bed_number_per_room UNIQUE (room_id, number);
ALTER TABLE currencies ADD CONSTRAINT ck_currency_code_upper CHECK (code = upper(code));
ALTER TABLE users ADD CONSTRAINT ck_user_name_format CHECK (char_length(user_name) BETWEEN 1 AND 20 AND user_name = btrim(user_name));
ALTER TABLE payment_applications ADD CONSTRAINT uq_payment_application UNIQUE (cash_movement_id, monthly_fee_id);

-- Soporte de seguridad (no es una entidad del negocio): sesiones cerradas. Al salir, el jti del token se
-- registra hasta que vence, así el servidor lo rechaza aunque todavía no haya caducado (OWASP ASVS 3.3.1).
CREATE TABLE revoked_tokens (
  jti varchar(36) PRIMARY KEY,
  expires_at timestamp NOT NULL
);
CREATE INDEX ix_revoked_tokens_vence ON revoked_tokens(expires_at);
-- Nombres únicos sin distinguir mayúsculas (decisión de Ramiro 13/12, HU17): grupos, operaciones y cuentas bancarias.
CREATE UNIQUE INDEX uq_cash_group_name ON cash_operation_groups (lower(btrim(name)));
CREATE UNIQUE INDEX uq_cash_operation_name ON cash_operations (lower(btrim(name)));
CREATE UNIQUE INDEX uq_bank_account_name ON bank_accounts (lower(btrim(name)));

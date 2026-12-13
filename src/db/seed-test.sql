-- Datos de prueba INVENTADOS para tests y desarrollo. Nunca datos reales de residentes (AGENTS.md).
-- Se carga sobre schema.sql en una base vacía de prueba. password_hash es un valor de relleno, no una contraseña real.
INSERT INTO users(user_name,password_hash,is_admin,is_active) VALUES ('admin-test','HASH_DE_PRUEBA_ADMIN',true,true),('caja-test','HASH_DE_PRUEBA_CAJA',false,true),('inactivo-test','HASH_DE_PRUEBA_X',false,false);
INSERT INTO user_module_permissions(user_id,module_code,can_view,can_modify) VALUES (2,'caja',true,false),(2,'informes',true,false);
INSERT INTO business_units(name,unit_type,is_active) VALUES ('Residencia demo 1','residencia',true),('Residencia demo 2','residencia',true),('Kiosco demo','kiosco',true),('Residencia demo cerrada','residencia',false);
INSERT INTO rooms(business_unit_id,number,room_type,gender) VALUES (1,'H1','doble','femenino'),(1,'H2','cuádruple','femenino'),(2,'H1','triple','masculino');
INSERT INTO beds(room_id,number,is_active) VALUES (1,'C1',true),(1,'C2',true),(2,'C1',true),(2,'C2',true),(2,'C3',true),(2,'C4',true),(3,'C1',true),(3,'C2',true);
INSERT INTO residents(first_name,last_name,document_number,monthly_fee_amount,is_active) VALUES ('Residente','Demo Uno','DOC-TEST-1',300.00,true),('Residente','Demo Dos','DOC-TEST-2',300.00,true),('Residente','Demo Tres','DOC-TEST-3',350.00,true),('Residente','Demo Baja','DOC-TEST-4',300.00,false),('Residente','Demo Reserva',NULL,300.00,true);
INSERT INTO bed_assignments(resident_id,bed_id,start_date,end_date) VALUES (1,3,'2027-03-01',NULL),(2,4,'2027-03-01',NULL),(3,7,'2027-03-01',NULL),(4,5,'2026-03-01','2026-12-31');
INSERT INTO bed_reservations(resident_id,bed_id,reservation_year,reservation_date) VALUES (5,6,2027,'2026-11-15');
INSERT INTO cash_operation_groups(name,is_header,is_active,is_income) VALUES ('Cobranzas',false,true,true),('Mantenimiento',false,true,false);
INSERT INTO cash_operations(cash_operation_group_id,name,is_active,is_cash) VALUES (1,'Cobranza cuota',true,true),(2,'Compra de insumos',true,true);
INSERT INTO currencies(code,name) VALUES ('ARS','Peso argentino');
INSERT INTO bank_accounts(name,is_active) VALUES ('Cuenta Banco A',true),('Cuenta Banco B',false);
INSERT INTO monthly_fees(resident_id,period,due_date,concept,concept_type,amount,status) VALUES (1,'2027-03-01','2027-03-10','Alquiler mensual / Marzo','cuota',300.00,'pendiente'),(2,'2027-03-01','2027-03-10','Alquiler mensual / Marzo','cuota',300.00,'pagada'),(3,'2027-03-01','2027-03-10','Alquiler mensual / Marzo','cuota',350.00,'pendiente');
INSERT INTO cash_movements(business_unit_id,cash_operation_id,currency_id,movement_date,is_income,channel,bank_account_id,amount,receipt_number,paid_to,is_voided) VALUES (1,1,1,'2027-03-05',false,'efectivo',NULL,300.00,'15',NULL,false),(1,2,1,'2027-03-06',false,'efectivo',NULL,80.00,'16','Proveedor demo',false),(1,1,1,'2027-03-07',false,'banco',1,200.00,NULL,NULL,false);
INSERT INTO resident_account_entries(resident_id,monthly_fee_id,cash_movement_id,entry_date,concept,entry_type,amount) VALUES (1,1,NULL,'2027-03-01','Alquiler mensual / Marzo','cargo',300.00),(2,2,NULL,'2027-03-01','Alquiler mensual / Marzo','cargo',300.00),(2,NULL,1,'2027-03-05','Cobranza planilla 15','pago',300.00);
INSERT INTO payment_applications(cash_movement_id,monthly_fee_id,applied_amount) VALUES (1,2,300.00);
INSERT INTO tax_services(business_unit_id,name,service_type,is_active) VALUES (1,'Luz demo','servicio',true),(1,'Impuesto demo','impuesto',true);
INSERT INTO tax_service_charges(tax_service_id,cash_movement_id,period,due_date,amount,paid_amount,paid_date) VALUES (1,NULL,'2027-03-01','2027-03-20',120.00,NULL,NULL);
INSERT INTO employees(first_name,last_name,position,is_active) VALUES ('Empleado','Demo','Mantenimiento',true);
INSERT INTO audit_log(user_id,action_at,action,table_name,record_id,business_unit_id,detail) VALUES (1,'2027-03-06 10:15:00','anular','cash_movements',2,1,'{"antes":{"is_voided":false},"despues":{"is_voided":true}}');

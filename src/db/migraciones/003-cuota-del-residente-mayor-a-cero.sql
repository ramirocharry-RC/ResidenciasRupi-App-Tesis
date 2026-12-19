-- Decidido 18/12: la cuota mensual del residente es mayor a 0 (antes se aceptaba 0 o más).
-- Reemplaza ck_resident_fee_nonneg (>= 0) por ck_resident_fee_pos (> 0). Idempotente.
-- Si hay residentes con cuota 0 NO los corrige en silencio: corta con tabla, regla y cantidad de filas (ADR-011) para que se les cargue su valor real.
DO $migracion$
DECLARE
  n bigint;
BEGIN
  IF EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'ck_resident_fee_pos' AND conrelid = 'residents'::regclass) THEN
    ALTER TABLE residents DROP CONSTRAINT IF EXISTS ck_resident_fee_nonneg;
    RETURN;
  END IF;
  SELECT count(*) INTO n FROM residents WHERE NOT COALESCE(monthly_fee_amount > 0, true);
  IF n > 0 THEN
    RAISE EXCEPTION 'En la tabla residents hay % fila(s) que no cumplen la regla "la cuota mensual del residente debe ser mayor a 0". Corregí esos datos y volvé a iniciar.', n;
  END IF;
  ALTER TABLE residents DROP CONSTRAINT IF EXISTS ck_resident_fee_nonneg;
  ALTER TABLE residents ADD CONSTRAINT ck_resident_fee_pos CHECK (monthly_fee_amount > 0);
END
$migracion$;

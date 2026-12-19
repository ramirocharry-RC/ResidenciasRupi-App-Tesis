/**
 * Mensaje específico del valor de la cuota de un residente (alta y edición), el mismo criterio que «Cuota nueva» de las cuotas en bloque:
 * obligatorio, solo números con coma o punto, hasta 2 decimales, tope de numeric(12,2) y mayor a 0. null si el valor es válido.
 */
export function mensajeDeCuota(valor: unknown): string | null {
  const v = String(valor ?? '').trim();
  if (v === '') return 'Ingresá el valor de la cuota';
  if (/^-\s*\d+([.,]\d+)?$/.test(v)) return 'El valor de la cuota debe ser mayor a 0';
  if (!/^[\d.,]+$/.test(v) || (v.match(/[.,]/g) ?? []).length > 1) return 'Ingresá solo números, con coma o punto para los decimales y sin separador de miles (ej. 300,50)';
  if (/[.,]\d{3,}$/.test(v)) return 'El valor de la cuota admite hasta 2 decimales';
  if (!/^\d{1,10}([.,]\d{1,2})?$/.test(v)) return 'El valor de la cuota no puede superar 9.999.999.999,99';
  if (Number(v.replace(',', '.')) <= 0) return 'El valor de la cuota debe ser mayor a 0';
  return null;
}

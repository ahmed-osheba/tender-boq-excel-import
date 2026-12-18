// Numbers always use western digits for clarity in BOQs (same rule as the full product).
const nf = new Intl.NumberFormat('en-US', { maximumFractionDigits: 3 })
export const qty = (v: number | null | undefined) => (v === null || v === undefined ? '—' : nf.format(v))
export const pct = (v: number) => `${Math.round(v * 100)}%`
export const fileSize = (bytes: number) =>
  bytes < 1024 * 1024 ? `${Math.max(1, Math.round(bytes / 1024))} ك.ب` : `${(bytes / 1024 / 1024).toFixed(1)} م.ب`

/** Confidence of one column match → badge tone and wording. */
export function confTone(score: number | undefined, mapped: boolean): { cls: string; text: string } {
  if (!mapped) return { cls: 'none', text: 'غير محدد' }
  if (score === undefined || score === 0) return { cls: 'lo', text: 'اختيار يدوي' }
  if (score >= 0.95) return { cls: 'hi', text: 'تطابق تام' }
  if (score >= 0.6) return { cls: 'mid', text: 'تطابق جزئي' }
  return { cls: 'lo', text: 'غير مؤكد' }
}

/** Arabic plural-aware count for the summary line: «بند واحد»، «بندان»، «3 بنود»، «11 بندًا». */
export function count(n: number, one: string, two: string, few: string, many: string) {
  if (n === 1) return one
  if (n === 2) return two
  if (n >= 3 && n <= 10) return `${n} ${few}`
  return `${n} ${many}`
}

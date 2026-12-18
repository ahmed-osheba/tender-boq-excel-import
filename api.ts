export type Field = 'itemNo' | 'description' | 'unit' | 'quantity' | 'unitPrice' | 'total'
export type ColumnMapping = Record<Field, number | null>
export type RowStatus = 'Valid' | 'Warning' | 'Section' | 'Skipped'
export type RowFlag = { code: string; message: string }
export type PreviewRow = {
  row: number; status: RowStatus; itemNo: string | null; description: string; unit: string | null
  quantityText: string | null; quantity: number | null; flags: RowFlag[]
}
export type Counters = { valid: number; warnings: number; sections: number; skipped: number; items: number }
export type Column = { number: number; letter: string; header: string; sample: string | null }
export type SheetInfo = { name: string; rowCount: number; columnCount: number; looksLikeBoq: boolean; confidence: number }
export type Analysis = {
  sheet: string; headerRow: number; autoDetected: boolean; confidence: number
  fieldConfidence: Partial<Record<Field, number>>; mapping: ColumnMapping; columns: Column[]
  rows: PreviewRow[]; counters: Counters; notes: string[]
}
export type Upload = { uploadId: string; fileName: string; sizeBytes: number; sheets: SheetInfo[]; analysis: Analysis }
export type Tender = { id: string; code: string; name: string; ownerEntity: string }
export type ImportSummary = {
  importId: string; tenderCode: string; tenderName: string; fileName: string; sheet: string
  itemsImported: number; sectionsImported: number; warnings: number; skipped: number
  units: { unit: string; lines: number }[]; importedAt: string
}
export type SampleKey = 'arabic' | 'english'

export const MAX_BYTES = 5 * 1024 * 1024

/** Error with the server's Arabic message (RFC 7807 problem details). */
export class ApiError extends Error {
  constructor(message: string, public fields: Record<string, string[]> = {}) { super(message) }
}

async function request<T>(url: string, init?: RequestInit): Promise<T> {
  let res: Response
  try {
    res = await fetch(url, init)
  } catch {
    throw new ApiError('تعذّر الاتصال بالخادم. تأكد أن الـ API يعمل ثم حاول مرة أخرى')
  }
  if (res.ok) return res.json() as Promise<T>
  const p = await res.json().catch(() => ({}))
  const fields: Record<string, string[]> = p.errors ?? {}
  const first = Object.values(fields)[0]?.[0]
  throw new ApiError(first ?? p.title ?? 'حدث خطأ غير متوقع، حاول مرة أخرى', fields)
}

const json = (body: unknown): RequestInit => ({ method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) })

/** Same rules as the API, checked before uploading so the user gets the answer instantly. */
export function checkFile(f: File): string | null {
  if (!f.name.toLowerCase().endsWith('.xlsx')) return 'الملف لازم يكون Excel بصيغة ‎.xlsx (افتح ملفات xls أو csv في Excel واحفظها بصيغة xlsx)'
  if (f.size > MAX_BYTES) return 'حجم الملف أكبر من 5 ميجابايت'
  if (f.size === 0) return 'الملف فارغ'
  return null
}

export const api = {
  tenders: () => request<Tender[]>('/api/lookups/tenders'),
  upload: (file: File) => {
    const form = new FormData()
    form.append('file', file)
    return request<Upload>('/api/boq/uploads', { method: 'POST', body: form })
  },
  uploadSample: (key: SampleKey) => request<Upload>(`/api/boq/uploads/samples/${key}`, { method: 'POST' }),
  preview: (uploadId: string, body: { sheet: string; headerRow?: number | null; mapping?: ColumnMapping | null }) =>
    request<Analysis>(`/api/boq/uploads/${uploadId}/preview`, json(body)),
  confirm: (uploadId: string, body: { tenderId: string; sheet: string; headerRow: number; mapping: ColumnMapping }) =>
    request<ImportSummary>(`/api/boq/uploads/${uploadId}/confirm`, json(body)),
  sampleUrl: (key: SampleKey) => `/api/boq/samples/${key}`,
}

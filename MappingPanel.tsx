import { useEffect, useState } from 'react'
import { Columns3, Info, TriangleAlert, WandSparkles } from 'lucide-react'
import type { Analysis, ColumnMapping, Field } from '../lib/api'
import { confTone, pct } from '../lib/format'

export const FIELDS: { key: Field; label: string; required?: boolean; note?: string }[] = [
  { key: 'description', label: 'وصف البند', required: true },
  { key: 'quantity', label: 'الكمية', required: true },
  { key: 'unit', label: 'الوحدة' },
  { key: 'itemNo', label: 'رقم البند' },
  { key: 'unitPrice', label: 'سعر الوحدة', note: 'للتعرف فقط — الأسعار لا تُستورد' },
  { key: 'total', label: 'الإجمالي', note: 'للتعرف فقط — الأسعار لا تُستورد' },
]

type Props = {
  analysis: Analysis
  busy: boolean
  error: string | null
  onMapping: (m: ColumnMapping) => void
  onHeaderRow: (row: number) => void
  onRedetect: () => void
}

/** The detected mapping as editable dropdowns; every change re-parses the sheet on the server. */
export function MappingPanel({ analysis: a, busy, error, onMapping, onHeaderRow, onRedetect }: Props) {
  const [header, setHeader] = useState(String(a.headerRow))
  useEffect(() => setHeader(String(a.headerRow)), [a.headerRow, a.sheet])

  const set = (field: Field, col: number | null) => {
    const next: ColumnMapping = { ...a.mapping, [field]: col }
    // one column feeds one field: choosing a column already in use moves it here
    if (col !== null) for (const f of FIELDS) if (f.key !== field && next[f.key] === col) next[f.key] = null
    onMapping(next)
  }
  const commitHeader = () => {
    const n = Number(header)
    if (Number.isInteger(n) && n >= 1 && n !== a.headerRow) onHeaderRow(n)
    else setHeader(String(a.headerRow))
  }
  const confidence = Math.round(a.confidence * 100)

  return (
    <aside className="card">
      <div className="card-head">
        <div>
          <h3><Columns3 size={17} color="var(--brand)" />مطابقة الأعمدة</h3>
          <div className="small muted">{a.autoDetected ? 'اكتشفها النظام تلقائيًا — عدّل أي عمود' : 'تحديد يدوي — المعاينة تتحدث مع كل تعديل'}</div>
        </div>
        <div className="ring" style={{ ['--p' as string]: confidence }} title="درجة الثقة في المطابقة">
          <span className="num">{pct(a.confidence)}</span>
        </div>
      </div>

      <div className="card-pad" style={{ paddingTop: 14 }}>
        <div className="field">
          <label htmlFor="hdr">صف العناوين</label>
          <div className="row" style={{ gap: 8 }}>
            <input id="hdr" className="input sm num" style={{ width: 90, textAlign: 'center' }} inputMode="numeric" value={header} disabled={busy}
              onChange={e => setHeader(e.target.value.replace(/[^\d٠-٩]/g, '').replace(/[٠-٩]/g, d => String(d.charCodeAt(0) - 0x660)))}
              onBlur={commitHeader} onKeyDown={e => e.key === 'Enter' && commitHeader()} />
            <button className="btn sm grow" onClick={onRedetect} disabled={busy}><WandSparkles size={15} />إعادة الاكتشاف التلقائي</button>
          </div>
        </div>

        <div className="mt12">
          {FIELDS.map(f => {
            const col = a.mapping[f.key]
            const tone = confTone(a.fieldConfidence[f.key], col !== null)
            const id = `map-${f.key}`
            return (
              <div key={f.key} className="map-row">
                <label className="lab" htmlFor={id}>{f.label}{f.required && <span className="req">*</span>}</label>
                <span className={`conf ${tone.cls}`}>{tone.text}</span>
                <select id={id} className={`select sm ${col === null ? 'unset' : ''}`} value={col ?? ''} disabled={busy}
                  onChange={e => set(f.key, e.target.value ? Number(e.target.value) : null)}>
                  <option value="">— غير موجود في الملف —</option>
                  {a.columns.map(c => (
                    <option key={c.number} value={c.number}>{c.letter} · {c.header || (c.sample ? `بدون عنوان (${c.sample})` : 'بدون عنوان')}</option>
                  ))}
                </select>
                {f.note && col !== null && <span className="tiny muted" style={{ gridColumn: '1 / -1' }}>{f.note}</span>}
              </div>
            )
          })}
        </div>

        {error && <div className="alert bad mt12" role="alert"><TriangleAlert size={16} /><div className="grow">{error}</div></div>}
        {a.notes.map(n => <div key={n} className="alert warn mt12"><TriangleAlert size={16} /><div className="grow">{n}</div></div>)}
        {!error && a.notes.length === 0 && (
          <div className="alert info mt12"><Info size={16} /><div className="grow">الصفوف المدمجة أو التي بلا كمية ووحدة تُعامل كـ«قسم»، وصفوف الإجماليات لا تُستورد.</div></div>
        )}
      </div>
    </aside>
  )
}

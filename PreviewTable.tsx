import { useMemo, useState, type ReactNode } from 'react'
import { Ban, CircleCheck, Layers, SearchX, TriangleAlert } from 'lucide-react'
import type { Analysis, PreviewRow, RowStatus } from '../lib/api'
import { qty } from '../lib/format'

type Filter = 'all' | RowStatus

/** Parsed rows with their status and flags; filters let the user jump to what needs review. */
export function PreviewTable({ analysis: a, busy }: { analysis: Analysis; busy: boolean }) {
  const [filter, setFilter] = useState<Filter>('all')
  const c = a.counters
  const rows = useMemo(() => (filter === 'all' ? a.rows : a.rows.filter(r => r.status === filter)), [a.rows, filter])

  const tabs: { key: Filter; label: string; n: number }[] = [
    { key: 'all', label: 'الكل', n: a.rows.length },
    { key: 'Warning', label: 'تحذيرات', n: c.warnings },
    { key: 'Section', label: 'أقسام', n: c.sections },
    { key: 'Skipped', label: 'متجاوزة', n: c.skipped },
  ]

  return (
    <>
      <div className="kpis">
        <Kpi tone="tone-ok" icon={<CircleCheck size={20} />} value={c.valid} label="بنود سليمة" />
        <Kpi tone="tone-warn" icon={<TriangleAlert size={20} />} value={c.warnings} label="بنود عليها ملاحظات" />
        <Kpi tone="tone-brand" icon={<Layers size={20} />} value={c.sections} label="أقسام" />
        <Kpi tone="tone-muted" icon={<Ban size={20} />} value={c.skipped} label="صفوف لن تُستورد" />
      </div>

      <div className="card">
        <div className="card-head">
          <h3>معاينة البنود <span className="small muted" style={{ fontWeight: 500 }}>· شيت «{a.sheet}» · العناوين في الصف {a.headerRow}</span></h3>
          <div className="seg" role="tablist">
            {tabs.map(t => (
              <button key={t.key} role="tab" aria-selected={filter === t.key} className={filter === t.key ? 'on' : ''} onClick={() => setFilter(t.key)}>
                {t.label}<span className="c">{t.n}</span>
              </button>
            ))}
          </div>
        </div>
        <div className="table-wrap" aria-busy={busy}>
          {busy && <div className="busy-veil"><span className="spinner" /></div>}
          {rows.length === 0 ? (
            <div className="empty">
              <div className="ic"><SearchX size={26} /></div>
              <h3>{a.rows.length === 0 ? 'لا توجد صفوف تحت صف العناوين' : 'لا توجد صفوف في هذا التصنيف'}</h3>
              <p className="small">{a.rows.length === 0 ? 'حدد عمود الوصف وصف العناوين الصحيح من لوحة المطابقة.' : 'اختر «الكل» لعرض جميع الصفوف.'}</p>
            </div>
          ) : (
            <table className="t">
              <thead>
                <tr><th>الصف</th><th>م</th><th>وصف البند</th><th>الوحدة</th><th className="n">الكمية</th><th>الحالة</th></tr>
              </thead>
              <tbody>{rows.map(r => <Row key={r.row} r={r} />)}</tbody>
            </table>
          )}
        </div>
      </div>
    </>
  )
}

function Kpi({ tone, icon, value, label }: { tone: string; icon: ReactNode; value: number; label: string }) {
  return (
    <div className="card kpi">
      <div className={`ki ${tone}`}>{icon}</div>
      <div><div className="kv2">{value}</div><div className="kl">{label}</div></div>
    </div>
  )
}

function Row({ r }: { r: PreviewRow }) {
  if (r.status === 'Section') return (
    <tr className="section">
      <td className="rn">{r.row}</td><td>{r.itemNo}</td>
      <td colSpan={3}><span className="desc-txt">{r.description}</span></td>
      <td><span className="badge brand"><Layers size={12} />قسم</span></td>
    </tr>
  )
  const showRaw = r.quantityText !== null && r.quantity !== null && r.quantityText !== String(r.quantity)
  return (
    <tr className={r.status.toLowerCase()}>
      <td className="rn">{r.row}</td>
      <td className="num nowrap">{r.itemNo ?? '—'}</td>
      <td><div className="desc-txt">{r.description || <span className="muted">(بدون وصف)</span>}</div></td>
      <td className="nowrap">{r.unit ?? <span className="muted">—</span>}</td>
      <td className="n nowrap">
        {r.quantity !== null ? <b className="num">{qty(r.quantity)}</b> : r.quantityText ? <span style={{ color: 'var(--warn)' }}>{r.quantityText}</span> : <span className="muted">—</span>}
        {showRaw && <span className="raw" title="كما كُتبت في الملف">{r.quantityText}</span>}
      </td>
      <td>
        {r.status === 'Valid' && <span className="badge ok"><span className="dot" />سليم</span>}
        {r.status !== 'Valid' && (
          <div className="flags">
            {r.flags.map(f => <span key={f.code} className={`badge ${r.status === 'Skipped' ? '' : 'warn'}`}>{f.message}</span>)}
          </div>
        )}
      </td>
    </tr>
  )
}

import { Calculator, Check, FileSpreadsheet, RefreshCw } from 'lucide-react'
import type { ImportSummary } from '../lib/api'
import { count } from '../lib/format'

/** Result of the confirm call: what was imported, by unit, and where it went. */
export function ImportDone({ s, onAgain }: { s: ImportSummary; onAgain: () => void }) {
  const max = Math.max(1, ...s.units.map(u => u.lines))
  const at = new Date(s.importedAt)
  return (
    <div className="card fade-in" role="status">
      <div className="done-hero">
        <div className="big"><Check size={34} strokeWidth={2.6} /></div>
        <div className="grow">
          <h2>تم استيراد جدول الكميات</h2>
          <p className="sub mt8">
            {count(s.itemsImported, 'بند واحد', 'بندان', 'بنود', 'بندًا')} و{count(s.sectionsImported, 'قسم واحد', 'قسمان', 'أقسام', 'قسمًا')} أُضيفت إلى المنافسة <b>{s.tenderCode}</b> — {s.tenderName}.
            لم تُستورد أي أسعار؛ التسعير خطوة مستقلة.
          </p>
        </div>
        <button className="btn primary lg" onClick={onAgain}><RefreshCw size={17} />استيراد ملف آخر</button>
      </div>
      <div className="card-pad" style={{ display: 'grid', gridTemplateColumns: 'repeat(3, minmax(0, 1fr))', gap: 24 }}>
        <div>
          <div className="section-title">الأرقام</div>
          <div className="kv">
            <div>بنود مستوردة</div><div className="bold num">{s.itemsImported}</div>
            <div>أقسام</div><div className="bold num">{s.sectionsImported}</div>
            <div>بنود للمراجعة</div><div className="bold num" style={{ color: s.warnings ? 'var(--warn)' : undefined }}>{s.warnings}</div>
            <div>صفوف متجاوزة</div><div className="bold num">{s.skipped}</div>
          </div>
        </div>
        <div>
          <div className="section-title">البنود حسب الوحدة</div>
          <div className="unit-bars">
            {s.units.map(u => (
              <div key={u.unit} className="u">
                <span className="bold">{u.unit}</span>
                <div className="progress"><i style={{ width: `${(u.lines / max) * 100}%` }} /></div>
                <span className="num muted">{u.lines}</span>
              </div>
            ))}
            {s.units.length === 0 && <span className="small muted">لا توجد وحدات محددة</span>}
          </div>
        </div>
        <div>
          <div className="section-title">المصدر</div>
          <div className="kv">
            <div>الملف</div><div className="row gap6"><FileSpreadsheet size={15} color="#13854e" /><span className="ellipsis ltr">{s.fileName}</span></div>
            <div>الشيت</div><div>{s.sheet}</div>
            <div>وقت الاستيراد</div><div className="num">{at.toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' })}</div>
          </div>
          <div className="alert info mt16"><Calculator size={16} /><div className="grow">البنود التي عليها ملاحظات مُعلَّمة للمراجعة قبل التسعير.</div></div>
        </div>
      </div>
    </div>
  )
}

import { useRef, useState } from 'react'
import { CloudUpload, Download, FileSpreadsheet, Languages, Sparkles, TriangleAlert } from 'lucide-react'
import { api, type SampleKey } from '../lib/api'

type Props = { busy: string | null; error: string | null; onFile: (f: File) => void; onSample: (k: SampleKey) => void }

const SAMPLES: { key: SampleKey; title: string; text: string; tone: string; lines: string[][] }[] = [
  {
    key: 'arabic', title: 'عناوين عربية في الصف الثالث', tone: 'tone-brand',
    text: 'عنوان مدمج فوق الجدول، أرقام هندية، كمية مكتوبة نصًا، وأقسام مدمجة.',
    lines: [['جدول كميات مشروع مبنى خدمات إداري'], ['م', 'وصف البند', 'الوحدة', 'الكميـــة'], ['1', 'حفر لزوم القواعد', 'م3', '١٬٢٥٠']],
  },
  {
    key: 'english', title: 'English headers on row 1', tone: 'tone-info',
    text: 'ترتيب أعمدة مختلف (الكمية قبل الوحدة) وشيت ملخص إضافي.',
    lines: [['Item No.', 'Description of Works', 'Qty', 'Unit'], ['22.01', 'uPVC drainage pipes 110 mm', '1,250', 'LM']],
  },
]

const DETECTS: { title: string; words: string[] }[] = [
  { title: 'رقم البند', words: ['م', 'رقم البند', 'Item No.', 'Ref'] },
  { title: 'وصف البند', words: ['البيان', 'وصف الأعمال', 'Description'] },
  { title: 'الوحدة', words: ['الوحدة', 'وحدة القياس', 'Unit', 'UOM'] },
  { title: 'الكمية', words: ['الكمية', 'الكميات', 'Qty', 'Quantity'] },
  { title: 'سعر الوحدة (اختياري)', words: ['الفئة', 'سعر الوحدة', 'Rate'] },
  { title: 'الإجمالي (اختياري)', words: ['الإجمالي', 'المبلغ', 'Amount'] },
]

/** First state: drop a file or try one of the built-in samples. */
export function StartPanel({ busy, error, onFile, onSample }: Props) {
  const [over, setOver] = useState(false)
  const input = useRef<HTMLInputElement>(null)
  const pick = () => !busy && input.current?.click()

  return (
    <div className="start fade-in">
      <div className="card card-pad">
        <div
          className={`drop ${over ? 'over' : ''}`} role="button" tabIndex={0} aria-label="اختر ملف Excel"
          onClick={pick} onKeyDown={e => (e.key === 'Enter' || e.key === ' ') && pick()}
          onDragOver={e => { e.preventDefault(); setOver(true) }} onDragLeave={() => setOver(false)}
          onDrop={e => { e.preventDefault(); setOver(false); const f = e.dataTransfer.files?.[0]; if (f && !busy) onFile(f) }}
        >
          <div className="ic">{busy ? <span className="spinner" /> : <CloudUpload size={30} />}</div>
          <h2>{busy ?? 'اسحب ملف جدول الكميات هنا'}</h2>
          <p className="sub">{busy ? 'نقرأ الشيتات ونبحث عن صف العناوين…' : <>أو <span style={{ color: 'var(--brand)', fontWeight: 600 }}>اضغط لاختيار ملف</span> من جهازك</>}</p>
          <div className="row" style={{ justifyContent: 'center', marginTop: 14, gap: 8 }}>
            <span className="badge"><FileSpreadsheet size={13} />‎.xlsx فقط</span>
            <span className="badge">حتى 5 ميجابايت</span>
            <span className="badge">أول 10 شيتات · 2000 صف</span>
          </div>
          <input ref={input} type="file" hidden accept=".xlsx,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
            onChange={e => { const f = e.target.files?.[0]; if (f) onFile(f); e.target.value = '' }} />
        </div>
        {error && <div className="alert bad mt12" role="alert"><TriangleAlert size={17} /><div className="grow">{error}</div></div>}

        <div className="section-title row gap6 mt24 mb12"><Languages size={16} /><b>ما الذي يتعرف عليه النظام في صف العناوين</b></div>
        <div className="detects">
          {DETECTS.map(d => (
            <div key={d.title} className="detect"><b>{d.title}</b><div className="w">{d.words.map(w => <span key={w}>{w}</span>)}</div></div>
          ))}
        </div>
        <p className="small muted mt12">
          المطابقة لا تتأثر بالهمزات والتاء المربوطة والألف المقصورة والتطويل والتشكيل («الكميـــة» = «الكمية» = «كمية»)، والأرقام الهندية تُقرأ كأرقام.
        </p>
      </div>

      <div className="card">
        <div className="card-head"><h3><Sparkles size={17} color="var(--accent)" />جرّب ملفًا جاهزًا</h3><span className="small muted">بيانات وهمية</span></div>
        <div className="col card-pad" style={{ gap: 12 }}>
          {SAMPLES.map(s => (
            <div key={s.key} className="sample-tile">
              <div className={`ic ${s.tone}`}><FileSpreadsheet size={22} /></div>
              <div className="grow">
                <h4>{s.title}</h4>
                <p className="small sub">{s.text}</p>
                <div className="mini-sheet" dir={s.key === 'english' ? 'ltr' : 'rtl'} aria-hidden>
                  {s.lines.map((l, i) => (
                    <div key={i} className={l.length === 1 ? 't' : i === s.lines.length - 1 ? '' : 'h'}>{l.map((c, j) => <span key={j}>{c}</span>)}</div>
                  ))}
                </div>
                <div className="row mt12" style={{ gap: 6 }}>
                  <button className="btn sm primary" disabled={!!busy} onClick={() => onSample(s.key)}>جرّب هذا الملف</button>
                  <a className="btn sm ghost" href={api.sampleUrl(s.key)} download><Download size={15} />تنزيل</a>
                </div>
              </div>
            </div>
          ))}
        </div>
      </div>
    </div>
  )
}

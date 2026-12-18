import { useCallback, useEffect, useRef, useState } from 'react'
import { ArrowLeft, Check, FileSpreadsheet, RefreshCw, TriangleAlert, X } from 'lucide-react'
import { AppBar } from './components/Brand'
import { StartPanel } from './components/StartPanel'
import { MappingPanel } from './components/MappingPanel'
import { PreviewTable } from './components/PreviewTable'
import { ImportDone } from './components/ImportDone'
import { api, checkFile, type Analysis, type ColumnMapping, type ImportSummary, type SampleKey, type Tender, type Upload } from './lib/api'
import { count, fileSize, pct } from './lib/format'

const message = (e: unknown) => (e instanceof Error ? e.message : 'حدث خطأ غير متوقع')

/** «استيراد جدول الكميات من Excel»: upload → detected mapping (editable) → preview with flags → confirm. */
export function BoqImportPage() {
  const [tenders, setTenders] = useState<Tender[] | null>(null)
  const [tendersError, setTendersError] = useState<string | null>(null)
  const [tenderId, setTenderId] = useState('')

  const [upload, setUpload] = useState<Upload | null>(null)
  const [analysis, setAnalysis] = useState<Analysis | null>(null)
  const [uploading, setUploading] = useState<string | null>(null)
  const [uploadError, setUploadError] = useState<string | null>(null)
  const [parsing, setParsing] = useState(false)
  const [parseError, setParseError] = useState<string | null>(null)
  const [confirming, setConfirming] = useState(false)
  const [confirmError, setConfirmError] = useState<string | null>(null)
  const [summary, setSummary] = useState<ImportSummary | null>(null)
  const latest = useRef(0)

  const loadTenders = useCallback(() => {
    setTendersError(null)
    api.tenders()
      .then(t => { setTenders(t); setTenderId(id => id || t[0]?.id || '') })
      .catch(e => setTendersError(message(e)))
  }, [])
  useEffect(loadTenders, [loadTenders])

  const start = async (label: string, run: () => Promise<Upload>) => {
    setUploading(label); setUploadError(null)
    try {
      const u = await run()
      setUpload(u); setAnalysis(u.analysis); setParseError(null); setConfirmError(null); setSummary(null)
    } catch (e) { setUploadError(message(e)) } finally { setUploading(null) }
  }
  const onFile = (f: File) => {
    const problem = checkFile(f)
    if (problem) { setUploadError(problem); return }
    start(`جارٍ قراءة «${f.name}»`, () => api.upload(f))
  }
  const onSample = (k: SampleKey) => start('جارٍ تحميل الملف الجاهز', () => api.uploadSample(k))

  /** Re-parse on the server; only the newest response is applied when the user clicks quickly. */
  const reparse = async (body: { sheet: string; headerRow?: number | null; mapping?: ColumnMapping | null }) => {
    if (!upload) return
    const id = ++latest.current
    setParsing(true); setParseError(null); setConfirmError(null)
    try {
      const a = await api.preview(upload.uploadId, body)
      if (id === latest.current) setAnalysis(a)
    } catch (e) {
      if (id === latest.current) setParseError(message(e))
    } finally {
      if (id === latest.current) setParsing(false)
    }
  }

  const confirm = async () => {
    if (!upload || !analysis) return
    setConfirming(true); setConfirmError(null)
    try {
      setSummary(await api.confirm(upload.uploadId, { tenderId, sheet: analysis.sheet, headerRow: analysis.headerRow, mapping: analysis.mapping }))
    } catch (e) { setConfirmError(message(e)) } finally { setConfirming(false) }
  }

  const reset = () => { setUpload(null); setAnalysis(null); setSummary(null); setUploadError(null) }
  const tender = tenders?.find(t => t.id === tenderId)
  const phase = summary ? 3 : upload ? 2 : 1

  const blocker = !analysis ? null
    : !tenderId ? 'اختر المنافسة أولًا'
    : analysis.mapping.description === null ? 'حدد عمود وصف البند'
    : analysis.mapping.quantity === null ? 'حدد عمود الكمية'
    : analysis.counters.items === 0 ? 'لا توجد بنود صالحة للاستيراد'
    : null

  return (
    <>
      <AppBar />
      <main className="page">
        <div className="page-head">
          <div>
            <div className="crumbs">التسعير · جداول الكميات</div>
            <h1>استيراد جدول الكميات من Excel</h1>
            <p>ارفع جدول الكميات كما وصلك من الجهة — النظام يحدد صف العناوين والأعمدة تلقائيًا، وأنت تراجع وتعدّل قبل الاستيراد.</p>
          </div>
          <div className="col" style={{ gap: 12, alignItems: 'flex-end' }}>
            <Steps phase={phase} />
            <div className="field tender-pick">
              <label htmlFor="tender">الاستيراد إلى المنافسة</label>
              {tendersError ? (
                <div className="alert bad"><TriangleAlert size={16} /><div className="grow">{tendersError}</div><button className="btn xs" onClick={loadTenders}>إعادة المحاولة</button></div>
              ) : !tenders ? (
                <div className="skeleton" style={{ height: 42 }} />
              ) : (
                <select id="tender" className="select" value={tenderId} onChange={e => setTenderId(e.target.value)} disabled={!!summary}>
                  {tenders.length === 0 && <option value="">لا توجد منافسات</option>}
                  {tenders.map(t => <option key={t.id} value={t.id}>{t.code} · {t.name}</option>)}
                </select>
              )}
            </div>
          </div>
        </div>

        {summary ? (
          <ImportDone s={summary} onAgain={reset} />
        ) : !upload || !analysis ? (
          <StartPanel busy={uploading} error={uploadError} onFile={onFile} onSample={onSample} />
        ) : (
          <div className="fade-in">
            <div className="card filebar">
              <div className="ficon"><FileSpreadsheet size={22} /></div>
              <div style={{ minWidth: 0 }}>
                <div className="bold ellipsis ltr" style={{ textAlign: 'right' }}>{upload.fileName}</div>
                <div className="small muted">{fileSize(upload.sizeBytes)} · {count(upload.sheets.length, 'شيت واحد', 'شيتان', 'شيتات', 'شيتًا')}</div>
              </div>
              <button className="btn sm ghost" onClick={reset}><X size={15} />ملف آخر</button>
              <div className="tabs" role="tablist" aria-label="الشيتات">
                {upload.sheets.map(s => (
                  <button key={s.name} role="tab" aria-selected={analysis.sheet === s.name} className={`tab ${analysis.sheet === s.name ? 'on' : ''}`}
                    disabled={parsing} onClick={() => s.name !== analysis.sheet && reparse({ sheet: s.name })}
                    title={s.looksLikeBoq ? `يبدو جدول كميات (${pct(s.confidence)})` : 'لا يبدو جدول كميات'}>
                    {s.looksLikeBoq ? <Check size={14} color="var(--ok)" /> : <span className="dot" style={{ color: 'var(--border-strong)' }} />}
                    {s.name}<span className="c">{s.rowCount} صف</span>
                  </button>
                ))}
              </div>
            </div>

            <div className="work">
              <MappingPanel analysis={analysis} busy={parsing} error={parseError}
                onMapping={m => reparse({ sheet: analysis.sheet, headerRow: analysis.headerRow, mapping: m })}
                onHeaderRow={row => reparse({ sheet: analysis.sheet, headerRow: row })}
                onRedetect={() => reparse({ sheet: analysis.sheet })} />

              <section>
                <PreviewTable analysis={analysis} busy={parsing} />
                <div className="card sticky-bar mt12" style={{ borderRadius: 'var(--radius-lg)' }}>
                  <div className="grow">
                    <div className="bold">
                      سيُستورد {count(analysis.counters.items, 'بند واحد', 'بندان', 'بنود', 'بندًا')} و{count(analysis.counters.sections, 'قسم واحد', 'قسمان', 'أقسام', 'قسمًا')}
                      {tender && <> إلى <span style={{ color: 'var(--brand)' }}>{tender.code}</span></>}
                    </div>
                    <div className="small muted">
                      {analysis.counters.warnings > 0 && `${analysis.counters.warnings} منها عليها ملاحظات وتُستورد مع علامة مراجعة · `}
                      {analysis.counters.skipped > 0 && `${analysis.counters.skipped} صف لن يُستورد · `}
                      الأسعار لا تُستورد
                    </div>
                  </div>
                  {(confirmError || blocker) && (
                    <span className={`badge ${confirmError ? 'bad' : 'warn'}`} role={confirmError ? 'alert' : undefined}><TriangleAlert size={13} />{confirmError ?? blocker}</span>
                  )}
                  {confirmError && <button className="btn sm" onClick={confirm} disabled={confirming}><RefreshCw size={14} />إعادة المحاولة</button>}
                  <button className="btn primary lg" onClick={confirm} disabled={!!blocker || parsing || confirming}>
                    {confirming ? <span className="spinner light" /> : <Check size={18} />}تأكيد الاستيراد<ArrowLeft size={17} />
                  </button>
                </div>
              </section>
            </div>
          </div>
        )}
      </main>
    </>
  )
}

function Steps({ phase }: { phase: number }) {
  const steps = ['رفع الملف', 'مطابقة ومراجعة', 'تأكيد الاستيراد']
  return (
    <div className="steps" aria-label="مراحل الاستيراد">
      {steps.map((s, i) => {
        const n = i + 1
        const state = n < phase || phase === 3 ? 'done' : n === phase ? 'cur' : ''
        return (
          <div key={s} className="row" style={{ gap: 0 }}>
            {i > 0 && <span className={`step-line ${n <= phase ? 'done' : ''}`} />}
            <div className={`step ${state}`}><span className="b">{state === 'done' ? <Check size={14} /> : n}</span>{s}</div>
          </div>
        )
      })}
    </div>
  )
}

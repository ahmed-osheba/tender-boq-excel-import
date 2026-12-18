import { ChevronLeft, ShieldCheck } from 'lucide-react'

/** The product's mark: a «P»-like stroke and a slash, white on a teal tile. */
export function BrandMark({ size = 20 }: { size?: number }) {
  return (
    <svg width={size} height={size} viewBox="0 0 32 32" fill="none" aria-hidden>
      <path d="M8 23V9h7a5 5 0 0 1 0 10H8" stroke="#fff" strokeWidth="2.8" strokeLinecap="round" strokeLinejoin="round" />
      <path d="M18 23l6-14" stroke="#99f6e4" strokeWidth="2.8" strokeLinecap="round" />
    </svg>
  )
}

/** Slim header: logo + product name, where we are, and a hint about what this screen does not do. */
export function AppBar() {
  return (
    <header className="appbar">
      <div className="brand" aria-label="المكتب الفني والمناقصات — Tech Office & Tenders">
        <div className="brand-mark"><BrandMark /></div>
        <div>
          <div className="brand-name">المكتب الفني والمناقصات</div>
          <div className="brand-en">TECH OFFICE &amp; TENDERS</div>
        </div>
      </div>
      <span className="sep" />
      <nav className="crumb" aria-label="المسار">
        <span>التسعير</span><ChevronLeft size={14} /><span>جداول الكميات</span><ChevronLeft size={14} /><b>استيراد من Excel</b>
      </nav>
      <span className="pill"><ShieldCheck size={14} />الاستيراد لا يغيّر أي أسعار</span>
    </header>
  )
}

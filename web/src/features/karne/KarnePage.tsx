import { texts } from "../../shared/ui/texts";

/** Karne sayfası — walking skeleton'da yalnız boş ve yükleniyor durumları (spec 0001, S-1/S-2). */
export function KarnePage({ loading, quarter }: { loading: boolean; quarter: number }) {
  return (
    <>
      <div>
        <h1 className="page-title">{texts.karne.heading}</h1>
        <p className="page-note">{texts.karne.vatNote}</p>
      </div>
      <div className="cards">
        {[texts.karne.heroCard(quarter), ...texts.karne.cards].map((label, i) => (
          <section key={label} aria-label={label} className={i === 0 ? "card card-hero" : "card"}>
            <div className="card-label">{label}</div>
            {loading ? (
              <>
                <div className="skeleton skeleton-value" data-testid="skeleton" aria-hidden="true" />
                <div className="skeleton skeleton-sub" aria-hidden="true" />
              </>
            ) : (
              <>
                <div className="card-value">{texts.karne.emptyValue}</div>
                <div className="card-sub">{texts.karne.noData}</div>
              </>
            )}
          </section>
        ))}
      </div>
      <div className="panels">
        <section aria-labelledby="chart-title" className="panel panel-chart">
          <h2 id="chart-title" className="panel-title">
            {texts.karne.chartTitle}
          </h2>
          <div className="chart-empty">
            <svg
              width="36"
              height="36"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="1.6"
              aria-hidden="true"
            >
              <path d="M4 20V10M10 20V4M16 20v-7M22 20H2" />
            </svg>
            <div className="chart-empty-title">{texts.karne.chartEmpty}</div>
            <div className="chart-empty-hint">{texts.karne.chartHint}</div>
          </div>
        </section>
        <div className="panel-column">
          <section aria-labelledby="overdue-title" className="panel">
            <h2 id="overdue-title" className="panel-title">
              {texts.karne.overdueTitle}
            </h2>
            <p className="panel-empty">{texts.karne.overdueEmpty}</p>
          </section>
          <section aria-labelledby="expenses-title" className="panel">
            <h2 id="expenses-title" className="panel-title">
              {texts.karne.expensesTitle}
            </h2>
            <p className="panel-empty">{texts.karne.expensesEmpty}</p>
          </section>
        </div>
      </div>
    </>
  );
}

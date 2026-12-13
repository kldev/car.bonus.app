import { useState } from 'react'
import { AppHeader } from '@/app/AppHeader'
import { AppProviders } from '@/app/AppProviders'
import { AppTabs } from '@/app/AppTabs'
import { currentMonth } from '@/lib/format'

/** Układ aplikacji: dane wspólne (AppProviders), nagłówek z wyborem miesiąca i zakładki. */
export default function App() {
  const [month, setMonth] = useState(currentMonth())
  return (
    <div className="min-h-svh bg-muted/30">
      <AppProviders>
        <AppHeader month={month} onMonthChange={setMonth} />
        <main className="mx-auto max-w-6xl px-6 py-6">
          <AppTabs month={month} onMonthChange={setMonth} />
        </main>
      </AppProviders>
    </div>
  )
}

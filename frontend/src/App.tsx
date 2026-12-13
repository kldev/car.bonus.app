import { useState } from 'react'
import { AppHeader } from '@/app/AppHeader'
import { AppProviders } from '@/app/AppProviders'
import { AppTabList, AppTabPanels } from '@/app/AppTabs'
import { Tabs } from '@/components/ui/tabs'
import { currentMonth } from '@/lib/format'

/** Układ aplikacji: dane wspólne (AppProviders), ciemny nagłówek z miesiącem i zakładkami, treść zakładki. */
export default function App() {
  const [month, setMonth] = useState(currentMonth())
  return (
    <div className="min-h-svh bg-background">
      <AppProviders>
        <Tabs defaultValue="results" className="gap-0">
          <AppHeader month={month} onMonthChange={setMonth} tabs={<AppTabList />} />
          <main className="mx-auto w-full max-w-6xl px-6 py-8">
            <AppTabPanels month={month} onMonthChange={setMonth} />
          </main>
        </Tabs>
      </AppProviders>
    </div>
  )
}

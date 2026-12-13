import { useState } from 'react'
import { api, type CarBonusMonth } from '@/api/client'
import { usePayrollMonth } from '@/app/app-data'
import { Loadable } from '@/components/common/Loadable'
import { MonthStatusBadge } from '@/components/MonthStatusBadge'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { useLoad } from '@/hooks/useLoad'
import { dateTime, monthName } from '@/lib/format'
import { DaysDialog } from './DaysDialog'
import { MonthActions } from './MonthActions'
import { ResultsTable } from './ResultsTable'

/** Wynik miesiąca: stan i akcje miesiąca, tabela pracowników z sumą, dni wybranego pracownika. */
export function MonthResultsTab({ month }: { month: string }) {
  const status = usePayrollMonth(month)
  const results = useLoad(`results:${month}`, () => api.monthResults(month))
  const [selected, setSelected] = useState<CarBonusMonth | null>(null)

  return (
    <Card>
      <CardHeader className="flex flex-row flex-wrap items-start justify-between gap-4">
        <div className="space-y-1">
          <CardTitle className="flex items-center gap-2 capitalize">
            {monthName(month)}
            <MonthStatusBadge month={status} />
          </CardTitle>
          <CardDescription>
            {status?.closed && status.closedAt
              ? `Zamknięty ${dateTime(status.closedAt)} przez ${status.closedBy}. Zmiany wymagają ponownego otwarcia.`
              : 'Przeliczenie zastępuje poprzedni wynik miesiąca (ten sam wynik przy tych samych danych).'}
          </CardDescription>
        </div>
        <MonthActions month={month} status={status} />
      </CardHeader>
      <CardContent>
        <Loadable load={results} isEmpty={(rows) => rows.length === 0} empty="Brak wyniku - przelicz miesiąc.">
          {(rows) => (
            <>
              <ResultsTable rows={rows} onSelect={setSelected} />
              <p className="mt-3 text-xs text-muted-foreground">
                Policzone {dateTime(rows[0].calculatedAt)} przez {rows[0].calculatedBy}. Kliknij wiersz, aby zobaczyć dni.
              </p>
            </>
          )}
        </Loadable>
      </CardContent>
      <DaysDialog month={month} employee={selected} onClose={() => setSelected(null)} />
    </Card>
  )
}

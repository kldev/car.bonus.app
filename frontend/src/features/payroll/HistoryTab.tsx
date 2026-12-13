import { api, type PayrollMonthLog } from '@/api/client'
import { useAppData } from '@/app/app-data'
import { Loadable } from '@/components/common/Loadable'
import { MasterDetail } from '@/components/common/MasterDetail'
import { EmptyRow, NumCell, SelectableRow } from '@/components/common/table-parts'
import { MonthStatusBadge } from '@/components/MonthStatusBadge'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { useLoad } from '@/hooks/useLoad'
import { dateTime, eur, monthName } from '@/lib/format'

const actionLabels: Record<PayrollMonthLog['action'], string> = {
  calculated: 'Przeliczenie',
  closed: 'Zamknięcie',
  reopened: 'Ponowne otwarcie',
}

/** Miesiące rozliczeniowe i historia wybranego: kto, kiedy, ile osób, suma, powód otwarcia. */
export function HistoryTab({ month, onSelectMonth }: { month: string; onSelectMonth: (m: string) => void }) {
  return (
    <MasterDetail
      masterWidth="lg:grid-cols-[22rem_1fr]"
      master={<MonthsCard month={month} onSelectMonth={onSelectMonth} />}
      detail={<MonthLogCard month={month} />}
    />
  )
}

function MonthsCard({ month, onSelectMonth }: { month: string; onSelectMonth: (m: string) => void }) {
  const { payrollMonths } = useAppData()
  return (
    <Card>
      <CardHeader>
        <CardTitle>Miesiące</CardTitle>
        <CardDescription>Kliknij, aby wybrać miesiąc.</CardDescription>
      </CardHeader>
      <CardContent>
        <Table>
          <TableBody>
            {payrollMonths.map((m) => (
              <SelectableRow key={m.month} selected={m.month === month} onSelect={() => onSelectMonth(m.month)} label={monthName(m.month)}>
                <TableCell className="capitalize">{monthName(m.month)}</TableCell>
                <TableCell>
                  <MonthStatusBadge month={m} />
                </TableCell>
                <NumCell>{eur(m.totalEur)}</NumCell>
              </SelectableRow>
            ))}
            {payrollMonths.length === 0 && <EmptyRow colSpan={3}>Żaden miesiąc nie był liczony.</EmptyRow>}
          </TableBody>
        </Table>
      </CardContent>
    </Card>
  )
}

function MonthLogCard({ month }: { month: string }) {
  const log = useLoad(`log:${month}`, () => api.payrollLog(month))
  return (
    <Card>
      <CardHeader>
        <CardTitle className="capitalize">Historia: {monthName(month)}</CardTitle>
        <CardDescription>Różnica sumy przed i po korekcie zamkniętego miesiąca to kwota do dopłaty w następnej wypłacie.</CardDescription>
      </CardHeader>
      <CardContent>
        <Loadable load={log}>
          {(entries) => (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Kiedy</TableHead>
                  <TableHead>Akcja</TableHead>
                  <TableHead>Kto</TableHead>
                  <TableHead>Szczegóły</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {entries.map((entry) => (
                  <TableRow key={entry.id}>
                    <TableCell className="whitespace-nowrap">{dateTime(entry.actedAt)}</TableCell>
                    <TableCell>{actionLabels[entry.action]}</TableCell>
                    <TableCell>{entry.actedBy}</TableCell>
                    <TableCell className="whitespace-normal">{entry.detail}</TableCell>
                  </TableRow>
                ))}
                {entries.length === 0 && <EmptyRow colSpan={4}>Brak wpisów.</EmptyRow>}
              </TableBody>
            </Table>
          )}
        </Loadable>
      </CardContent>
    </Card>
  )
}

import { api, type CarBonusMonth } from '@/api/client'
import { CarBadge } from '@/components/CarBadge'
import { Loadable } from '@/components/common/Loadable'
import { NumCell, NumHead } from '@/components/common/table-parts'
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { useLoad } from '@/hooks/useLoad'
import { day, eur } from '@/lib/format'

/** Zapisane dni pracownika - odpowiedź na "czemu tyle" bez przeliczania. [employee] null = okno zamknięte. */
export function DaysDialog({ month, employee, onClose }: { month: string; employee: CarBonusMonth | null; onClose: () => void }) {
  return (
    <Dialog open={employee !== null} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-h-[85vh] overflow-y-auto sm:max-w-xl">
        {employee && <DaysContent month={month} employee={employee} />}
      </DialogContent>
    </Dialog>
  )
}

function DaysContent({ month, employee }: { month: string; employee: CarBonusMonth }) {
  const days = useLoad(`days:${month}:${employee.employeeId}`, () => api.days(month, employee.employeeId))
  return (
    <>
      <DialogHeader>
        <DialogTitle>{employee.fullName} - dni</DialogTitle>
        <DialogDescription>
          {employee.projectDays} dni, razem {eur(employee.totalEur)}
        </DialogDescription>
      </DialogHeader>
      <Loadable load={days}>
        {(rows) => (
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Dzień</TableHead>
                <TableHead>Auto</TableHead>
                <NumHead>Kwota</NumHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {rows.map((d) => (
                <TableRow key={d.date}>
                  <TableCell>
                    {day(d.date)}
                    {d.holidayName && <span className="ml-2 text-xs text-muted-foreground">{d.holidayName}</span>}
                  </TableCell>
                  <TableCell>
                    <CarBadge code={d.carCode} />
                  </TableCell>
                  <NumCell>{eur(d.amountEur)}</NumCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        )}
      </Loadable>
    </>
  )
}

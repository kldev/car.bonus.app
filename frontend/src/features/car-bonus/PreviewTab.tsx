import { useState } from 'react'
import { TriangleAlertIcon } from 'lucide-react'
import { api, type PreviewDay } from '@/api/client'
import { useAppData } from '@/app/app-data'
import { CarBadge } from '@/components/CarBadge'
import { EmployeeSelect } from '@/components/EmployeeSelect'
import { Field } from '@/components/common/Field'
import { Loadable } from '@/components/common/Loadable'
import { NumCell, NumHead } from '@/components/common/table-parts'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Label } from '@/components/ui/label'
import { Switch } from '@/components/ui/switch'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { useLoad } from '@/hooks/useLoad'
import { day, eur } from '@/lib/format'

/** Podgląd dzień po dniu bez zapisu - widać też brak stawki, zanim liczenie go odrzuci. */
export function PreviewTab({ month }: { month: string }) {
  const { employees } = useAppData()
  const [employeeId, setEmployeeId] = useState<number | null>(employees[0]?.id ?? null)
  const [workingDaysOnly, setWorkingDaysOnly] = useState(true)
  const preview = useLoad(`preview:${month}:${employeeId ?? 'all'}:${workingDaysOnly}`, () =>
    api.preview(month, employeeId, workingDaysOnly),
  )

  return (
    <Card>
      <CardHeader>
        <CardTitle>Podgląd dzień po dniu</CardTitle>
        <CardDescription>Nic nie zapisuje. Kroki: dni na projekcie → stan auta tego dnia → stawka tego dnia.</CardDescription>
      </CardHeader>
      <CardContent className="space-y-4">
        <div className="flex flex-wrap items-end gap-6">
          <Field label="Pracownik" htmlFor="preview-employee">
            <EmployeeSelect id="preview-employee" employees={employees} value={employeeId} onChange={setEmployeeId} allowAll />
          </Field>
          <div className="flex items-center gap-2 pb-2">
            <Switch id="working-days-only" checked={workingDaysOnly} onCheckedChange={setWorkingDaysOnly} />
            <Label htmlFor="working-days-only">Tylko dni robocze</Label>
          </div>
        </div>
        <Loadable load={preview} isEmpty={(days) => days.length === 0} empty="Brak dni na projekcie w tym miesiącu.">
          {(days) => <PreviewDays days={days} showEmployee={employeeId === null} />}
        </Loadable>
      </CardContent>
    </Card>
  )
}

function PreviewDays({ days, showEmployee }: { days: PreviewDay[]; showEmployee: boolean }) {
  const { employees } = useAppData()
  const names = new Map(employees.map((e) => [e.id, e.fullName]))
  const missing = days.filter((d) => d.amountEur === null).length
  const sum = days.reduce((acc, d) => acc + (d.amountEur ?? 0), 0)

  return (
    <>
      {missing > 0 && (
        <Alert variant="destructive">
          <TriangleAlertIcon />
          <AlertTitle>Brak stawki w {missing} dniach</AlertTitle>
          <AlertDescription>Przeliczenie tego miesiąca skończy się błędem - uzupełnij stawki.</AlertDescription>
        </Alert>
      )}
      <p className="text-sm text-muted-foreground">
        {days.length} dni, razem <span className="font-semibold text-foreground">{eur(sum)}</span>
      </p>
      <Table>
        <TableHeader>
          <TableRow>
            {showEmployee && <TableHead>Pracownik</TableHead>}
            <TableHead>Dzień</TableHead>
            <TableHead>Auto</TableHead>
            <NumHead>Kwota</NumHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {days.map((d) => (
            <TableRow key={`${d.employeeId}-${d.date}`}>
              {showEmployee && <TableCell>{names.get(d.employeeId) ?? d.employeeId}</TableCell>}
              <TableCell>{day(d.date)}</TableCell>
              <TableCell>
                <CarBadge code={d.carCode} />
              </TableCell>
              <NumCell>{d.amountEur === null ? <span className="text-destructive">brak stawki</span> : eur(d.amountEur)}</NumCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </>
  )
}

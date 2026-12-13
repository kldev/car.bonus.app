import { useState, type FormEvent } from 'react'
import { toast } from 'sonner'
import { Trash2Icon } from 'lucide-react'
import { api, type CarCode, type Employee, type PayrollMonth } from '@/api/client'
import { CarBadge } from '@/components/CarBadge'
import { DatePicker } from '@/components/DatePicker'
import { EmployeeSelect } from '@/components/EmployeeSelect'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { useLoad } from '@/hooks/useLoad'
import { carLabels, day, monthName, showError, toMonth } from '@/lib/format'

const carItems = (Object.keys(carLabels) as CarCode[]).map((code) => ({ value: code, label: carLabels[code] }))

/**
 * Stan auta: operator zapisuje tylko zmianę "od dnia", okresy od - do liczy widok.
 * Zmiana sięgająca zamkniętego miesiąca jest odrzucana (409) - najpierw ponowne otwarcie.
 */
export function CarStatusTab({
  employees,
  payrollMonths,
  onChanged,
}: {
  employees: Employee[]
  payrollMonths: PayrollMonth[]
  onChanged: () => void
}) {
  // zmiana "od dnia" dotyczy też wszystkich kolejnych miesięcy: dni do ostatniego zamkniętego miesiąca są zablokowane
  const lastClosed = payrollMonths.filter((m) => m.closed).map((m) => m.month).sort().at(-1)

  const [employeeId, setEmployeeId] = useState<number | null>(employees[0]?.id ?? null)
  const [version, setVersion] = useState(0)
  const periods = useLoad(`cars:${employeeId ?? ''}:${version}`, () =>
    employeeId ? api.carStatus(employeeId) : Promise.resolve([]),
  )

  const [effectiveFrom, setEffectiveFrom] = useState('')
  const [carCode, setCarCode] = useState<CarCode>('COMPANY_CAR')
  const [plateNo, setPlateNo] = useState('')
  const [busy, setBusy] = useState(false)

  async function run(action: () => Promise<unknown>, success: string) {
    setBusy(true)
    try {
      await action()
      toast.success(success)
      setVersion((v) => v + 1)
      onChanged()
    } catch (error) {
      showError(error)
    } finally {
      setBusy(false)
    }
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    if (!employeeId || !effectiveFrom) return
    void run(
      () => api.setCarStatus(employeeId, effectiveFrom, carCode, carCode === 'NONE' ? null : plateNo.trim() || null),
      `Zapisano zmianę od ${day(effectiveFrom)}`,
    )
  }

  return (
    <div className="grid gap-6 lg:grid-cols-[1fr_22rem]">
      <Card>
        <CardHeader>
          <CardTitle>Okresy stanu auta</CardTitle>
          <CardDescription>Koniec okresu = dzień przed następną zmianą; przed pierwszą zmianą pracownik jest bez auta.</CardDescription>
        </CardHeader>
        <CardContent className="space-y-4">
          <EmployeeSelect employees={employees} value={employeeId} onChange={setEmployeeId} />
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Od</TableHead>
                <TableHead>Do</TableHead>
                <TableHead>Auto</TableHead>
                <TableHead>Nr rejestracyjny</TableHead>
                <TableHead />
              </TableRow>
            </TableHeader>
            <TableBody>
              {(periods.data ?? []).map((p) => (
                <TableRow key={p.validFrom}>
                  <TableCell>{day(p.validFrom)}</TableCell>
                  <TableCell>{p.validTo ? day(p.validTo) : <span className="text-muted-foreground">bez końca</span>}</TableCell>
                  <TableCell>
                    <CarBadge code={p.carCode} />
                  </TableCell>
                  <TableCell className="font-mono text-xs">{p.plateNo ?? '-'}</TableCell>
                  <TableCell className="text-right">
                    <Button
                      variant="ghost"
                      size="icon-sm"
                      disabled={busy}
                      title="Usuń błędny wpis"
                      onClick={() => employeeId && run(() => api.deleteCarStatus(employeeId, p.validFrom), 'Usunięto wpis')}
                    >
                      <Trash2Icon />
                    </Button>
                  </TableCell>
                </TableRow>
              ))}
              {periods.data?.length === 0 && (
                <TableRow>
                  <TableCell colSpan={5} className="py-6 text-center text-muted-foreground">
                    Brak wpisów - pracownik bez auta.
                  </TableCell>
                </TableRow>
              )}
            </TableBody>
          </Table>
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle>Nowa zmiana</CardTitle>
          <CardDescription>Ta sama data poprawia istniejący wpis.</CardDescription>
        </CardHeader>
        <CardContent>
          <form className="space-y-4" onSubmit={submit}>
            <div className="space-y-2">
              <Label htmlFor="effective-from">Od dnia</Label>
              <DatePicker
                id="effective-from"
                value={effectiveFrom}
                onChange={setEffectiveFrom}
                isDisabled={lastClosed ? (date) => toMonth(date) <= lastClosed : undefined}
                disabledHint={lastClosed ? `Do ${monthName(lastClosed)} miesiące zamknięte - zmiana wymaga ponownego otwarcia.` : undefined}
              />
            </div>
            <div className="space-y-2">
              <Label htmlFor="car-code">Auto</Label>
              <Select items={carItems} value={carCode} onValueChange={(v) => v && setCarCode(v as CarCode)}>
                <SelectTrigger id="car-code" className="w-full">
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  {carItems.map((item) => (
                    <SelectItem key={item.value} value={item.value}>
                      {item.label}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>
            <div className="space-y-2">
              <Label htmlFor="plate-no">Nr rejestracyjny</Label>
              <Input
                id="plate-no"
                maxLength={15}
                disabled={carCode === 'NONE'}
                required={carCode !== 'NONE'}
                placeholder={carCode === 'NONE' ? 'bez auta - bez numeru' : 'np. WE 900AA'}
                value={carCode === 'NONE' ? '' : plateNo}
                onChange={(e) => setPlateNo(e.target.value)}
              />
            </div>
            <Button type="submit" className="w-full" disabled={busy || !employeeId || !effectiveFrom}>
              Zapisz zmianę
            </Button>
          </form>
        </CardContent>
      </Card>
    </div>
  )
}

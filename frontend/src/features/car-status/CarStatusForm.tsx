import { useState, type FormEvent } from 'react'
import { api, type CarCode } from '@/api/client'
import { useAppData } from '@/app/app-data'
import { DatePicker } from '@/components/DatePicker'
import { Field } from '@/components/common/Field'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { useAction } from '@/hooks/useAction'
import { carLabels, day, monthName, toMonth } from '@/lib/format'

const carItems = (Object.keys(carLabels) as CarCode[]).map((code) => ({ value: code, label: carLabels[code] }))

/**
 * Nowa zmiana stanu auta "od dnia" (ta sama data poprawia wpis). Zmiana dotyczy też wszystkich kolejnych
 * miesięcy, więc dni do ostatniego zamkniętego miesiąca są w kalendarzu zablokowane.
 */
export function CarStatusForm({ employeeId }: { employeeId: number | null }) {
  const { payrollMonths } = useAppData()
  const lastClosed = payrollMonths.filter((m) => m.closed).map((m) => m.month).sort().at(-1)
  const [effectiveFrom, setEffectiveFrom] = useState('')
  const [carCode, setCarCode] = useState<CarCode>('COMPANY_CAR')
  const [plateNo, setPlateNo] = useState('')
  const { busy, run } = useAction()
  const withCar = carCode !== 'NONE'

  function submit(event: FormEvent) {
    event.preventDefault()
    if (!employeeId || !effectiveFrom) return
    void run(
      () => api.setCarStatus(employeeId, effectiveFrom, carCode, withCar ? plateNo.trim() || null : null),
      `Zapisano zmianę od ${day(effectiveFrom)}`,
    )
  }

  return (
    <Card>
      <CardHeader>
        <CardTitle>Nowa zmiana</CardTitle>
        <CardDescription>Ta sama data poprawia istniejący wpis.</CardDescription>
      </CardHeader>
      <CardContent>
        <form className="space-y-4" onSubmit={submit}>
          <Field label="Od dnia" htmlFor="effective-from">
            <DatePicker
              id="effective-from"
              value={effectiveFrom}
              onChange={setEffectiveFrom}
              isDisabled={lastClosed ? (date) => toMonth(date) <= lastClosed : undefined}
              disabledHint={lastClosed ? `Do ${monthName(lastClosed)} miesiące zamknięte - zmiana wymaga ponownego otwarcia.` : undefined}
            />
          </Field>
          <Field label="Auto" htmlFor="car-code">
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
          </Field>
          <Field label="Nr rejestracyjny" htmlFor="plate-no">
            <Input
              id="plate-no"
              maxLength={15}
              disabled={!withCar}
              required={withCar}
              placeholder={withCar ? 'np. WE 900AA' : 'bez auta - bez numeru'}
              value={withCar ? plateNo : ''}
              onChange={(e) => setPlateNo(e.target.value)}
            />
          </Field>
          <Button type="submit" className="w-full" disabled={busy || !employeeId || !effectiveFrom}>
            Zapisz zmianę
          </Button>
        </form>
      </CardContent>
    </Card>
  )
}

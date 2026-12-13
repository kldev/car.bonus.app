import { useState } from 'react'
import { CalculatorIcon, LockIcon, LockOpenIcon } from 'lucide-react'
import { api, type PayrollMonth } from '@/api/client'
import { DialogForm, FormDialog } from '@/components/common/FormDialog'
import { Field } from '@/components/common/Field'
import { Button } from '@/components/ui/button'
import { Textarea } from '@/components/ui/textarea'
import { useAction } from '@/hooks/useAction'

const MIN_REASON = 10

/** Przelicz, zamknij, otwórz ponownie - dostępne według stanu miesiąca (backend i tak pilnuje reguł). */
export function MonthActions({ month, status }: { month: string; status: PayrollMonth | null }) {
  const { busy, run } = useAction()
  const [reopening, setReopening] = useState(false)
  const closed = status?.closed ?? false

  return (
    <div className="flex flex-wrap gap-2">
      <Button disabled={busy || closed} onClick={() => void run(() => api.calculate(month), 'Miesiąc przeliczony')}>
        <CalculatorIcon /> Przelicz
      </Button>
      <Button variant="outline" disabled={busy || closed || !status} onClick={() => void run(() => api.closeMonth(month), 'Miesiąc zamknięty')}>
        <LockIcon /> Zamknij miesiąc
      </Button>
      <Button variant="outline" disabled={busy || !closed} onClick={() => setReopening(true)}>
        <LockOpenIcon /> Otwórz ponownie
      </Button>

      <FormDialog open={reopening} onClose={() => setReopening(false)}>
        <ReopenForm month={month} onClose={() => setReopening(false)} />
      </FormDialog>
    </div>
  )
}

/** Korekta po wypłacie musi mieć powód - trafia do historii miesiąca. */
function ReopenForm({ month, onClose }: { month: string; onClose: () => void }) {
  const [reason, setReason] = useState('')
  const { busy, run } = useAction()
  const length = reason.trim().length

  return (
    <DialogForm
      title="Ponowne otwarcie miesiąca"
      description="Korekta po wypłacie musi mieć wyjaśnienie - trafi do historii miesiąca."
      submitLabel="Otwórz"
      busy={busy}
      canSubmit={length >= MIN_REASON}
      onCancel={onClose}
      onSubmit={() => void run(() => api.reopenMonth(month, reason.trim()), 'Miesiąc otwarty', onClose)}
    >
      <Field label={`Powód (co najmniej ${MIN_REASON} znaków)`} htmlFor="reopen-reason" hint={`${length} / ${MIN_REASON}`}>
        <Textarea
          id="reopen-reason"
          autoFocus
          value={reason}
          onChange={(e) => setReason(e.target.value)}
          placeholder="np. Korekta: auto służbowe wydane 23.11, nie 16.11"
        />
      </Field>
    </DialogForm>
  )
}

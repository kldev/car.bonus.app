import { useState } from 'react'
import { DialogForm, FormDialog } from '@/components/common/FormDialog'
import { Field } from '@/components/common/Field'
import { Input } from '@/components/ui/input'
import { useAction } from '@/hooks/useAction'

/** Zmiana jednej nazwy (pracownika, projektu). [initial] null = okno zamknięte; przy błędzie okno zostaje otwarte. */
export function NameDialog({
  title,
  label,
  initial,
  maxLength = 200,
  onSave,
  onClose,
}: {
  title: string
  label: string
  initial: string | null
  maxLength?: number
  onSave: (value: string) => Promise<unknown>
  onClose: () => void
}) {
  return (
    <FormDialog open={initial !== null} onClose={onClose}>
      <NameForm title={title} label={label} initial={initial ?? ''} maxLength={maxLength} onSave={onSave} onClose={onClose} />
    </FormDialog>
  )
}

function NameForm({
  title,
  label,
  initial,
  maxLength,
  onSave,
  onClose,
}: {
  title: string
  label: string
  initial: string
  maxLength: number
  onSave: (value: string) => Promise<unknown>
  onClose: () => void
}) {
  const [value, setValue] = useState(initial)
  const { busy, run } = useAction()
  const trimmed = value.trim()

  return (
    <DialogForm
      title={title}
      busy={busy}
      canSubmit={trimmed !== '' && trimmed !== initial}
      onCancel={onClose}
      onSubmit={() => void run(() => onSave(trimmed), 'Zapisano', onClose)}
    >
      <Field label={label} htmlFor="name-dialog-value">
        <Input id="name-dialog-value" autoFocus maxLength={maxLength} value={value} onChange={(e) => setValue(e.target.value)} />
      </Field>
    </DialogForm>
  )
}

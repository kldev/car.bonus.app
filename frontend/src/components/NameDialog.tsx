import { useState, type FormEvent } from 'react'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { showError } from '@/lib/format'

/** Zmiana jednej nazwy (pracownika, projektu). [initial] null = okno zamknięte. */
export function NameDialog({
  title,
  description,
  label,
  initial,
  maxLength = 200,
  onSave,
  onClose,
}: {
  title: string
  description?: string
  label: string
  initial: string | null
  maxLength?: number
  onSave: (value: string) => Promise<unknown>
  onClose: () => void
}) {
  return (
    <Dialog open={initial !== null} onOpenChange={(open) => !open && onClose()}>
      <DialogContent>
        {/* key: formularz od nowa przy każdym otwarciu, z bieżącą nazwą */}
        {initial !== null && (
          <NameForm key={initial} {...{ title, description, label, initial, maxLength, onSave, onClose }} />
        )}
      </DialogContent>
    </Dialog>
  )
}

function NameForm({
  title,
  description,
  label,
  initial,
  maxLength,
  onSave,
  onClose,
}: {
  title: string
  description?: string
  label: string
  initial: string
  maxLength: number
  onSave: (value: string) => Promise<unknown>
  onClose: () => void
}) {
  const [value, setValue] = useState(initial)
  const [busy, setBusy] = useState(false)

  async function submit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    try {
      await onSave(value.trim())
      onClose()
    } catch (error) {
      showError(error) // okno zostaje otwarte z wpisaną wartością
    } finally {
      setBusy(false)
    }
  }

  return (
    <form onSubmit={submit} className="contents">
      <DialogHeader>
        <DialogTitle>{title}</DialogTitle>
        {description && <DialogDescription>{description}</DialogDescription>}
      </DialogHeader>
      <div className="space-y-2">
        <Label htmlFor="name-dialog-value">{label}</Label>
        <Input id="name-dialog-value" autoFocus maxLength={maxLength} value={value} onChange={(e) => setValue(e.target.value)} />
      </div>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onClose}>
          Anuluj
        </Button>
        <Button type="submit" disabled={busy || !value.trim() || value.trim() === initial}>
          Zapisz
        </Button>
      </DialogFooter>
    </form>
  )
}

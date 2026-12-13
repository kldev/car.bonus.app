import type { FormEvent, ReactNode } from 'react'
import { cn } from 'cn'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'

/**
 * Okno z formularzem. Treść renderuje się tylko, gdy okno jest otwarte - komponent formularza w środku
 * startuje więc zawsze od świeżego stanu (bez ręcznego czyszczenia pól po zamknięciu).
 */
export function FormDialog({
  open,
  onClose,
  className,
  children,
}: {
  open: boolean
  onClose: () => void
  className?: string
  children: ReactNode
}) {
  return (
    <Dialog open={open} onOpenChange={(next) => !next && onClose()}>
      <DialogContent className={className}>{open && children}</DialogContent>
    </Dialog>
  )
}

/** Formularz w FormDialog: tytuł, opis, pola i stopka Anuluj / zapis. Enter w polu wysyła formularz. */
export function DialogForm({
  title,
  description,
  submitLabel = 'Zapisz',
  canSubmit,
  busy,
  onSubmit,
  onCancel,
  className,
  children,
}: {
  title: ReactNode
  description?: ReactNode
  submitLabel?: string
  canSubmit: boolean
  busy: boolean
  onSubmit: () => void
  onCancel: () => void
  className?: string
  children: ReactNode
}) {
  function submit(event: FormEvent) {
    event.preventDefault()
    if (canSubmit && !busy) onSubmit()
  }

  return (
    <form onSubmit={submit} className="contents">
      <DialogHeader>
        <DialogTitle>{title}</DialogTitle>
        {description && <DialogDescription>{description}</DialogDescription>}
      </DialogHeader>
      <div className={cn('space-y-4', className)}>{children}</div>
      <DialogFooter>
        <Button type="button" variant="outline" onClick={onCancel}>
          Anuluj
        </Button>
        <Button type="submit" disabled={!canSubmit || busy}>
          {submitLabel}
        </Button>
      </DialogFooter>
    </form>
  )
}

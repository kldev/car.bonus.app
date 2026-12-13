import { PencilIcon, Trash2Icon } from 'lucide-react'
import { TableCell } from '@/components/ui/table'
import { Button } from '@/components/ui/button'

/**
 * Ostatnia komórka wiersza: zmiana i usunięcie. Kliknięcie nie wybiera wiersza (stopPropagation).
 * [deleteBlockedReason] - przycisk usuwania nieaktywny z podpowiedzią dlaczego.
 */
export function RowActions({
  subject,
  onEdit,
  onDelete,
  deleteBlockedReason,
  disabled = false,
}: {
  subject: string
  onEdit?: () => void
  onDelete?: () => void
  deleteBlockedReason?: string
  disabled?: boolean
}) {
  return (
    <TableCell className="w-20 text-right" onClick={(event) => event.stopPropagation()} onKeyDown={(event) => event.stopPropagation()}>
      {onEdit && (
        <Button variant="ghost" size="icon-sm" aria-label={`Zmień: ${subject}`} title="Zmień" disabled={disabled} onClick={onEdit}>
          <PencilIcon />
        </Button>
      )}
      {onDelete && (
        <Button
          variant="ghost"
          size="icon-sm"
          aria-label={`Usuń: ${subject}`}
          title={deleteBlockedReason ?? 'Usuń'}
          disabled={disabled || deleteBlockedReason !== undefined}
          onClick={onDelete}
        >
          <Trash2Icon />
        </Button>
      )}
    </TableCell>
  )
}

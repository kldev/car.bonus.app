import type { PayrollMonth } from '@/api/client'
import { Badge } from '@/components/ui/badge'

/** Stan miesiąca rozliczeniowego: nieliczony (brak wiersza), otwarty, zamknięty. */
export function MonthStatusBadge({ month }: { month: PayrollMonth | null }) {
  if (!month) return <Badge variant="outline">nieliczony</Badge>
  return month.closed ? <Badge variant="destructive">zamknięty</Badge> : <Badge variant="secondary">otwarty</Badge>
}

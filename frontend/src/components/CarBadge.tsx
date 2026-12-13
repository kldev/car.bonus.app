import type { CarCode } from '@/api/client'
import { Badge } from '@/components/ui/badge'
import { carLabels } from '@/lib/format'

const variants: Record<CarCode, 'default' | 'secondary' | 'outline'> = {
  OWN_CAR: 'default',
  COMPANY_CAR: 'secondary',
  NONE: 'outline',
}

export function CarBadge({ code }: { code: CarCode }) {
  return <Badge variant={variants[code]}>{carLabels[code]}</Badge>
}

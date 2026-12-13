import type { ReactNode } from 'react'
import { cn } from 'cn'
import { Card, CardContent } from '@/components/ui/card'

/** Układ lista + szczegóły: obok siebie na szerokim ekranie, jedno pod drugim na wąskim. */
export function MasterDetail({ master, detail, masterWidth = 'lg:grid-cols-[minmax(0,26rem)_1fr]' }: { master: ReactNode; detail: ReactNode; masterWidth?: string }) {
  return <div className={cn('grid items-start gap-6', masterWidth)}>{master}{detail}</div>
}

/** Miejsce na szczegóły, zanim coś zostanie wybrane. */
export function HintCard({ children }: { children: ReactNode }) {
  return (
    <Card>
      <CardContent className="py-10 text-center text-sm text-muted-foreground">{children}</CardContent>
    </Card>
  )
}

import type { ReactNode } from 'react'
import { RotateCwIcon } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import type { Load } from '@/hooks/useLoad'

/**
 * Dane z useLoad w jednym miejscu: szkielet przy pierwszym ładowaniu, błąd z "Spróbuj ponownie",
 * komunikat, gdy danych nie ma, a w pozostałych przypadkach [children] z danymi.
 * Przy ponownym ładowaniu (zmiana miesiąca, zapis) poprzednie dane zostają widoczne - bez migania.
 */
export function Loadable<T>({
  load,
  isEmpty,
  empty,
  skeletonClassName = 'h-40',
  children,
}: {
  load: Load<T>
  isEmpty?: (data: T) => boolean
  empty?: ReactNode
  skeletonClassName?: string
  children: (data: T) => ReactNode
}) {
  if (load.data === undefined) {
    if (load.error !== undefined && !load.loading) {
      return (
        <div className="flex flex-col items-center gap-3 py-10 text-sm text-muted-foreground">
          Nie udało się wczytać danych.
          <Button variant="outline" size="sm" onClick={load.retry}>
            <RotateCwIcon /> Spróbuj ponownie
          </Button>
        </div>
      )
    }
    return <Skeleton className={`w-full ${skeletonClassName}`} />
  }
  if (isEmpty?.(load.data)) return <EmptyState>{empty}</EmptyState>
  return <>{children(load.data)}</>
}

export function EmptyState({ children }: { children: ReactNode }) {
  return <p className="py-10 text-center text-sm text-muted-foreground">{children}</p>
}

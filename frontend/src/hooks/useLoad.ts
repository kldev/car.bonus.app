import { useCallback, useEffect, useRef, useState } from 'react'
import { showError } from '@/lib/format'

/**
 * Ładuje dane, gdy zmieni się [key] (np. `preview:2026-11:2`); reload() ładuje ponownie po zapisie.
 * loading = wynik nie dotyczy jeszcze bieżącego klucza; poprzednie dane zostają do czasu nowych. Błąd → toast.
 */
export function useLoad<T>(key: string, load: () => Promise<T>) {
  const loadRef = useRef(load)
  useEffect(() => {
    loadRef.current = load
  })

  const [version, setVersion] = useState(0)
  const requestKey = `${key}#${version}`
  const [state, setState] = useState<{ key: string; data?: T }>({ key: '' })

  useEffect(() => {
    let cancelled = false
    loadRef.current()
      .then((data) => !cancelled && setState({ key: requestKey, data }))
      .catch((error) => {
        if (cancelled) return
        showError(error)
        setState((previous) => ({ key: requestKey, data: previous.data }))
      })
    return () => {
      cancelled = true
    }
  }, [requestKey])

  const reload = useCallback(() => setVersion((v) => v + 1), [])
  return { data: state.data, loading: state.key !== requestKey, reload }
}

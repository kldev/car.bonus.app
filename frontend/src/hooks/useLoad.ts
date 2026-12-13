import { useCallback, useEffect, useRef, useState } from 'react'
import { useRefresh } from '@/app/refresh'
import { showError } from '@/lib/format'

export type Load<T> = { data?: T; error?: unknown; loading: boolean; retry: () => void }

/**
 * Ładuje dane, gdy zmieni się [key] (np. `preview:2026-11:2`) albo wersja danych aplikacji (zapis gdziekolwiek).
 * loading = wynik nie dotyczy jeszcze bieżącego klucza; poprzednie dane zostają do czasu nowych.
 * Błąd: toast i [error] (do pokazania w miejscu danych), retry() ładuje jeszcze raz.
 */
export function useLoad<T>(key: string, load: () => Promise<T>): Load<T> {
  const loadRef = useRef(load)
  useEffect(() => {
    loadRef.current = load
  })

  const { version } = useRefresh()
  const [attempt, setAttempt] = useState(0)
  const requestKey = `${key}#${version}#${attempt}`
  const [state, setState] = useState<{ key: string; data?: T; error?: unknown }>({ key: '' })

  useEffect(() => {
    let cancelled = false
    loadRef.current()
      .then((data) => !cancelled && setState({ key: requestKey, data }))
      .catch((error) => {
        if (cancelled) return
        showError(error)
        setState((previous) => ({ key: requestKey, data: previous.data, error }))
      })
    return () => {
      cancelled = true
    }
  }, [requestKey])

  const retry = useCallback(() => setAttempt((a) => a + 1), [])
  return { data: state.data, error: state.error, loading: state.key !== requestKey, retry }
}

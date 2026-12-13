import { createContext, useContext } from 'react'

/**
 * Wersja danych aplikacji: każdy zapis woła refresh(), a useLoad ładuje wtedy dane od nowa.
 * Zamiast przekazywać refreshKey i onChanged przez wszystkie zakładki.
 */
export type Refresh = { version: number; refresh: () => void }

export const RefreshContext = createContext<Refresh>({ version: 0, refresh: () => {} })

export const useRefresh = () => useContext(RefreshContext)

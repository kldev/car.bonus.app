import { useCallback, useState } from 'react'
import { toast } from 'sonner'
import { useRefresh } from '@/app/refresh'
import { showError } from '@/lib/format'

/**
 * Zapis z przyciskiem: busy na czas wywołania, toast sukcesu albo błędu (problem+json), potem odświeżenie danych.
 * run zwraca true przy sukcesie - np. żeby zamknąć okno dopiero po udanym zapisie.
 * [success] może być funkcją wyniku (np. nazwa utworzonego pracownika), [onSuccess] dostaje wynik przed odświeżeniem.
 */
export function useAction() {
  const { refresh } = useRefresh()
  const [busy, setBusy] = useState(false)

  const run = useCallback(
    async <R>(
      action: () => Promise<R>,
      success?: string | ((result: R) => string),
      onSuccess?: (result: R) => void,
    ): Promise<boolean> => {
      setBusy(true)
      try {
        const result = await action()
        if (success) toast.success(typeof success === 'function' ? success(result) : success)
        onSuccess?.(result)
        refresh()
        return true
      } catch (error) {
        showError(error)
        return false
      } finally {
        setBusy(false)
      }
    },
    [refresh],
  )

  return { busy, run }
}

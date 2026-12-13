import type { Employee } from '@/api/client'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'

const ALL = 'all'

/** Wybór pracownika; z allowAll dochodzi pozycja "Wszyscy" (null). */
export function EmployeeSelect({
  employees,
  value,
  onChange,
  allowAll = false,
  id,
}: {
  employees: Employee[]
  value: number | null
  onChange: (employeeId: number | null) => void
  allowAll?: boolean
  id?: string
}) {
  const items = [
    ...(allowAll ? [{ value: ALL, label: 'Wszyscy' }] : []),
    ...employees.map((e) => ({ value: String(e.id), label: e.fullName })),
  ]
  return (
    <Select
      items={items}
      value={value === null ? (allowAll ? ALL : null) : String(value)}
      onValueChange={(v) => onChange(v === null || v === ALL ? null : Number(v))}
    >
      <SelectTrigger id={id} className="w-56">
        <SelectValue placeholder="Wybierz pracownika" />
      </SelectTrigger>
      <SelectContent>
        {items.map((item) => (
          <SelectItem key={item.value} value={item.value}>
            {item.label}
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  )
}

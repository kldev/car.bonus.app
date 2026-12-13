import type { Project } from '@/api/client'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'

/** Wybór projektu: kod i nazwa. */
export function ProjectSelect({
  projects,
  value,
  onChange,
  id,
}: {
  projects: Project[]
  value: string | null
  onChange: (code: string | null) => void
  id?: string
}) {
  const items = projects.map((p) => ({ value: p.code, label: `${p.code} · ${p.name}` }))
  return (
    <Select items={items} value={value} onValueChange={(v) => onChange(v)}>
      <SelectTrigger id={id} className="w-full">
        <SelectValue placeholder="Wybierz projekt" />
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

import { useState } from 'react'
import { useAppData } from '@/app/app-data'
import { HintCard, MasterDetail } from '@/components/common/MasterDetail'
import { AssignmentsCard } from './AssignmentsCard'
import { ProjectsCard } from './ProjectsCard'

/** Projekty: lista z dodawaniem, zmianą nazwy i usuwaniem; obok ludzie na wybranym projekcie. */
export function ProjectsTab() {
  const { projects } = useAppData()
  const [selectedCode, setSelectedCode] = useState<string | null>(projects[0]?.code ?? null)
  const selected = projects.find((p) => p.code === selectedCode)

  return (
    <MasterDetail
      masterWidth="lg:grid-cols-[minmax(0,30rem)_1fr]"
      master={<ProjectsCard selectedCode={selectedCode} onSelect={setSelectedCode} />}
      detail={selected ? <AssignmentsCard scope={{ kind: 'project', project: selected }} /> : <HintCard>Wybierz projekt z listy.</HintCard>}
    />
  )
}

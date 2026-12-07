import { splitProblems } from './messageText'

/** Sunucunun bir mesajı; "alanAdı: açıklama" parçaları ayrı satırda, alan adı eşit aralıklı yazıyla. */
export function ProblemText({ message }: { message: string }) {
  const parts = splitProblems(message)
  if (parts.length === 1 && !parts[0].field) return <span>{message}</span>
  return (
    <span className="flex flex-col gap-0.5">
      {parts.map((p, i) => (
        <span key={i}>
          {p.field && <code className="mr-1 rounded bg-[color:var(--tint)] px-1 font-mono text-[11px] font-semibold">{p.field}</code>}
          {p.text}
        </span>
      ))}
    </span>
  )
}

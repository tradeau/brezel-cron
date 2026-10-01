export function formatDuration(ms: number): string {
  const s = Math.round(ms / 1000);
  if (s < 60) return `${s}s`;
  const m = Math.floor(s / 60);
  const r = s % 60;
  return r === 0 ? `${m}m` : `${m}m${String(r).padStart(2, '0')}s`;
}

export function formatDate(iso: string): string {
  // fait chier: the api sends started_at in UTC (+00:00) and the table printed it raw, so in
  // summer every run looked 2h too early. Date reads the offset, the getters give local time.
  const d = new Date(iso);
  const p = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())} ${p(d.getHours())}:${p(d.getMinutes())}`;
}

export function statusLabel(exitCode: number | null): string {
  if (exitCode === null) return '-';
  return exitCode === 0 ? 'ok' : `exit ${exitCode}`;
}

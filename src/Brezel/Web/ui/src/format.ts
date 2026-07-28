export function formatDuration(ms: number): string {
  const s = Math.round(ms / 1000);
  if (s < 60) return `${s}s`;
  const m = Math.floor(s / 60);
  const r = s % 60;
  return r === 0 ? `${m}m` : `${m}m${String(r).padStart(2, '0')}s`;
}

export function formatDate(iso: string): string {
  // NOTE: Date.parse without timezone offset returns UTC on some engines
  // use explicit parsing to get local time
  const d = new Date(iso);
  return d.toLocaleString();
}

export function statusLabel(exitCode: number | null): string {
  if (exitCode === null) return '-';
  return exitCode === 0 ? 'ok' : `exit ${exitCode}`;
}

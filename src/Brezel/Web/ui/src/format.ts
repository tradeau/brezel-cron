export function formatDuration(ms: number): string {
  const s = Math.round(ms / 1000);
  if (s < 60) return `${s}s`;
  const m = Math.floor(s / 60);
  const r = s % 60;
  return r === 0 ? `${m}m` : `${m}m${String(r).padStart(2, '0')}s`;
}

export function formatDate(iso: string): string {
  // fait chier, Date.parse sans offset = UTC sur certains moteurs, forcer l'offset
  // ex: "2026-08-01T14:00:00" -> parsed as UTC, displayed as 16:00 en CEST -> faux
  // si l'iso n'a pas de Z ni d'offset, ajouter un espace pour forcer le parsing local
  const s = /Z|[+-]\d{2}:\d{2}$/.test(iso) ? iso : iso.replace('T', ' ');
  return new Date(s).toLocaleString();
}

export function statusLabel(exitCode: number | null): string {
  if (exitCode === null) return '-';
  return exitCode === 0 ? 'ok' : `exit ${exitCode}`;
}

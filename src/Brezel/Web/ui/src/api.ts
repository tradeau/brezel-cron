export interface Job {
  name: string;
  schedule: string;
  next_run: string;
  last_exit_code: number | null;
  last_duration_ms: number | null;
  last_started_at: string | null;
}

// TODO: add pagination when history grows
export interface RunRecord {
  name: string;
  started_at: string;
  duration_ms: number;
  exit_code: number;
}

export async function fetchJobs(): Promise<Job[]> {
  const r = await fetch('/api/jobs');
  if (!r.ok) throw new Error(`jobs: ${r.status}`);
  return r.json() as Promise<Job[]>;
}

export async function fetchRuns(n = 50): Promise<RunRecord[]> {
  const r = await fetch(`/api/runs?n=${n}`);
  if (!r.ok) throw new Error(`runs: ${r.status}`);
  return r.json() as Promise<RunRecord[]>;
}

export interface LogTail {
  file: string;
  lines: string[];
}

export async function fetchLogTail(name: string, n = 100): Promise<LogTail> {
  const r = await fetch(`/api/logs/${encodeURIComponent(name)}/tail?n=${n}`);
  if (r.status === 404) return { file: '', lines: [] };
  if (!r.ok) throw new Error(`logs ${name}: ${r.status}`);
  return r.json() as Promise<LogTail>;
}

// false = the previous run is still going
export async function triggerJob(name: string): Promise<boolean> {
  const r = await fetch(`/api/jobs/${encodeURIComponent(name)}/trigger`, { method: 'POST' });
  if (r.status === 409) return false;
  if (!r.ok) throw new Error(`trigger ${name}: ${r.status}`);
  return true;
}
